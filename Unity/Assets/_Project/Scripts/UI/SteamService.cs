#if !(UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX || STEAMWORKS_WIN || STEAMWORKS_LIN_OSX)
#define DISABLESTEAMWORKS
#endif

using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
#if !DISABLESTEAMWORKS
using Steamworks;
#endif

namespace Deck.UI
{
    /// <summary>
    /// Steam (demande de Loïc du 21 décembre : « prépare le jeu pour Steam »). Bibliothèque Steamworks.NET, rangée dans
    /// Unity/Packages/com.rlabrecque.steamworks.net (copiée dans le projet : pas besoin de git sur le PC pour l'installer).
    ///
    /// Tant que Loïc n'a pas sa propre page Steamworks, le jeu se présente sous le numéro d'essai de Valve, 480 (« Spacewar ») :
    /// fichier Unity/steam_appid.txt, recopié à côté de Melchisedec.exe à chaque build (Editor/SteamAppIdCopy.cs). Le jour où le
    /// jeu a son numéro, on le met dans ce fichier et dans RealAppId ci-dessous, et rien d'autre ne change.
    ///
    /// Sans Steam (Steam fermé, fichier absent, essais automatiques « -deck-… ») : Ready reste faux et le jeu marche comme avant,
    /// avec le code de partie. « -deck-steam » force Steam même pendant un essai.
    /// </summary>
    public static class SteamService
    {
        /// <summary>Le numéro du jeu sur Steam. 480 = l'application d'essai de Valve, en attendant la page Steamworks de Loïc.</summary>
        public const uint TestAppId = 480;
        /// <summary>Le vrai numéro, quand il existera (0 : pas encore). Le jeu ne se relance par Steam que si ce numéro est posé.</summary>
        public const uint RealAppId = 0;

        public static bool Ready { get; private set; }
        public static uint AppId { get; private set; }
        public static bool IsTestApp => AppId == TestAppId;
        /// <summary>Pourquoi Steam n'est pas là (pour le journal et l'écran d'accueil).</summary>
        public static string Why { get; private set; } = "";
        private static bool _tried;

        /// <summary>Appelé chaque image par le petit objet de Steam (callbacks : invitations, salons, succès).</summary>
        public static event Action Tick;

        /// <summary>Au lancement du jeu, avant la première scène.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot() => Init();

        /// <summary>Éditeur sans rechargement du code : chaque lecture repart de zéro.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _tried = false; Ready = false; AppId = 0; Why = ""; Tick = null; }

        public static bool Init()
        {
            if (_tried) return Ready;
            _tried = true;
#if DISABLESTEAMWORKS
            Why = "plateforme sans Steam";
            return false;
#else
            string[] args = Environment.GetCommandLineArgs();
            bool force = Array.IndexOf(args, "-deck-steam") >= 0;
            bool test = false;
            foreach (string a in args) if (a.StartsWith("-deck-") && a != "-deck-steam") test = true;
            if ((test && !force) || Array.IndexOf(args, "-sans-steam") >= 0)
            {
                Why = "essai automatique (pas de Steam)";
                Debug.Log("[STEAM] " + Why);
                return false;
            }
            try
            {
                if (RealAppId != 0 && !Application.isEditor && SteamAPI.RestartAppIfNecessary(new AppId_t(RealAppId)))
                {
                    // lancé hors de Steam : Steam relance le jeu lui-même, celui-ci s'arrête
                    Application.Quit();
                    return false;
                }
                if (!Packsize.Test()) { Why = "Steamworks.NET mal construit (Packsize)"; Debug.LogWarning("[STEAM] " + Why); return false; }
                if (!DllCheck.Test()) { Why = "steam_api64.dll pas à la bonne version"; Debug.LogWarning("[STEAM] " + Why); return false; }
                ESteamAPIInitResult r = SteamAPI.InitEx(out string err);
                if (r != ESteamAPIInitResult.k_ESteamAPIInitResult_OK)
                {
                    Why = r == ESteamAPIInitResult.k_ESteamAPIInitResult_NoSteamClient ? "Steam n'est pas ouvert" : "Steam refuse : " + err;
                    Debug.Log("[STEAM] pas de Steam : " + Why);
                    return false;
                }
            }
            catch (DllNotFoundException e)
            {
                Why = "steam_api64.dll introuvable";
                Debug.LogWarning("[STEAM] " + Why + " : " + e.Message);
                return false;
            }
            catch (Exception e)
            {
                Why = "erreur : " + e.Message;
                Debug.LogWarning("[STEAM] " + Why);
                return false;
            }
            Ready = true;
            AppId = SteamUtils.GetAppID().m_AppId;
            Debug.Log("[STEAM] prêt : application " + AppId + (IsTestApp ? " (essai Spacewar)" : "") + ", joueur « " + PersonaName + " »");
            var go = new GameObject("Steam");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<SteamPump>();
            SteamAchievements.Init();
            return true;
#endif
        }

        /// <summary>Le nom Steam du joueur (vide sans Steam) : il sert de nom par défaut à la table.</summary>
        public static string PersonaName
        {
            get
            {
#if !DISABLESTEAMWORKS
                if (Ready) { try { return SteamFriends.GetPersonaName() ?? ""; } catch (Exception) { } }
#endif
                return "";
            }
        }

        /// <summary>Ce que les amis lisent sous le nom du joueur dans leur liste Steam (« Au salon, 2 sur 4 », « En partie, étage 2 »).</summary>
        public static void SetStatus(string text)
        {
#if !DISABLESTEAMWORKS
            if (!Ready) return;
            try { SteamFriends.SetRichPresence("status", text ?? ""); } catch (Exception) { }
#endif
        }

        public static void ClearStatus()
        {
#if !DISABLESTEAMWORKS
            if (!Ready) return;
            try { SteamFriends.ClearRichPresence(); } catch (Exception) { }
#endif
        }

        /// <summary>L'overlay Steam (Maj+Tab) est-il là ? Sans lui, la fenêtre d'invitation de Steam ne s'ouvre pas : le jeu montre sa propre liste d'amis.</summary>
        public static bool OverlayOn
        {
            get
            {
#if !DISABLESTEAMWORKS
                if (Ready) { try { return SteamUtils.IsOverlayEnabled(); } catch (Exception) { } }
#endif
                return false;
            }
        }

#if !DISABLESTEAMWORKS
        private sealed class SteamPump : MonoBehaviour
        {
            private void Update()
            {
                if (!Ready) return;
                try { SteamAPI.RunCallbacks(); }
                catch (Exception e) { Debug.LogWarning("[STEAM] callbacks : " + e.Message); }
                try { Tick?.Invoke(); }
                catch (Exception e) { Debug.LogException(e); }
            }

            private void OnApplicationQuit()
            {
                if (!Ready) return;
                SteamAchievements.Flush();
                ClearStatus();
                SteamAPI.Shutdown();
                Ready = false;
            }
        }
#endif
    }

    /// <summary>
    /// Les succès Steam. Ils sont aussi écrits dans « succes.txt » (dossier de données du jeu) : gagnés sans Steam, ils partent vers
    /// Steam au prochain lancement avec Steam. Les noms (API names) sont ceux à créer à l'identique sur la page Steamworks du jeu.
    /// Avec l'application d'essai 480, Steam ne connaît que les succès de Spacewar : deux d'entre eux servent de témoins (TestMap).
    /// </summary>
    public static class SteamAchievements
    {
        public struct Def { public string Id, Name, Text; public Def(string id, string name, string text) { Id = id; Name = name; Text = text; } }

        /// <summary>La liste des succès, à recopier dans Steamworks (Stats &amp; Achievements) le jour où le jeu a sa page.</summary>
        public static readonly Def[] All =
        {
            new Def("PREMIERE_PARTIE", "Première page", "Finir une partie."),
            new Def("VICTOIRE_RESTES", "Les Restes l'emportent", "Battre Melchisedec avec la table."),
            new Def("VICTOIRE_POSSEDE", "Le pain est servi", "Gagner en étant le possédé."),
            new Def("EXORCISTE", "Délivrance", "Démasquer le possédé au tribunal."),
            new Def("POISSON", "Le bocal", "Débloquer le Poisson."),
            new Def("CHIEN", "Sous la table", "Débloquer le Chien."),
            new Def("COUP_DU_SIECLE", "Le coup du siècle", "Faire le plus gros coup de la partie."),
            new Def("MOULIN", "Le moulin", "Jouer le plus de cartes en un tour dans la partie."),
            new Def("EN_LIGNE", "Autour de la table", "Finir une partie en ligne avec des amis."),
            new Def("QUATRE_HEROS", "Toute la ménagerie", "Gagner avec le Rat, le Crapaud, le Hibou et le Serpent."),
            new Def("TOUTES_PAGES", "Le Livre ouvert", "Ouvrir toutes les Pages du Livre."),
        };

        /// <summary>Application d'essai 480 : ces succès allument ceux de Spacewar, pour voir que la liaison marche.</summary>
        private static readonly Dictionary<string, string> TestMap = new Dictionary<string, string>
        {
            { "PREMIERE_PARTIE", "ACH_TRAVEL_FAR_SINGLE" },
            { "VICTOIRE_RESTES", "ACH_WIN_ONE_GAME" },
        };

        private static HashSet<string> _have;
        private static bool _dirty;

        public static string FilePath => Path.Combine(Application.persistentDataPath, "succes.txt");
        public static string WinsPath => Path.Combine(Application.persistentDataPath, "victoires.txt");

        public static IReadOnlyCollection<string> Have { get { Load(); return _have; } }

        private static void Load()
        {
            if (_have != null) return;
            _have = new HashSet<string>();
            try
            {
                if (File.Exists(FilePath))
                    foreach (string s in File.ReadAllText(FilePath).Split(new[] { ',', '\n', '\r', ' ' }, StringSplitOptions.RemoveEmptyEntries)) _have.Add(s.Trim());
            }
            catch (Exception e) { Debug.LogWarning("[SUCCÈS] fichier illisible : " + e.Message); }
        }

        /// <summary>Au lancement avec Steam : les succès gagnés sans Steam y partent.</summary>
        internal static void Init()
        {
            Load();
            foreach (string id in _have) PushToSteam(id);
            Heroes();
            Flush();
        }

        /// <summary>Gagne ce succès (une fois). Les essais automatiques n'écrivent rien.</summary>
        public static void Unlock(string id)
        {
            if (string.IsNullOrEmpty(id) || Application.isBatchMode) return;
            foreach (string a in Environment.GetCommandLineArgs()) if (a.StartsWith("-deck-") && a != "-deck-steam") return;
            Load();
            if (_have.Add(id))
            {
                Debug.Log("[SUCCÈS] " + id);
                try { File.WriteAllText(FilePath, string.Join(",", _have)); }
                catch (Exception e) { Debug.LogWarning("[SUCCÈS] fichier non écrit : " + e.Message); }
            }
            PushToSteam(id);
            Flush();
        }

        private static void PushToSteam(string id)
        {
#if DISABLESTEAMWORKS
            return;
#else
            if (!SteamService.Ready) return;
            string api = id;
            if (SteamService.IsTestApp) { if (!TestMap.TryGetValue(id, out api)) return; }
            try
            {
                if (SteamUserStats.GetAchievement(api, out bool done) && done) return;
                if (SteamUserStats.SetAchievement(api)) _dirty = true;
                else Debug.Log("[SUCCÈS] Steam ne connaît pas « " + api + " » (à créer sur la page Steamworks)");
            }
            catch (Exception e) { Debug.LogWarning("[SUCCÈS] " + e.Message); }
#endif
        }

        internal static void Flush()
        {
#if DISABLESTEAMWORKS
            return;
#else
            if (!_dirty || !SteamService.Ready) return;
            try { SteamUserStats.StoreStats(); _dirty = false; } catch (Exception e) { Debug.LogWarning("[SUCCÈS] " + e.Message); }
#endif
        }

        /// <summary>Les héros cachés dont ce joueur a la carte entière : quand elle se recolle à l'écran (CombatScreen.SteamHeroCheck), et au lancement suivant s'il est parti avant.</summary>
        public static void Heroes()
        {
            if (Profile.Earned("poisson")) Unlock("POISSON");
            if (Profile.Earned("chien")) Unlock("CHIEN");
        }

        /// <summary>
        /// La fin d'une partie, vue par ce joueur (appelé une fois par l'écran de fin) : quels succès elle donne.
        /// online : partie en ligne avec au moins un autre joueur humain.
        /// </summary>
        public static void GameOver(Deck.Rules.Flow.FlowView f, bool online)
        {
            if (f == null || f.over == null) return;
            Deck.Rules.Flow.OverV o = f.over;
            bool possessed = o.possessedPlayer >= 0 && o.possessedPlayer == f.player;
            bool restes = o.winner == "restes";
            bool won = restes ? !possessed : possessed;
            Unlock("PREMIERE_PARTIE");
            if (online) Unlock("EN_LIGNE");
            if (restes && !possessed) Unlock("VICTOIRE_RESTES");
            if (!restes && possessed) Unlock("VICTOIRE_POSSEDE");
            if (restes && o.exorcisms > 0 && !possessed) Unlock("EXORCISTE");
            if (o.awards != null)
                foreach (Deck.Rules.Flow.AwardV a in o.awards)
                {
                    if (a.player != f.player) continue;
                    if (a.key == "coup_du_siecle") Unlock("COUP_DU_SIECLE");
                    if (a.key == "moulin") Unlock("MOULIN");
                }
            if (Profile.EarnedPages >= Deck.Rules.Arcana.ArcanaPages.Count) Unlock("TOUTES_PAGES");
            if (won && !string.IsNullOrEmpty(f.classId)) WinWith(f.classId);
        }

        /// <summary>Les héros avec lesquels ce joueur a gagné (fichier victoires.txt) : les quatre héros d'entrée donnent « Toute la ménagerie ».</summary>
        private static void WinWith(string cls)
        {
            if (Application.isBatchMode) return;
            foreach (string a in Environment.GetCommandLineArgs()) if (a.StartsWith("-deck-") && a != "-deck-steam") return;
            var wins = new HashSet<string>();
            try { if (File.Exists(WinsPath)) foreach (string s in File.ReadAllText(WinsPath).Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)) wins.Add(s.Trim()); } catch (Exception) { }
            if (wins.Add(cls)) { try { File.WriteAllText(WinsPath, string.Join(",", wins)); } catch (Exception) { } }
            if (wins.Contains("rat") && wins.Contains("crapaud") && wins.Contains("hibou") && wins.Contains("serpent")) Unlock("QUATRE_HEROS");
        }
    }
}
