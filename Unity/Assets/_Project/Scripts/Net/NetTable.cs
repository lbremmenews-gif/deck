using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Authority;
using Unity.Netcode;
using UnityEngine;

namespace Deck.Net
{
    /// <summary>
    /// La table de jeu en réseau. L'hôte fait autorité : lui seul tient GameAuthority (le moteur),
    /// tire le traître au sort et décide. Les clients n'envoient que des intentions ; l'hôte renvoie
    /// à chaque joueur SA vue et SES événements, par des RPC ciblées vers ce seul joueur.
    /// Rien de secret ne part donc vers un autre joueur, et rien de réservé à l'hôte ne quitte l'hôte.
    /// </summary>
    public sealed class NetTable : NetworkBehaviour
    {
        public static NetTable Instance { get; private set; }

        // Côté de chaque machine : ce que ce joueur a le droit de voir.
        public LobbyState Lobby { get; private set; } = new LobbyState();
        public PlayerView MyView { get; private set; }
        public readonly List<EventLine> MyLog = new List<EventLine>();
        public event Action Changed;
        public event Action<string> Notice;

        // Côté hôte uniquement.
        private GameAuthority _auth;
        private readonly Dictionary<ulong, int> _clientToPlayer = new Dictionary<ulong, int>();
        private readonly Dictionary<int, ulong> _playerToClient = new Dictionary<int, ulong>();
        private readonly HashSet<int> _botPlayers = new HashSet<int>();
        private readonly Dictionary<int, ViewBot> _bots = new Dictionary<int, ViewBot>();

        public bool GameStarted => Lobby.started;
        public int IntentsHandled { get; private set; }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            if (IsServer)
            {
                NetworkManager.OnClientConnectedCallback += OnClientConnected;
                NetworkManager.OnClientDisconnectCallback += OnClientDisconnected;
                foreach (ulong id in NetworkManager.ConnectedClientsIds) AddClient(id);
            }
            else HelloRpc();
            Changed?.Invoke();
        }

        public override void OnNetworkDespawn()
        {
            if (NetworkManager != null)
            {
                NetworkManager.OnClientConnectedCallback -= OnClientConnected;
                NetworkManager.OnClientDisconnectCallback -= OnClientDisconnected;
            }
            if (Instance == this) Instance = null;
        }

        // ================================================================ côté client : demandes

        /// <summary>Choisir sa classe dans le salon (l'hôte vérifie qu'elle est libre).</summary>
        public void RequestClass(string classId)
        {
            if (IsServer) HandleClass(NetworkManager.LocalClientId, classId);
            else RequestClassRpc(classId);
        }

        /// <summary>Envoyer une intention de jeu. Le siège est déduit de la connexion par l'hôte, jamais déclaré.</summary>
        public void Submit(PlayerIntent intent)
        {
            if (IsServer) HandleIntent(NetworkManager.LocalClientId, intent);
            else SubmitIntentRpc(NetCodec.Pack(intent));
        }

        [Rpc(SendTo.Server)]
        private void HelloRpc(RpcParams rpc = default) => SendLobbyTo(rpc.Receive.SenderClientId);

        [Rpc(SendTo.Server)]
        private void RequestClassRpc(string classId, RpcParams rpc = default) => HandleClass(rpc.Receive.SenderClientId, classId);

        [Rpc(SendTo.Server)]
        private void SubmitIntentRpc(byte[] intent, RpcParams rpc = default)
        {
            PlayerIntent i;
            try { i = NetCodec.Unpack<PlayerIntent>(intent); }
            catch (Exception) { NoticeTo(rpc.Receive.SenderClientId, "Intention illisible."); return; }
            HandleIntent(rpc.Receive.SenderClientId, i);
        }

        // ================================================================ côté client : réceptions (de l'hôte seulement)

        private bool FromHost(RpcParams rpc) => rpc.Receive.SenderClientId == NetworkManager.ServerClientId;

        [Rpc(SendTo.SpecifiedInParams)]
        private void LobbyRpc(byte[] lobby, RpcParams rpc)
        {
            if (!FromHost(rpc)) return;
            Lobby = NetCodec.Unpack<LobbyState>(lobby);
            Changed?.Invoke();
        }

        [Rpc(SendTo.SpecifiedInParams)]
        private void ViewRpc(byte[] view, byte[] events, RpcParams rpc)
        {
            if (!FromHost(rpc)) return;
            ApplyView(NetCodec.Unpack<PlayerView>(view), NetCodec.Unpack<EventBatch>(events).lines);
        }

        [Rpc(SendTo.SpecifiedInParams)]
        private void NoticeRpc(string text, RpcParams rpc)
        {
            if (!FromHost(rpc)) return;
            Notice?.Invoke(text);
        }

        private void ApplyView(PlayerView view, List<EventLine> events)
        {
            MyView = view;
            if (events != null) MyLog.AddRange(events);
            Changed?.Invoke();
        }

        // ================================================================ côté hôte : salon

        private void OnClientConnected(ulong id) => AddClient(id);

        private void AddClient(ulong id)
        {
            if (Lobby.SeatOf(id) != null) { SendLobbyTo(id); return; }
            if (Lobby.started) { NetworkManager.DisconnectClient(id, "La partie a déjà commencé."); return; }
            if (Lobby.seats.Count >= LobbyState.MaxSeats) { NetworkManager.DisconnectClient(id, "La table est complète (4 joueurs)."); return; }
            int seat = Enumerable.Range(0, LobbyState.MaxSeats).First(s => Lobby.seats.All(x => x.seat != s));
            Lobby.seats.Add(new LobbySeat { seat = seat, clientId = (long)id, label = "Joueur " + (seat + 1) + (id == NetworkManager.ServerClientId ? " (hôte)" : "") });
            Lobby.seats.Sort((a, b) => a.seat.CompareTo(b.seat));
            BroadcastLobby();
        }

        private void OnClientDisconnected(ulong id)
        {
            LobbySeat s = Lobby.SeatOf(id);
            if (s == null) return;
            if (!Lobby.started)
            {
                Lobby.seats.Remove(s);
                BroadcastLobby();
                return;
            }
            // En pleine partie : un robot reprend le siège (avec la seule vue de ce joueur), pour que la table ne se bloque pas.
            s.connected = false;
            if (_clientToPlayer.TryGetValue(id, out int player))
            {
                _botPlayers.Add(player);
                _clientToPlayer.Remove(id);
                foreach (ulong other in _clientToPlayer.Keys) NoticeTo(other, s.label + " s'est déconnecté : un robot joue à sa place.");
            }
            BroadcastLobby();
            RunBots();
        }

        private void HandleClass(ulong client, string classId)
        {
            LobbySeat s = Lobby.SeatOf(client);
            if (s == null || Lobby.started) return;
            if (!GameAuthority.ClassIds.Contains(classId)) { NoticeTo(client, "Classe inconnue."); return; }
            if (Lobby.ClassTaken(classId, client)) { NoticeTo(client, LobbyState.ClassLabel(classId) + " est déjà pris."); return; }
            s.classId = classId;
            BroadcastLobby();
        }

        private void BroadcastLobby()
        {
            foreach (ulong id in NetworkManager.ConnectedClientsIds) SendLobbyTo(id);
        }

        private void SendLobbyTo(ulong id)
        {
            if (!IsServer) return;
            if (id == NetworkManager.LocalClientId) { Changed?.Invoke(); return; }
            LobbyRpc(NetCodec.Pack(Lobby), RpcTarget.Single(id, RpcTargetUse.Temp));
        }

        private void NoticeTo(ulong id, string text)
        {
            if (id == NetworkManager.LocalClientId) { Notice?.Invoke(text); return; }
            if (NetworkManager.ConnectedClientsIds.Contains(id)) NoticeRpc(text, RpcTarget.Single(id, RpcTargetUse.Temp));
        }

        // ================================================================ côté hôte : la partie

        /// <summary>L'hôte lance la partie : les sièges deviennent des joueurs, et le traître est tiré au sort ici, en secret.</summary>
        public bool StartGame(out string error)
        {
            error = null;
            if (!IsServer) { error = "Seul l'hôte peut lancer la partie."; return false; }
            if (!Lobby.CanStart) { error = "Il faut 2 à 4 joueurs, chacun avec une classe différente."; return false; }

            var ordered = Lobby.seats.OrderBy(s => s.seat).ToList();
            ulong seed = (ulong)(uint)Guid.NewGuid().GetHashCode() | ((ulong)(uint)Environment.TickCount << 32);
            _auth = GameAuthority.NewPrototype(seed, ordered.Select(s => s.classId).ToList());
            _clientToPlayer.Clear();
            _playerToClient.Clear();
            _botPlayers.Clear();
            _bots.Clear();
            for (int p = 0; p < ordered.Count; p++)
            {
                _clientToPlayer[(ulong)ordered[p].clientId] = p;
                _playerToClient[p] = (ulong)ordered[p].clientId;
                _bots[p] = new ViewBot(unchecked((int)seed) * 31 + p);
            }
            Lobby.started = true;
            BroadcastLobby();
            Distribute(_auth.Start());
            return true;
        }

        private void HandleIntent(ulong client, PlayerIntent intent)
        {
            if (_auth == null || intent == null) return;
            if (!_clientToPlayer.TryGetValue(client, out int player)) { NoticeTo(client, "Tu n'as pas de siège dans cette partie."); return; }
            intent.playerId = player; // le siège vient de la connexion, jamais de ce que le client déclare
            AuthorityUpdate u = _auth.Submit(intent);
            if (!u.Ok) { NoticeTo(client, u.Error); return; }
            IntentsHandled++;
            Distribute(u);
            RunBots();
        }

        /// <summary>Après chaque décision : chaque joueur reçoit sa propre vue et ses propres événements, et rien d'autre.</summary>
        private void Distribute(AuthorityUpdate u)
        {
            foreach (int p in _auth.Players)
            {
                if (_botPlayers.Contains(p) || !_playerToClient.TryGetValue(p, out ulong client)) continue;
                PlayerView view = _auth.ViewFor(p);
                u.EventsFor.TryGetValue(p, out List<EventLine> lines);
                lines ??= new List<EventLine>();
                if (client == NetworkManager.LocalClientId) ApplyView(view, lines);
                else if (NetworkManager.ConnectedClientsIds.Contains(client))
                    ViewRpc(NetCodec.Pack(view), NetCodec.Pack(new EventBatch { lines = lines }), RpcTarget.Single(client, RpcTargetUse.Temp));
            }
        }

        private void RunBots()
        {
            if (_auth == null || _botPlayers.Count == 0) return;
            for (int guard = 0; guard < 500 && !_auth.Game.Run.Over; guard++)
            {
                bool acted = false;
                foreach (int p in _botPlayers.ToList())
                {
                    PlayerIntent intent = _bots[p].Next(_auth.ViewFor(p));
                    if (intent == null) continue;
                    AuthorityUpdate u = _auth.Submit(intent);
                    if (!u.Ok && intent.Kind == IntentKind.PlayCard) u = _auth.Submit(PlayerIntent.Of(p, IntentKind.EndTurn));
                    if (!u.Ok) continue;
                    Distribute(u);
                    acted = true;
                }
                if (!acted) break;
            }
        }

        /// <summary>Pour l'auto-test : la partie de l'hôte est-elle finie ?</summary>
        public bool HostGameOver => _auth != null && _auth.Game.Run.Over;
    }
}
