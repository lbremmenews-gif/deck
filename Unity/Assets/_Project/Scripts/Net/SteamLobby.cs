#if !(UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX || STEAMWORKS_WIN || STEAMWORKS_LIN_OSX)
#define DISABLESTEAMWORKS
#endif

using System;
using System.Collections.Generic;
using Deck.UI;
using UnityEngine;
#if !DISABLESTEAMWORKS
using Steamworks;
#endif

namespace Deck.Net
{
    /// <summary>
    /// Les salons Steam (demande de Loïc du 21 décembre). Le jeu en ligne reste le même : une session Unity par relais, qu'on rejoint
    /// avec son code (OnlineGame). Le salon Steam ne fait que porter ce code : quand l'hôte crée une table, un salon Steam s'ouvre
    /// avec le code dedans. Un ami qui clique « Rejoindre la partie » dans sa liste d'amis Steam, ou sur une invitation, entre dans ce
    /// salon, y lit le code, et le jeu rejoint la table comme s'il l'avait tapé. Les parties publiques sont les salons ouverts à tous.
    /// Sans Steam, rien de tout cela : le code marche comme avant.
    ///
    /// Avec l'application d'essai 480, des milliers de jeux partagent les mêmes salons : chaque salon porte « jeu = melchisedec »
    /// et la version du jeu, et la recherche ne garde que ceux-là.
    /// </summary>
    public static class SteamLobby
    {
        public const string GameKey = "jeu", GameValue = "melchisedec";
        public const int MaxMembers = LobbyState.MaxSeats;

        public sealed class Entry
        {
            public ulong id;
            public string host = "";
            public int players;
            public int max = MaxMembers;
        }

        public sealed class Friend
        {
            public ulong id;
            public string name = "";
            public bool playing;   // il est déjà dans ce jeu
        }

        public static bool Available => SteamService.Ready;
        /// <summary>Le salon où l'on est (0 : aucun).</summary>
        public static ulong Current { get; private set; }
        public static bool IsOwner { get; private set; }
        public static bool IsPublic { get; private set; }
        /// <summary>Le code de la table lue dans un salon rejoint (invitation, liste d'amis, partie publique). OnlineGame le rejoint.</summary>
        public static event Action<string> JoinCode;
        /// <summary>Une phrase à montrer au joueur (salon introuvable, autre version…).</summary>
        public static event Action<string> Message;
        private static string _pendingCode;
        private static string _hostCode = "", _hostBuild = "", _hostName = "";
        private static bool _wantPublic;
        private static int _players = 1;
        private static bool _started;

        /// <summary>Un code arrivé avant qu'OnlineGame n'écoute (jeu lancé par une invitation) : le prendre une fois.</summary>
        public static string TakePending() { string c = _pendingCode; _pendingCode = null; return c; }

        private static void Say(string text) { Debug.Log("[STEAM] " + text); Message?.Invoke(text); }

        private static void GiveCode(string code)
        {
            if (string.IsNullOrEmpty(code)) return;
            if (JoinCode != null) JoinCode(code);
            else _pendingCode = code;
        }

#if DISABLESTEAMWORKS
        public static void Boot() { }
        public static void Host(string code, bool isPublic, string build, string hostName) { }
        public static void SetPublic(bool on) { }
        public static void UpdateState(int players, bool started) { }
        public static void Leave() { }
        public static void Join(ulong lobby) { }
        public static void RequestPublic(Action<List<Entry>> done) { done?.Invoke(new List<Entry>()); }
        public static bool InviteOverlay() => false;
        public static List<Friend> OnlineFriends() => new List<Friend>();
        public static bool InviteFriend(ulong friend) => false;
#else
        private static bool _booted;
        private static Callback<GameLobbyJoinRequested_t> _joinRequested;
        private static Callback<GameRichPresenceJoinRequested_t> _richJoin;
        private static Callback<LobbyEnter_t> _entered;
        private static CallResult<LobbyCreated_t> _created;
        private static CallResult<LobbyMatchList_t> _matchList;

        /// <summary>Branche les callbacks de Steam (une fois). Sans Steam, ne fait rien.</summary>
        public static void Boot()
        {
            if (_booted || !SteamService.Ready) return;
            _booted = true;
            _joinRequested = Callback<GameLobbyJoinRequested_t>.Create(OnJoinRequested);
            _richJoin = Callback<GameRichPresenceJoinRequested_t>.Create(OnRichJoin);
            _entered = Callback<LobbyEnter_t>.Create(OnEntered);
            _created = CallResult<LobbyCreated_t>.Create(OnCreated);
            _matchList = CallResult<LobbyMatchList_t>.Create(OnMatchList);
            // jeu lancé par Steam depuis une invitation : « +connect_lobby 1234567890 »
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < args.Length; i++)
                if (args[i] == "+connect_lobby" && ulong.TryParse(args[i + 1], out ulong id)) Join(id);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _booted = false; Current = 0; IsOwner = false; IsPublic = false; _pendingCode = null; JoinCode = null; Message = null;
            _hostCode = ""; _started = false; _players = 1;
        }

        // ---------------------------------------------------------------- hôte

        /// <summary>L'hôte vient d'ouvrir sa table (code reçu du relais) : un salon Steam s'ouvre avec ce code. Amis seulement, ou public.</summary>
        public static void Host(string code, bool isPublic, string build, string hostName)
        {
            Boot();
            if (!Available || string.IsNullOrEmpty(code)) return;
            if (Current != 0) LeaveSteamLobby();
            _hostCode = code; _hostBuild = build ?? ""; _hostName = hostName ?? ""; _wantPublic = isPublic; _players = 1; _started = false;
            SteamAPICall_t call = SteamMatchmaking.CreateLobby(isPublic ? ELobbyType.k_ELobbyTypePublic : ELobbyType.k_ELobbyTypeFriendsOnly, MaxMembers);
            _created.Set(call);
            Debug.Log("[STEAM] ouverture d'un salon " + (isPublic ? "public" : "entre amis") + " pour la table " + code);
        }

        private static void OnCreated(LobbyCreated_t r, bool ioFailure)
        {
            if (ioFailure || r.m_eResult != EResult.k_EResultOK) { Say("Steam n'a pas ouvert de salon (" + r.m_eResult + "). Le code marche toujours."); return; }
            var lobby = new CSteamID(r.m_ulSteamIDLobby);
            if (string.IsNullOrEmpty(_hostCode)) { SteamMatchmaking.LeaveLobby(lobby); return; }   // l'hôte est parti entre-temps
            Current = r.m_ulSteamIDLobby;
            IsOwner = true;
            IsPublic = _wantPublic;
            SteamMatchmaking.SetLobbyData(lobby, GameKey, GameValue);
            SteamMatchmaking.SetLobbyData(lobby, "code", _hostCode);
            SteamMatchmaking.SetLobbyData(lobby, "build", _hostBuild);
            SteamMatchmaking.SetLobbyData(lobby, "hote", string.IsNullOrEmpty(_hostName) ? SteamService.PersonaName : _hostName);
            WriteState();
            Debug.Log("[STEAM] salon ouvert : " + Current);
        }

        /// <summary>L'hôte ouvre sa table au public, ou la referme aux seuls amis.</summary>
        public static void SetPublic(bool on)
        {
            _wantPublic = on;
            if (!Available || Current == 0 || !IsOwner) return;
            if (SteamMatchmaking.SetLobbyType(new CSteamID(Current), on ? ELobbyType.k_ELobbyTypePublic : ELobbyType.k_ELobbyTypeFriendsOnly)) IsPublic = on;
        }

        /// <summary>Le nombre de joueurs à la table et « partie lancée » : pour la liste des parties publiques et le statut des amis.</summary>
        public static void UpdateState(int players, bool started)
        {
            if (players == _players && started == _started) return;
            _players = players; _started = started;
            if (!Available) return;
            WriteState();
        }

        private static void WriteState()
        {
            SteamService.SetStatus(_started ? "En partie (" + _players + " joueurs)" : "À la table, " + _players + " sur " + MaxMembers);
            if (Current == 0 || !IsOwner) return;
            var lobby = new CSteamID(Current);
            SteamMatchmaking.SetLobbyData(lobby, "places", _players.ToString());
            SteamMatchmaking.SetLobbyData(lobby, "etat", _started ? "partie" : "salon");
        }

        // ---------------------------------------------------------------- invité

        /// <summary>Entrer dans un salon (partie publique choisie, invitation) : le code de sa table arrive par JoinCode.</summary>
        public static void Join(ulong lobby)
        {
            if (!Available || lobby == 0) return;
            if (Current == lobby) { ReadCode(lobby); return; }
            if (Current != 0) LeaveSteamLobby();
            SteamMatchmaking.JoinLobby(new CSteamID(lobby));
        }

        private static void OnJoinRequested(GameLobbyJoinRequested_t r)
        {
            Debug.Log("[STEAM] demande de rejoindre le salon " + r.m_steamIDLobby.m_SteamID + " (ami " + r.m_steamIDFriend.m_SteamID + ")");
            Join(r.m_steamIDLobby.m_SteamID);
        }

        private static void OnRichJoin(GameRichPresenceJoinRequested_t r)
        {
            // « +connect_lobby 123 » posé par Steam : même chose qu'une demande de salon
            string[] parts = (r.m_rgchConnect ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i + 1 < parts.Length; i++)
                if (parts[i] == "+connect_lobby" && ulong.TryParse(parts[i + 1], out ulong id)) { Join(id); return; }
        }

        private static void OnEntered(LobbyEnter_t r)
        {
            if (r.m_EChatRoomEnterResponse != (uint)EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess)
            {
                Say("Impossible d'entrer dans ce salon Steam : il est plein ou fermé.");
                return;
            }
            var lobby = new CSteamID(r.m_ulSteamIDLobby);
            Current = r.m_ulSteamIDLobby;
            IsOwner = SteamMatchmaking.GetLobbyOwner(lobby) == SteamUser.GetSteamID();
            if (IsOwner) return;   // l'hôte lui-même (création) : rien à rejoindre
            ReadCode(Current);
        }

        private static void ReadCode(ulong id)
        {
            var lobby = new CSteamID(id);
            if (SteamMatchmaking.GetLobbyData(lobby, GameKey) != GameValue) { Say("Ce salon Steam n'est pas une table de Melchisedec."); LeaveSteamLobby(); return; }
            string build = SteamMatchmaking.GetLobbyData(lobby, "build");
            if (!string.IsNullOrEmpty(build) && build != BuildStamp.Value)
            {
                Say("Cette table joue une autre version du jeu (" + build + "). Il faut le même dossier de jeu que l'hôte.");
                LeaveSteamLobby();
                return;
            }
            string code = SteamMatchmaking.GetLobbyData(lobby, "code");
            if (string.IsNullOrEmpty(code)) { Say("Ce salon Steam n'a pas de code de table."); LeaveSteamLobby(); return; }
            Debug.Log("[STEAM] code lu dans le salon : " + code);
            GiveCode(code);
        }

        /// <summary>On quitte la table : on quitte aussi son salon Steam.</summary>
        public static void Leave()
        {
            _hostCode = "";
            _started = false; _players = 1;
            if (!Available) return;
            LeaveSteamLobby();
            SteamService.ClearStatus();
        }

        private static void LeaveSteamLobby()
        {
            if (Current != 0) SteamMatchmaking.LeaveLobby(new CSteamID(Current));
            Current = 0; IsOwner = false; IsPublic = false;
        }

        // ---------------------------------------------------------------- parties publiques

        private static Action<List<Entry>> _listDone;

        /// <summary>Les tables publiques ouvertes (même version du jeu, pas encore lancées), les plus proches d'abord.</summary>
        public static void RequestPublic(Action<List<Entry>> done)
        {
            Boot();
            if (!Available) { done?.Invoke(new List<Entry>()); return; }
            _listDone = done;
            SteamMatchmaking.AddRequestLobbyListStringFilter(GameKey, GameValue, ELobbyComparison.k_ELobbyComparisonEqual);
            SteamMatchmaking.AddRequestLobbyListStringFilter("etat", "salon", ELobbyComparison.k_ELobbyComparisonEqual);
            SteamMatchmaking.AddRequestLobbyListStringFilter("build", BuildStamp.Value, ELobbyComparison.k_ELobbyComparisonEqual);
            SteamMatchmaking.AddRequestLobbyListFilterSlotsAvailable(1);
            SteamMatchmaking.AddRequestLobbyListDistanceFilter(ELobbyDistanceFilter.k_ELobbyDistanceFilterWorldwide);
            SteamMatchmaking.AddRequestLobbyListResultCountFilter(30);
            _matchList.Set(SteamMatchmaking.RequestLobbyList());
        }

        private static void OnMatchList(LobbyMatchList_t r, bool ioFailure)
        {
            var list = new List<Entry>();
            if (!ioFailure)
                for (int i = 0; i < (int)r.m_nLobbiesMatching; i++)
                {
                    CSteamID id = SteamMatchmaking.GetLobbyByIndex(i);
                    int.TryParse(SteamMatchmaking.GetLobbyData(id, "places"), out int players);
                    list.Add(new Entry
                    {
                        id = id.m_SteamID,
                        host = SteamMatchmaking.GetLobbyData(id, "hote"),
                        players = Math.Max(players, SteamMatchmaking.GetNumLobbyMembers(id)),
                        max = MaxMembers,
                    });
                }
            Action<List<Entry>> done = _listDone; _listDone = null;
            done?.Invoke(list);
        }

        // ---------------------------------------------------------------- inviter

        /// <summary>Ouvre la fenêtre d'invitation de Steam (overlay). Faux si l'overlay n'est pas là : le jeu montre alors sa liste (OnlineFriends).</summary>
        public static bool InviteOverlay()
        {
            if (!Available || Current == 0 || !SteamService.OverlayOn) return false;
            SteamFriends.ActivateGameOverlayInviteDialog(new CSteamID(Current));
            return true;
        }

        /// <summary>Les amis Steam en ligne, ceux qui jouent déjà à ce jeu d'abord.</summary>
        public static List<Friend> OnlineFriends()
        {
            var list = new List<Friend>();
            if (!Available) return list;
            int n = SteamFriends.GetFriendCount(EFriendFlags.k_EFriendFlagImmediate);
            for (int i = 0; i < n; i++)
            {
                CSteamID f = SteamFriends.GetFriendByIndex(i, EFriendFlags.k_EFriendFlagImmediate);
                EPersonaState st = SteamFriends.GetFriendPersonaState(f);
                if (st == EPersonaState.k_EPersonaStateOffline) continue;
                bool playing = SteamFriends.GetFriendGamePlayed(f, out FriendGameInfo_t g) && g.m_gameID.AppID().m_AppId == SteamService.AppId;
                list.Add(new Friend { id = f.m_SteamID, name = SteamFriends.GetFriendPersonaName(f), playing = playing });
            }
            list.Sort((a, b) => a.playing != b.playing ? (a.playing ? -1 : 1) : string.Compare(a.name, b.name, StringComparison.OrdinalIgnoreCase));
            return list;
        }

        /// <summary>Envoie une invitation Steam à cet ami (il la voit dans son chat Steam).</summary>
        public static bool InviteFriend(ulong friend)
        {
            if (!Available || Current == 0) return false;
            return SteamMatchmaking.InviteUserToLobby(new CSteamID(Current), new CSteamID(friend));
        }
#endif
    }
}
