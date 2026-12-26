using System;
using System.IO;
using Deck.Rules.Arcana;
using UnityEngine;

namespace Deck.UI
{
    /// <summary>
    /// Le petit fichier du joueur sur SA machine : les morceaux de carte des héros cachés (demande de Loïc du 26 décembre ; un morceau par victoire :
    /// le Poisson pour celles de la table, le Chien pour celles du possédé ; la carte entière ouvre le héros : Rules/Arcana, Unlocks).
    /// Fichier « deblocages.txt » dans le dossier de données du jeu (Application.persistentDataPath) ; il contient « poisson,chien:2 ».
    /// Les règles ne lisent ni n'écrivent rien : elles disent seulement de quel héros une fin de partie donne un morceau (FlowView.over.piece).
    /// Essais : « -deck-tout-debloque » ouvre les deux héros ; « -deck-rien-debloque » fait comme si le fichier était vide. Une partie d'essai
    /// (« -deck-… ») gagnée par un robot ne donne rien au joueur : elle n'écrit ni ses morceaux de carte, ni ses pages, ni ses triches.
    /// </summary>
    public static class Profile
    {
        private static Unlocks _unlocked;
        private static bool _testAll, _testNone, _trial, _argsRead;

        public static string FilePath => Path.Combine(Application.persistentDataPath, "deblocages.txt");

        private static void ReadArgs()
        {
            if (_argsRead) return;
            _argsRead = true;
            foreach (string a in Environment.GetCommandLineArgs())
            {
                if (a == "-deck-tout-debloque") _testAll = true;
                if (a == "-deck-rien-debloque") _testNone = true;
                if (a != null && a.StartsWith("-deck-", StringComparison.Ordinal) && a != "-deck-steam") _trial = true;
            }
        }

        /// <summary>Les morceaux de carte gagnés sur cette machine (lus une fois).</summary>
        private static Unlocks Mine
        {
            get
            {
                if (_unlocked == null) Load();
                return _unlocked;
            }
        }

        public static void Load()
        {
            ReadArgs();
            string text = "";
            try { if (!_testNone && File.Exists(FilePath)) text = File.ReadAllText(FilePath); }
            catch (Exception e) { Debug.LogWarning("[PROFIL] fichier illisible : " + e.Message); }
            _unlocked = Unlocks.Parse(text);
            if (_testAll) _unlocked = Unlocks.Parse(string.Join(",", ArcanaContent.UnlockClasses));
        }

        /// <summary>Combien de morceaux de la carte de ce héros caché ce joueur a gagnés (0 à Unlocks.Pieces).</summary>
        public static int PiecesOf(string classId) => Mine.Count(classId);

        /// <summary>Ce héros est-il jouable sur cette machine ? (les quatre héros d'entrée le sont toujours)</summary>
        public static bool Open(string classId)
        {
            if (string.IsNullOrEmpty(classId)) return false;
            if (Array.IndexOf(ArcanaContent.UnlockClasses, classId) < 0) return true;
            return Mine.Whole(classId) || Cheat.Has(classId);
        }

        /// <summary>Une fin de partie que ce joueur a gagnée : un morceau de plus de la carte de ce héros. Rend son numéro (Unlocks.Pieces : le dernier, le héros
        /// s'ouvre), ou 0 si la carte était déjà entière. La triche n'y change rien : les bêta-testeurs, qui ont tout ouvert, gagnent et voient leurs morceaux.</summary>
        public static int AddPiece(string classId)
        {
            int n = Mine.Add(classId);
            if (n == 0) return 0;
            ReadArgs();
            if (!_trial && !_testNone) // essais : on ne touche pas au vrai fichier
            {
                try { File.WriteAllText(FilePath, Mine.Format()); }
                catch (Exception e) { Debug.LogWarning("[PROFIL] fichier non écrit : " + e.Message); }
            }
            Debug.Log("[PROFIL] morceau de carte (" + classId + ") : " + n + " sur " + Unlocks.Pieces);
            return n;
        }

        // ---------------------------------------------------------------- les Pages du Livre (20 décembre)

        private static int _pages = -1;

        /// <summary>Fichier « pages.txt », à côté de deblocages.txt : le nombre de Pages du Livre ouvertes sur cette machine (ArcanaPages).</summary>
        public static string PagesPath => Path.Combine(Application.persistentDataPath, "pages.txt");

        /// <summary>Les Pages du Livre ouvertes sur cette machine, triche comprise : c'est ce compte-là que lisent la partie et la Collection.</summary>
        public static int Pages => Cheat.Pages(EarnedPages);

        /// <summary>Les Pages du Livre gagnées par ce joueur (0 à ArcanaPages.Count), sans la triche. « -deck-tout-debloque » : toutes ; « -deck-rien-debloque » : aucune.</summary>
        public static int EarnedPages
        {
            get
            {
                if (_pages >= 0) return _pages;
                ReadArgs();
                string text = "";
                try { if (!_testNone && !_testAll && File.Exists(PagesPath)) text = File.ReadAllText(PagesPath); }
                catch (Exception e) { Debug.LogWarning("[PROFIL] pages illisibles : " + e.Message); }
                _pages = _testAll ? ArcanaPages.Count : _testNone ? 0 : ArcanaPages.Parse(text);
                return _pages;
            }
        }

        /// <summary>Une fin de partie que ce joueur a gagnée : la page suivante s'ouvre. Rend son numéro (0 : toutes étaient déjà ouvertes,
        /// ou la triche les montre déjà ; la page est alors gagnée quand même, sans son écran).</summary>
        public static int AddPage()
        {
            int before = EarnedPages, after = ArcanaPages.After(before, true);
            if (after == before) return 0;
            _pages = after;
            ReadArgs();
            if (!_trial && !_testNone && !_pagesTest)
            {
                try { File.WriteAllText(PagesPath, ArcanaPages.Format(_pages)); }
                catch (Exception e) { Debug.LogWarning("[PROFIL] pages non écrites : " + e.Message); }
            }
            Debug.Log("[PROFIL] page du Livre ouverte : " + after + " sur " + ArcanaPages.Count);
            return Cheat.Has(Cheats.PagesKey) ? 0 : after;
        }

        // ---------------------------------------------------------------- les codes de triche de la bêta (21 décembre)

        private static Cheats _cheats;

        /// <summary>Fichier « triches.txt », à côté des deux autres : ce que le menu « CODES DE TRICHE » a ouvert, à part de ce qui est gagné.</summary>
        public static string CheatsPath => Path.Combine(Application.persistentDataPath, "triches.txt");

        /// <summary>La triche posée (lue une fois). Un essai « -deck-… » ne lit ni n'écrit le fichier : il part toujours sans triche.</summary>
        private static Cheats Cheat
        {
            get
            {
                if (_cheats != null) return _cheats;
                ReadArgs();
                string text = "";
                try { if (!_trial && TitleMenu.CheatMenu && File.Exists(CheatsPath)) text = File.ReadAllText(CheatsPath); }
                catch (Exception e) { Debug.LogWarning("[PROFIL] triches illisibles : " + e.Message); }
                _cheats = Cheats.Parse(text);
                return _cheats;
            }
        }

        public static bool AnyCheat => Cheat.Any;
        public static bool Cheated(string key) => Cheat.Has(key);

        /// <summary>Ce héros (ou « pages ») est-il gagné pour de vrai, sans la triche ?</summary>
        public static bool Earned(string key) => key == Cheats.PagesKey ? EarnedPages >= ArcanaPages.Count : Mine.Whole(key);

        /// <summary>Pose ou enlève la triche d'un héros ou des Pages du Livre (« pages »), et l'écrit.</summary>
        public static void SetCheat(string key, bool on) { if (Cheat.Set(key, on)) SaveCheats(); }

        /// <summary>Ouvre tout ce qui n'est pas déjà gagné.</summary>
        public static void CheatAll()
        {
            bool changed = false;
            foreach (string key in Cheats.Keys) if (!Earned(key)) changed |= Cheat.Set(key, true);
            if (changed) SaveCheats();
        }

        /// <summary>Enlève toute la triche : il reste exactement ce que le joueur a gagné.</summary>
        public static void ClearCheats() { if (!Cheat.Any) return; Cheat.Clear(); SaveCheats(); }

        private static void SaveCheats()
        {
            Debug.Log("[PROFIL] triche : « " + _cheats.Format() + " »");
            if (_trial) return;
            try { File.WriteAllText(CheatsPath, _cheats.Format()); }
            catch (Exception e) { Debug.LogWarning("[PROFIL] triches non écrites : " + e.Message); }
        }

        /// <summary>Pour le test : un nombre de pages donné, sans fichier.</summary>
        public static void DebugSetPages(int n) { _pagesTest = true; _pages = Math.Max(0, Math.Min(ArcanaPages.Count, n)); }
        private static bool _pagesTest;

        /// <summary>Pour le test : repartir de ce que dirait le fichier (« poisson », « chien:2 »), sans y toucher.</summary>
        public static void DebugSet(params string[] ids)
        {
            ReadArgs(); _testNone = true; _testAll = false;
            _unlocked = Unlocks.Parse(string.Join(",", ids ?? new string[0]));
        }
    }
}
