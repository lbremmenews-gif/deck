using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Authority;
using Unity.Netcode;
using UnityEngine;

namespace Deck.Net
{
    /// <summary>
    /// La table de jeu en réseau. L'hôte fait autorité : lui seul tient ArcanaAuthority (le moteur),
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
        private ArcanaAuthority _auth;
        private readonly Dictionary<ulong, int> _clientToPlayer = new Dictionary<ulong, int>();
        private readonly Dictionary<int, ulong> _playerToClient = new Dictionary<int, ulong>();
        private readonly HashSet<int> _botPlayers = new HashSet<int>();
        /// <summary>Joueurs présents dont l'hôte a confié le siège au robot parce qu'ils ne répondent plus. Ils reçoivent toujours leur vue.</summary>
        private readonly HashSet<int> _autoPlayers = new HashSet<int>();
        /// <summary>Partie reprise d'une sauvegarde : les amis pas encore revenus. Leur siège attend (ni robot ni joueur) ; l'hôte peut le confier au robot.</summary>
        private readonly HashSet<int> _awaitPlayers = new HashSet<int>();
        /// <summary>
        /// Posée par OnlineGame avant de créer la table : la partie en ligne sauvegardée à reprendre (bouton « Reprendre » de « Jouer à plusieurs »).
        /// La table la relit dès qu'elle s'ouvre, au lieu d'attendre le choix des héros.
        /// </summary>
        public static Deck.Authority.GameJournal PendingResume;
        /// <summary>Hôte : ce qu'il faut lui dire après une reprise (« {code} » : le code de la table). OnlineGame l'affiche une fois l'écran posé, puis la vide.</summary>
        public string ResumeNote = "";
        /// <summary>Partie reprise : le siège de l'hôte s'il y avait déjà joué (l'intro et son rôle ne repassent pas), -1 sinon. Lu une fois par OnlineGame.</summary>
        public int ResumedSeat = -1;

        /// <summary>Hôte : partie complète (6 chapitres) ou courte (2 chapitres).</summary>
        public bool FullGame = true;
        /// <summary>La partie se joue sur la grande carte (refonte du 8 décembre) ; réglé par l'hôte avant le lancement.</summary>
        public bool GrandMap = false;
        public bool GameStarted => Lobby.started;
        public int IntentsHandled { get; private set; }

        public override void OnNetworkSpawn()
        {
            Instance = this;
            Deck.UI.LiveLink.Clear();
            Deck.UI.CombatScreen.ChiefReads = SendChiefReads;
            if (IsServer)
            {
                Lobby.build = BuildStamp.Value;
                NetworkManager.OnClientConnectedCallback += OnClientConnected;
                NetworkManager.OnClientDisconnectCallback += OnClientDisconnected;
                foreach (ulong id in NetworkManager.ConnectedClientsIds) AddClient(id);
                if (PendingResume != null) { var j = PendingResume; PendingResume = null; ResumeFrom(j); }
            }
            else HelloRpc(BuildStamp.Value, LocalName, Deck.UI.Profile.Pages);
            Changed?.Invoke();
        }

        public override void OnNetworkDespawn()
        {
            if (NetworkManager != null)
            {
                NetworkManager.OnClientConnectedCallback -= OnClientConnected;
                NetworkManager.OnClientDisconnectCallback -= OnClientDisconnected;
            }
            if (Instance == this) { Instance = null; Deck.UI.CombatScreen.ChiefReads = null; }
        }

        // ================================================================ côté client : demandes

        /// <summary>Choisir sa classe dans le salon (l'hôte vérifie qu'elle est libre).</summary>
        public void RequestClass(string classId)
        {
            if (IsServer) HandleClass(NetworkManager.LocalClientId, classId);
            else RequestClassRpc(classId);
        }

        /// <summary>Dire « prêt » (ou se raviser). Quand tous les joueurs présents sont prêts, l'hôte lance la partie.</summary>
        public void RequestReady(bool ready)
        {
            if (IsServer) HandleReady(NetworkManager.LocalClientId, ready);
            else RequestReadyRpc(ready);
        }

        [Rpc(SendTo.Server)]
        private void RequestReadyRpc(bool ready, RpcParams rpc = default) => HandleReady(rpc.Receive.SenderClientId, ready);

        private void HandleReady(ulong client, bool ready)
        {
            LobbySeat s = Lobby.SeatOf(client);
            if (s == null || Lobby.started) return;
            if (ready && string.IsNullOrEmpty(s.classId)) { NoticeTo(client, "Choisis d'abord ton héros."); return; }
            s.ready = ready;
            BroadcastLobby();
            if (Lobby.AllReady) StartGame(out _);
        }

        // ---------------------------------------------------------------- rejouer (22 décembre)

        /// <summary>Vrai entre « REJOUER » et le début de la partie suivante : une vue attardée de la partie finie ne ramène pas à l'écran de fin.</summary>
        private bool _backAtTable;

        /// <summary>
        /// REJOUER, à l'écran de fin : ce joueur revient à la même table (même code, mêmes amis). Le premier qui clique la rouvre pour tous ;
        /// les autres reviennent quand ils cliquent à leur tour.
        /// </summary>
        public void RequestReplay()
        {
            _backAtTable = true;
            MyView = null;
            MyLog.Clear();
            if (IsServer) HandleReplay(NetworkManager.LocalClientId, Deck.UI.Profile.Pages);
            else RequestReplayRpc(Deck.UI.Profile.Pages);
        }

        [Rpc(SendTo.Server)]
        private void RequestReplayRpc(int pages, RpcParams rpc = default) => HandleReplay(rpc.Receive.SenderClientId, pages);

        private void HandleReplay(ulong client, int pages)
        {
            if (Lobby.started)
            {
                if (_auth == null || !HostGameOver) { ResendView(client); return; }   // la partie n'est pas finie : il y retourne
                Reopen();
            }
            Lobby.ComeBack(client);
            LobbySeat s = Lobby.SeatOf(client);
            if (s != null) s.pages = Mathf.Clamp(pages, 0, Deck.Rules.Arcana.ArcanaPages.Count);   // la partie finie a pu lui ouvrir une Page du Livre
            BroadcastLobby();
        }

        /// <summary>Hôte : la partie finie est rangée, la table redevient un salon.</summary>
        private void Reopen()
        {
            HostAutosave();   // la sauvegarde de la partie finie s'efface, si ce n'est pas déjà fait
            _auth = null;
            _clientToPlayer.Clear();
            _playerToClient.Clear();
            _botPlayers.Clear();
            _autoPlayers.Clear();
            _awaitPlayers.Clear();
            _botAt = -1f; _botNext = 0;
            _savedSteps = -1; _saveDeleted = false;
            Lobby.Reopen();
            Debug.Log("[TABLE] la table rouvre pour une autre partie : " + Lobby.seats.Count + " joueur(s)");
        }

        /// <summary>Envoyer une intention de jeu. Le siège est déduit de la connexion par l'hôte, jamais déclaré.</summary>
        public void Submit(PlayerIntent intent)
        {
            if (IsServer) HandleIntent(NetworkManager.LocalClientId, intent);
            else SubmitIntentRpc(NetCodec.Pack(intent));
        }

        /// <summary>
        /// Le bonjour d'un invité, une fois sa table en place : sa version du jeu et son nom. Pas la même version que l'hôte : il n'entre pas
        /// (les deux jeux ne se comprendraient pas). S'il revient en cours de partie, il reçoit sa vue ici.
        /// </summary>
        [Rpc(SendTo.Server)]
        private void HelloRpc(string build, string name, int pages, RpcParams rpc = default)
        {
            ulong id = rpc.Receive.SenderClientId;
            if ((build ?? "") != (Lobby.build ?? ""))
            {
                Debug.Log("[TABLE] version différente : invité « " + build + " », hôte « " + Lobby.build + " »");
                NetworkManager.DisconnectClient(id, "ce n'est pas la même version du jeu que l'hôte. Demande-lui son dossier de jeu.");
                return;
            }
            if (Lobby.started) TakeNamedSeat(id, CleanName(name));   // partie reprise : chacun retrouve SON héros, par son nom
            LobbySeat hs = Lobby.SeatOf(id);
            if (hs != null) hs.pages = Mathf.Clamp(pages, 0, Deck.Rules.Arcana.ArcanaPages.Count);   // ses Pages du Livre
            HandleName(id, name);
            SendLobbyTo(id);
            ResendView(id);
        }

        // ---------------------------------------------------------------- le nom du joueur

        /// <summary>Le nom que ce joueur s'est donné sur cette machine (réglage « nom_joueur »), vide s'il n'en a pas.</summary>
        public static string LocalName
        {
            get
            {
                string n = CleanName(PlayerPrefs.GetString("nom_joueur", ""));
                return n.Length > 0 ? n : CleanName(Deck.UI.SteamService.PersonaName); // sans nom choisi : son nom Steam (vide sans Steam)
            }
        }

        /// <summary>Un nom affichable : sans balises, sans retours à la ligne, 14 caractères au plus.</summary>
        public static string CleanName(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            var sb = new System.Text.StringBuilder();
            foreach (char c in raw)
            {
                if (c == '<' || c == '>' || char.IsControl(c)) continue;
                sb.Append(c);
            }
            string n = string.Join(" ", sb.ToString().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries));
            return n.Length > 14 ? n.Substring(0, 14).TrimEnd() : n;
        }

        /// <summary>Changer son nom au salon (avant le début de la partie).</summary>
        public void RequestName(string name)
        {
            PlayerPrefs.SetString("nom_joueur", CleanName(name));
            if (IsServer) HandleName(NetworkManager.LocalClientId, name);
            else RequestNameRpc(name ?? "");
        }

        [Rpc(SendTo.Server)]
        private void RequestNameRpc(string name, RpcParams rpc = default) => HandleName(rpc.Receive.SenderClientId, name);

        private void HandleName(ulong client, string name)
        {
            LobbySeat s = Lobby.SeatOf(client);
            if (s == null || Lobby.started) return;
            string n = CleanName(name);
            // deux joueurs du même nom : le second porte son numéro de siège
            if (n.Length > 0 && Lobby.seats.Any(x => x != s && string.Equals(x.name, n, StringComparison.OrdinalIgnoreCase))) n = (n.Length > 12 ? n.Substring(0, 12) : n) + " " + (s.seat + 1);
            if (s.name == n) return;
            s.name = n;
            s.label = SeatLabel(s, client);
            BroadcastLobby();
        }

        private string SeatLabel(LobbySeat s, ulong client)
            => (string.IsNullOrEmpty(s.name) ? "Joueur " + (s.seat + 1) : s.name) + (client == NetworkManager.ServerClientId ? " (hôte)" : "");

        /// <summary>Le nom d'un siège dans la partie : celui que le joueur s'est donné, sinon « Joueur N ».</summary>
        private static string GameName(LobbySeat s) => string.IsNullOrEmpty(s.name) ? "Joueur " + (s.seat + 1) : s.name;

        /// <summary>Renvoie sa vue entière à un joueur (retour en cours de partie).</summary>
        private void ResendView(ulong id)
        {
            if (_auth == null || !Lobby.started || id == NetworkManager.LocalClientId) return;
            if (!_clientToPlayer.TryGetValue(id, out int player) || !NetworkManager.ConnectedClientsIds.Contains(id)) return;
            ViewRpc(NetCodec.Pack(_auth.ViewFor(player)), NetCodec.Pack(new EventBatch { lines = new List<EventLine>() }), RpcTarget.Single(id, RpcTargetUse.Temp));
        }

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

        // ---- les événements en mini-jeux (Rules/Flow/LiveGame.cs) : la scène va de l'hôte à chacun quinze fois par seconde, la main va à l'hôte.
        //      Ni l'une ni l'autre n'entre dans la partie : seul le résultat compte, et c'est l'hôte qui le calcule.

        [Rpc(SendTo.SpecifiedInParams)]
        private void LiveViewRpc(byte[] scene, RpcParams rpc)
        {
            if (!FromHost(rpc)) return;
            Deck.UI.LiveLink.Send = SendLiveHand;
            Deck.UI.LiveLink.Show(NetCodec.UnpackLive(scene), Time.unscaledTime);
        }

        [Rpc(SendTo.Server)]
        private void LiveHandRpc(float x, float y, bool held, int act, RpcParams rpc = default) =>
            HandleLiveHand(rpc.Receive.SenderClientId, new Deck.Rules.Flow.LiveInput(x, y, held, act));

        private void SendLiveHand(Deck.Rules.Flow.LiveInput i)
        {
            if (IsServer) HandleLiveHand(NetworkManager.LocalClientId, i);
            else if (IsSpawned) LiveHandRpc(i.x, i.y, i.held, i.act);
        }

        private void HandleLiveHand(ulong client, Deck.Rules.Flow.LiveInput i)
        {
            if (_auth == null || !_clientToPlayer.TryGetValue(client, out int player)) return;
            if (float.IsNaN(i.x) || float.IsNaN(i.y)) return;
            // un siège que l'hôte a confié à un robot : son joueur le reprend dès qu'il clique, pas en bougeant sa souris
            if (_autoPlayers.Contains(player)) { if (!i.held && i.act < 0) return; _autoPlayers.Remove(player); }
            _auth.LiveHand(player, i);
        }

        // le Chef lit encore la page qui lui cache la boule : son écran le dit à l'hôte une fois par seconde, et le décompte attend chez tout le monde
        [Rpc(SendTo.Server)]
        private void ChiefReadsRpc(RpcParams rpc = default) => HandleChiefReads(rpc.Receive.SenderClientId);

        private void SendChiefReads()
        {
            if (IsServer) HandleChiefReads(NetworkManager.LocalClientId);
            else if (IsSpawned) ChiefReadsRpc();
        }

        private void HandleChiefReads(ulong client)
        {
            if (_auth == null || _auth.BallWaitKey == null || !_clientToPlayer.TryGetValue(client, out int player) || _auth.Game.Grid.Chief != player) return;
            HoldBall();
            foreach (ulong id in NetworkManager.ConnectedClientsIds)
                if (id != client && id != NetworkManager.LocalClientId) HoldBallRpc(RpcTarget.Single(id, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams)]
        private void HoldBallRpc(RpcParams rpc)
        {
            if (FromHost(rpc)) HoldBall();
        }

        /// <summary>Un peu plus que la seconde qui sépare deux messages : un message en retard ne relance pas le décompte.</summary>
        private static void HoldBall() => ArcanaAuthority.BallClock.HoldUntil = Mathf.Max(ArcanaAuthority.BallClock.HoldUntil, Time.unscaledTime + 1.8f);

        /// <summary>Vrai (le jeu) : les mini-jeux se jouent en temps réel. Faux (essais automatiques en ligne) : des robots les jouent d'un coup.</summary>
        public static bool LiveRealTime = true;

        /// <summary>L'hôte fait tourner le mini-jeu en cours et envoie sa scène à chacun. Rend vrai tant qu'il y en a un.</summary>
        private bool LiveUpdate()
        {
            if (!IsServer || _auth == null) return false;
            _auth.LiveRealTime = LiveRealTime;
            if (!LiveRealTime || _auth.Game.LiveNow == null) return false;
            Deck.UI.LiveLink.Send = SendLiveHand;
            AuthorityUpdate done = _auth.LiveTick(Time.unscaledDeltaTime, _botPlayers.Union(_autoPlayers).Union(_awaitPlayers).ToList(), out bool send);
            if (send)
                foreach (int p in _auth.Players)
                {
                    if (_botPlayers.Contains(p) || !_playerToClient.TryGetValue(p, out ulong client)) continue;
                    Deck.Rules.Flow.LiveV scene = _auth.LiveViewFor(p);
                    if (scene == null) continue;
                    if (client == NetworkManager.LocalClientId) Deck.UI.LiveLink.Show(scene, Time.unscaledTime);
                    else if (NetworkManager.ConnectedClientsIds.Contains(client)) LiveViewRpc(NetCodec.PackLive(scene), RpcTarget.Single(client, RpcTargetUse.Temp));
                }
            if (done != null) { Distribute(done); RunBots(); }
            return true;
        }

        [Rpc(SendTo.SpecifiedInParams)]
        private void NoticeRpc(string text, RpcParams rpc)
        {
            if (!FromHost(rpc)) return;
            Notice?.Invoke(text);
        }

        private void ApplyView(PlayerView view, List<EventLine> events)
        {
            if (_backAtTable && view != null && view.over) return;
            _backAtTable = false;
            MyView = view;
            // Pas de mini-jeu, ou le suivant encore à sa consigne : la dernière scène reçue ne sert plus. Elle restait là jusqu'à la partie suivante du
            // même salon, où les mini-jeux repartent du numéro 1 : leurs scènes passaient pour des images en retard, et l'écran restait vide.
            if (view == null || !view.flow.live.on || view.flow.live.stage == 0) Deck.UI.LiveLink.Clear();
            if (events != null) MyLog.AddRange(events);
            Changed?.Invoke();
        }

        // ================================================================ côté hôte : salon

        private void OnClientConnected(ulong id) => AddClient(id);

        private void AddClient(ulong id)
        {
            if (Lobby.SeatOf(id) != null) { SendLobbyTo(id); return; }
            if (Lobby.started)
            {
                // Un joueur revient en cours de partie (coupure, jeu relancé) : il reprend un siège qu'un robot tenait depuis une déconnexion.
                LobbySeat back = Lobby.seats.FirstOrDefault(x => !x.connected);
                int player = -1;
                if (back != null) foreach (KeyValuePair<int, ulong> kv in _playerToClient) if (kv.Value == (ulong)back.clientId) { player = kv.Key; break; }
                if (back == null || player < 0 || _auth == null) { NetworkManager.DisconnectClient(id, "la partie a déjà commencé et aucune place n'est libre. Si tu viens d'être coupé, réessaie dans 30 secondes avec le même code."); return; }
                back.clientId = (long)id;
                back.connected = true;
                _playerToClient[player] = id;
                _clientToPlayer[id] = player;
                _botPlayers.Remove(player);
                _awaitPlayers.Remove(player);
                foreach (ulong other in _clientToPlayer.Keys) if (other != id) NoticeTo(other, back.label + " est de retour.");
                Debug.Log("[TABLE] retour en cours de partie : siège " + player);
                BroadcastLobby();
                return; // sa vue part quand il dit bonjour (HelloRpc), une fois sa table en place
            }
            if (Lobby.seats.Count >= LobbyState.MaxSeats) { NetworkManager.DisconnectClient(id, "la table est complète (4 joueurs)."); return; }
            int seat = Enumerable.Range(0, LobbyState.MaxSeats).First(s => Lobby.seats.All(x => x.seat != s));
            var added = new LobbySeat { seat = seat, clientId = (long)id };
            if (id == NetworkManager.LocalClientId) { added.name = LocalName; added.pages = Deck.UI.Profile.Pages; } // l'hôte : son nom et ses pages viennent de sa machine ; un invité les donne en disant bonjour
            added.label = SeatLabel(added, id);
            Lobby.seats.Add(added);
            Lobby.seats.Sort((a, b) => a.seat.CompareTo(b.seat));
            BroadcastLobby();
        }

        /// <summary>Hôte : les autres joueurs présents (siège, nom, « le robot joue pour lui »), pour le menu.</summary>
        public List<(int player, string name, bool auto)> HostOthers()
        {
            var list = new List<(int player, string name, bool auto)>();
            if (!IsServer || _auth == null || !Lobby.started) return list;
            foreach (KeyValuePair<ulong, int> kv in _clientToPlayer)
            {
                if (kv.Key == NetworkManager.LocalClientId) continue;
                LobbySeat s = Lobby.SeatOf(kv.Key);
                if (s == null || !s.connected) continue;
                list.Add((kv.Value, GameName(s), _autoPlayers.Contains(kv.Value)));
            }
            // partie reprise : les amis pas encore revenus (l'hôte peut confier leur siège au robot pour ne pas attendre)
            foreach (int p in _awaitPlayers)
            {
                LobbySeat s = _playerToClient.TryGetValue(p, out ulong c) ? Lobby.SeatOf(c) : null;
                list.Add((p, (s != null ? GameName(s) : "Joueur " + (p + 1)) + " (absent)", false));
            }
            list.Sort((a, b) => a.player.CompareTo(b.player));
            return list;
        }

        /// <summary>
        /// Hôte : confie au robot le siège d'un joueur présent qui ne répond plus (la table n'attend plus), ou le lui rend.
        /// Le joueur le reprend de lui-même dès qu'il rejoue (voir HandleIntent).
        /// </summary>
        public void HostSetAuto(int player, bool on)
        {
            if (!IsServer || _auth == null) return;
            if (!_playerToClient.TryGetValue(player, out ulong client)) return;
            if (on && _awaitPlayers.Remove(player))
            {
                // un ami absent de la partie reprise : le robot joue pour lui ; s'il revient, il reprend son siège
                _botPlayers.Add(player);
                LobbySeat ws = Lobby.SeatOf(client);
                foreach (ulong other in _clientToPlayer.Keys.ToList()) NoticeTo(other, (ws != null ? GameName(ws) : "Un joueur") + " n'est pas là : un robot joue à sa place.");
                RunBots();
                Changed?.Invoke();
                return;
            }
            if (client == NetworkManager.LocalClientId || _botPlayers.Contains(player)) return;
            LobbySeat s = Lobby.SeatOf(client);
            string who = s != null ? GameName(s) : "Un joueur";
            if (on)
            {
                if (!_autoPlayers.Add(player)) return;
                NoticeTo(client, "L'hôte a confié ton siège au robot. Joue une carte ou fais un choix pour le reprendre.");
                foreach (ulong other in _clientToPlayer.Keys.ToList()) if (other != client) NoticeTo(other, who + " ne répond plus : un robot joue à sa place.");
                RunBots();
            }
            else if (_autoPlayers.Remove(player))
            {
                foreach (ulong other in _clientToPlayer.Keys.ToList()) NoticeTo(other, who + " reprend la main.");
            }
            Changed?.Invoke();
        }

        private void OnClientDisconnected(ulong id)
        {
            LobbySeat s = Lobby.SeatOf(id);
            if (s == null) return;
            if (!Lobby.started)
            {
                if (Lobby.Remove(s))
                    foreach (LobbySeat other in Lobby.seats) NoticeTo((ulong)other.clientId, GameName(s) + " a quitté la table. Remettez « prêt » pour jouer quand même.");
                BroadcastLobby();
                return;
            }
            if (HostGameOver)
            {
                // la partie est finie : pas de robot à asseoir, les autres lisent la feuille de fin
                s.connected = false;
                _clientToPlayer.Remove(id);
                foreach (ulong other in _clientToPlayer.Keys.ToList()) NoticeTo(other, GameName(s) + " a quitté la table.");
                BroadcastLobby();
                return;
            }
            // En pleine partie : un robot reprend le siège (avec la seule vue de ce joueur), pour que la table ne se bloque pas.
            s.connected = false;
            if (_clientToPlayer.TryGetValue(id, out int player))
            {
                _botPlayers.Add(player);
                _autoPlayers.Remove(player);
                _clientToPlayer.Remove(id);
                foreach (ulong other in _clientToPlayer.Keys) NoticeTo(other, "Connexion perdue avec " + s.label + " : un robot joue à sa place.");
            }
            BroadcastLobby();
            RunBots();
        }

        private void HandleClass(ulong client, string classId)
        {
            LobbySeat s = Lobby.SeatOf(client);
            if (s == null || Lobby.started) return;
            // Le Poisson et le Chien : c'est l'écran de chaque joueur qui sait s'il les a débloqués (son fichier, sur sa machine).
            if (!ArcanaAuthority.AllClassIds.Contains(classId)) { NoticeTo(client, "Classe inconnue."); return; }
            if (Lobby.ClassTaken(classId, client)) { NoticeTo(client, LobbyState.ClassLabel(classId) + " est déjà pris."); return; }
            s.classId = classId;
            s.ready = false;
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
            if (!Lobby.CanStart) { error = "Chacun doit choisir un héros différent."; return false; }

            // Les joueurs d'abord (dans l'ordre des sièges), puis un robot pour chaque héros resté libre : on est toujours quatre.
            var ordered = Lobby.seats.OrderBy(s => s.seat).ToList();
            var classes = ordered.Select(s => s.classId).ToList();
            var names = ordered.Select(GameName).ToList();
            foreach (string cls in ArcanaAuthority.RobotOrder)
                if (!classes.Contains(cls) && classes.Count < LobbyState.MaxSeats) { classes.Add(cls); names.Add(null); }
            ulong seed = (ulong)(uint)Guid.NewGuid().GetHashCode() | ((ulong)(uint)Environment.TickCount << 32);
            ArcanaAuthority.GrandMapMode = GrandMap;
            // essais en ligne seulement : « -deck-possede 1 » donne la possession à ce siège (pour voir les sabotages joués à la souris par l'invité)
            var cmd = Environment.GetCommandLineArgs(); int forced = -1;
            for (int i = 0; i + 1 < cmd.Length; i++) if (cmd[i] == "-deck-possede") int.TryParse(cmd[i + 1], out forced);
            Deck.UI.EventMemory.Arm();   // les événements vus aux parties d'avant ne ressortent pas tout de suite
            // les Pages du Livre : la partie ouvre celles du plus avancé de la table
            ArcanaAuthority.Pages = ordered.Count > 0 ? ordered.Max(s => s.pages) : 0;
            Debug.Log("[TABLE] Pages du Livre ouvertes pour cette partie : " + ArcanaAuthority.Pages);
            _auth = ArcanaAuthority.NewGame(seed, classes, names, FullGame, forced);
            _auth.Lecteur.Frequency = Mathf.Clamp(PlayerPrefs.GetInt("lecteur_frequence", 2), 0, 2); // réglage du menu de l'hôte (SoundSettings)
            _clientToPlayer.Clear();
            _playerToClient.Clear();
            _botPlayers.Clear();
            for (int p = 0; p < ordered.Count; p++)
            {
                _clientToPlayer[(ulong)ordered[p].clientId] = p;
                _playerToClient[p] = (ulong)ordered[p].clientId;
            }
            for (int p = ordered.Count; p < classes.Count; p++) _botPlayers.Add(p);
            Lobby.started = true;
            BroadcastLobby();
            Distribute(_auth.Start());
            RunBots();
            return true;
        }

        private void HandleIntent(ulong client, PlayerIntent intent)
        {
            if (_auth == null || intent == null) return;
            if (!_clientToPlayer.TryGetValue(client, out int player)) { NoticeTo(client, "Tu n'as pas de siège dans cette partie."); return; }
            intent.playerId = player; // le siège vient de la connexion, jamais de ce que le client déclare
            AuthorityUpdate u = _auth.Submit(intent);
            if (!u.Ok)
            {
                // un doublon (double clic, vote déjà compté, carte déjà jouée) ne gêne personne : au journal seulement
                if (u.Duplicate) { Debug.Log("[TABLE] doublon ignoré (siège " + player + ") : " + u.Error); return; }
                Debug.Log("[TABLE] refusé (siège " + player + ") : " + intent.kind + " a=" + intent.a + " b=" + intent.b + " c=" + intent.c + " · " + u.Error);
                NoticeTo(client, u.Error);
                // Sa vue telle qu'elle est : la carte partie trop tôt revient tout de suite dans sa main, comme en partie locale
                // (sans cela elle restait figée en l'air jusqu'au prochain geste d'un autre joueur).
                if (client == NetworkManager.LocalClientId) ApplyView(_auth.ViewFor(player), null);
                else ResendView(client);
                return;
            }
            IntentsHandled++;
            // Il rejoue : le robot que l'hôte lui avait mis lui rend son siège.
            if (_autoPlayers.Remove(player))
            {
                LobbySeat back = Lobby.SeatOf(client);
                foreach (ulong other in _clientToPlayer.Keys.ToList()) if (other != client) NoticeTo(other, (back != null ? GameName(back) : "Un joueur") + " reprend la main.");
            }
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

        /// <summary>
        /// Secondes entre deux gestes de robots pendant un combat. Avant, ils jouaient tout leur tour d'un seul coup : chaque écran
        /// recevait trop de cartes à la fois et ne montrait ni leurs cartes ni les coups des anges. 0 : tout d'un coup, comme avant.
        /// </summary>
        public static float BotPace = 0.45f;
        /// <summary>Hôte : secondes d'animation de combat encore à montrer sur son écran (branché par OnlineGame). Les robots attendent que ce soit presque fini.</summary>
        public Func<float> ScreenBusy;
        /// <summary>Tests : gestes de robots joués un par un depuis le début.</summary>
        public int PacedSteps { get; private set; }
        private float _botAt = -1f;   // heure du prochain geste d'un robot ; négatif : rien en attente
        private float _botWaitFrom;   // heure du dernier geste : les robots n'attendent jamais l'écran plus de 12 s
        private int _botNext;         // à qui le tour : les robots jouent chacun leur tour

        private bool Paced => BotPace > 0f && _auth != null && _auth.Game.Phase == Deck.Rules.Flow.FlowPhase.Combat;

        private readonly ArcanaAuthority.BallClock _ballClock = new ArcanaAuthority.BallClock();
        private Func<int, bool> _isRobot;

        private int _savedSteps = -1;
        private float _saveAt;
        private bool _saveDeleted;

        /// <summary>L'hôte réécrit la sauvegarde de la partie toutes les 3 secondes si elle a bougé, et l'efface à la fin (GameSave).</summary>
        private void HostAutosave(bool force = false)
        {
            if (!IsServer || _auth == null || !Lobby.started) return;
            if (_auth.Over) { if (!_saveDeleted) { _saveDeleted = true; Deck.UI.GameSave.Delete(Deck.UI.GameSave.Online); } return; }
            if (!force && (Time.unscaledTime < _saveAt || _auth.Journal == null || _auth.Journal.Count == _savedSteps)) return;
            _saveAt = Time.unscaledTime + 3f;
            _savedSteps = _auth.Journal != null ? _auth.Journal.Count : -1;
            int hostPlayer = _clientToPlayer.TryGetValue(NetworkManager.LocalClientId, out int hp) ? hp : 0;
            Deck.UI.GameSave.Write(Deck.UI.GameSave.Online, _auth, hostPlayer);
        }

        private void OnApplicationQuit() => HostAutosave(true);

        /// <summary>
        /// Reprend la partie en ligne sauvegardée par cet hôte : le moteur rejoue la partie (ArcanaAuthority.Resume), l'hôte retrouve son
        /// siège, les sièges des amis attendent leur retour (ils rejoignent avec le nouveau code, ou par Steam) et les robots gardent les leurs.
        /// </summary>
        private void ResumeFrom(Deck.Authority.GameJournal j)
        {
            ArcanaAuthority a = ArcanaAuthority.Resume(j, BuildStamp.Value, out string error);
            if (a == null)
            {
                Debug.LogWarning("[TABLE] reprise impossible : " + error);
                Deck.UI.GameSave.Delete(Deck.UI.GameSave.Online);
                ResumeNote = "La partie sauvegardée ne peut pas reprendre : " + error + ". Voici une nouvelle table.";
                return;
            }
            _auth = a;
            _auth.Lecteur.Frequency = Mathf.Clamp(PlayerPrefs.GetInt("lecteur_frequence", 2), 0, 2);
            ArcanaAuthority.GrandMapMode = j.grandMap;
            GrandMap = j.grandMap; FullGame = j.full;
            int hostPlayer = j.localSeat >= 0 && j.localSeat < j.classes.Count ? j.localSeat : 0;
            ulong host = NetworkManager.LocalClientId;
            _clientToPlayer.Clear(); _playerToClient.Clear(); _botPlayers.Clear(); _autoPlayers.Clear(); _awaitPlayers.Clear();
            Lobby.seats.Clear();
            for (int p = 0; p < j.classes.Count; p++)
            {
                string name = p < j.names.Count ? j.names[p] : "";
                bool human = !string.IsNullOrEmpty(name) || p == hostPlayer;
                if (!human) { _botPlayers.Add(p); continue; }
                long cid = p == hostPlayer ? (long)host : -1000 - p;   // un ami pas encore là : un numéro de connexion qui n'existe pas
                var seat = new LobbySeat { seat = p, clientId = cid, name = name, classId = j.classes[p], connected = p == hostPlayer, ready = true };
                seat.label = SeatLabel(seat, (ulong)cid);
                Lobby.seats.Add(seat);
                _playerToClient[p] = (ulong)cid;
                if (p == hostPlayer) _clientToPlayer[host] = p;
                else _awaitPlayers.Add(p);
            }
            Lobby.started = true;
            _savedSteps = _auth.Journal.Count; _saveDeleted = false;
            Debug.Log("[TABLE] partie reprise : " + j.steps.Count + " gestes rejoués ; amis attendus : " + _awaitPlayers.Count);
            BroadcastLobby();
            if (j.PlayedBy(hostPlayer)) ResumedSeat = hostPlayer;
            ApplyView(_auth.ViewFor(hostPlayer), null);
            if (_awaitPlayers.Count > 0)
                ResumeNote = "Partie reprise. Donne le nouveau code à tes amis : {code} (il est aussi dans le menu Échap).";
            RunBots();
        }

        /// <summary>
        /// Partie reprise : un ami revenu a pris le premier siège libre (AddClient) ; s'il porte le nom d'un autre siège libre, il passe à
        /// celui-là (le sien), pour retrouver son héros et sa main.
        /// </summary>
        private void TakeNamedSeat(ulong id, string name)
        {
            if (string.IsNullOrEmpty(name) || !_clientToPlayer.TryGetValue(id, out int now)) return;
            LobbySeat mine = Lobby.SeatOf(id);
            if (mine == null || string.Equals(mine.name, name, StringComparison.OrdinalIgnoreCase)) return;
            LobbySeat target = Lobby.seats.FirstOrDefault(x => !x.connected && string.Equals(x.name, name, StringComparison.OrdinalIgnoreCase));
            if (target == null) return;
            int player = -1;
            foreach (KeyValuePair<int, ulong> kv in _playerToClient) if (kv.Value == (ulong)target.clientId) { player = kv.Key; break; }
            if (player < 0) return;
            // il rend le siège pris d'office (qui retrouve son attente) et prend le sien
            long freed = -1000 - now;
            mine.clientId = freed; mine.connected = false;
            _playerToClient[now] = (ulong)freed;
            if (!_botPlayers.Contains(now)) _awaitPlayers.Add(now);
            target.clientId = (long)id; target.connected = true;
            _playerToClient[player] = id;
            _clientToPlayer[id] = player;
            _awaitPlayers.Remove(player); _botPlayers.Remove(player);
            Debug.Log("[TABLE] " + name + " retrouve son siège " + player + " (au lieu de " + now + ")");
        }

        private void Update()
        {
            HostAutosave();
            if (LiveUpdate()) return;   // un événement en mini-jeu tourne : rien d'autre n'avance
            // la boule de voyance : 15 s sans clic du Chef, ou 30 s sans nombre de pas, et la table élit un autre Chef
            if (IsServer && _auth != null && _ballClock.Due(_auth.BallWaitKey, Time.unscaledTime, _auth.BallWaitSeconds))
            {
                AuthorityUpdate bu = _auth.BallTimeout();
                if (bu != null) { Debug.Log("[TABLE] Chef trop lent à la boule : on élit un autre Chef."); Distribute(bu); RunBots(); }
            }
            // un joueur se fait attendre, ou plus rien ne bouge : le Lecteur finit par le dire à toute la table
            if (IsServer && _auth != null && BotPace > 0f)
            {
                AuthorityUpdate said = _auth.Impatience(Time.unscaledTime, _isRobot ??= p => _botPlayers.Contains(p) || _autoPlayers.Contains(p));
                if (said != null) Distribute(said);
            }
            if (_botAt < 0f) return;
            if (!IsServer || _auth == null || (_botPlayers.Count == 0 && _autoPlayers.Count == 0) || _auth.Game.Phase == Deck.Rules.Flow.FlowPhase.Over) { _botAt = -1f; return; }
            float now = Time.unscaledTime;
            if (now < _botAt) return;
            if (!Paced) { _botAt = -1f; RunBots(); return; }
            // Les robots jouent APRÈS les vrais joueurs : tant que l'un d'eux a un geste à faire dans ce tour, ils attendent
            // (comme en solo, retour des bêta-testeurs du 11 décembre : les anges frappaient « avant que les robots jouent leurs cartes »).
            if (Deck.UI.LocalGameController.BotsAfterMe && _auth.Players.Any(p => !_botPlayers.Contains(p) && !_autoPlayers.Contains(p) && _auth.Game.SeatCanAct(p)))
            { _botAt = now + 0.2f; _botWaitFrom = now; return; }
            if (ScreenBusy != null && ScreenBusy() > 0.5f && now - _botWaitFrom < Deck.UI.LocalGameController.BotScreenWait) { _botAt = now + 0.1f; return; }
            List<int> bots = _botPlayers.Union(_autoPlayers).OrderBy(p => p).ToList();
            bool acted = false;
            for (int k = 0; k < bots.Count && !acted; k++)
            {
                int idx = (_botNext + k) % bots.Count;
                AuthorityUpdate u = _auth.BotStep(bots[idx]);
                if (u == null || !u.Ok) continue;
                Distribute(u);
                acted = true;
                _botNext = (idx + 1) % bots.Count;
                PacedSteps++;
            }
            if (!acted) { _botAt = -1f; return; }
            _botWaitFrom = now;
            // Tous les joueurs présents ont fini leur tour (ou sont à terre) : la table n'attend plus que les robots, ils se dépêchent.
            bool someoneThinks = false;
            foreach (int p in _auth.Players)
            {
                if (_botPlayers.Contains(p) || _autoPlayers.Contains(p)) continue;
                PlayerView v = _auth.ViewFor(p);
                if (v != null && v.phase == "Combat" && !v.endedTurn && !v.downed) { someoneThinks = true; break; }
            }
            _botAt = now + (someoneThinks ? BotPace : BotPace * 0.5f);
            if (!Paced) { _botAt = -1f; RunBots(); } // le combat vient de finir : la suite (souvenirs, votes) d'un coup, comme avant
        }

        private void RunBots()
        {
            if (_auth == null || (_botPlayers.Count == 0 && _autoPlayers.Count == 0)) return;
            for (int guard = 0; guard < 500 && _auth.Game.Phase != Deck.Rules.Flow.FlowPhase.Over; guard++)
            {
                bool acted = false;
                foreach (int p in _botPlayers.Union(_autoPlayers).ToList())
                {
                    // En combat, un geste à la fois (voir Update) : chacun voit les cartes des robots et les coups des anges.
                    if (Paced) { if (_botAt < 0f) { _botAt = Time.unscaledTime + BotPace; _botWaitFrom = Time.unscaledTime; } return; }
                    AuthorityUpdate u = _auth.BotStep(p);
                    if (u == null || !u.Ok) continue;
                    Distribute(u);
                    acted = true;
                }
                if (!acted) break;
            }
        }

        /// <summary>Pour l'auto-test : la partie de l'hôte est-elle finie ?</summary>
        public bool HostGameOver => _auth != null && _auth.Game.Phase == Deck.Rules.Flow.FlowPhase.Over;
    }
}
