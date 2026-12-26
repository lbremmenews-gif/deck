using System;
using System.Collections.Generic;
using System.IO;
using Deck.Rules.Arcana;
using UnityEngine;

namespace Deck.UI
{
    /// <summary>
    /// Le petit fichier du joueur sur SA machine : les héros qu'il a débloqués (demande de Loïc du 9 décembre :
    /// le Poisson quand les héros battent Melchisédech, le Chien quand le possédé gagne avec Melchisédech).
    /// Fichier « deblocages.txt » dans le dossier de données du jeu (Application.persistentDataPath) ; il contient « poisson,chien ».
    /// Les règles ne lisent ni n'écrivent rien : elles disent seulement ce qu'une fin de partie ouvre (FlowView.over.unlock).
    /// Essais : « -deck-tout-debloque » ouvre les deux héros sans toucher au fichier ; « -deck-rien-debloque » fait comme si le fichier était vide.
    /// </summary>
    public static class Profile
    {
        private static List<string> _unlocked;
        private static bool _testAll, _testNone, _argsRead;

        public static string FilePath => Path.Combine(Application.persistentDataPath, "deblocages.txt");

        private static void ReadArgs()
        {
            if (_argsRead) return;
            _argsRead = true;
            foreach (string a in Environment.GetCommandLineArgs())
            {
                if (a == "-deck-tout-debloque") _testAll = true;
                if (a == "-deck-rien-debloque") _testNone = true;
            }
        }

        /// <summary>Les héros débloqués sur cette machine (lus une fois).</summary>
        public static List<string> Unlocked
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
            if (_testAll) foreach (string id in ArcanaContent.UnlockClasses) if (!_unlocked.Contains(id)) _unlocked.Add(id);
        }

        /// <summary>Ce héros est-il jouable sur cette machine ? (les quatre héros d'entrée le sont toujours)</summary>
        public static bool Open(string classId)
        {
            if (string.IsNullOrEmpty(classId)) return false;
            if (Array.IndexOf(ArcanaContent.UnlockClasses, classId) < 0) return true;
            return Unlocked.Contains(classId) || Cheat.Has(classId);
        }

        /// <summary>Une fin de partie ouvre ce héros. Vrai s'il est nouveau pour ce joueur : c'est alors qu'on montre l'écran « Nouveau héros ».</summary>
        public static bool Add(string classId)
        {
            if (!Unlocks.Add(Unlocked, classId)) return false;
            ReadArgs();
            bool news = !Cheat.Has(classId); // déjà ouvert par la triche : il est gagné pour de vrai, sans l'écran « Nouveau héros »
            if (_testAll || _testNone) return news; // essais : on ne touche pas au vrai fichier
            try { File.WriteAllText(FilePath, Unlocks.Format(_unlocked)); }
            catch (Exception e) { Debug.LogWarning("[PROFIL] fichier non écrit : " + e.Message); }
            return news;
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
            if (!_testAll && !_testNone && !_pagesTest)
            {
                try { File.WriteAllText(PagesPath, ArcanaPages.Format(_pages)); }
                catch (Exception e) { Debug.LogWarning("[PROFIL] pages non écrites : " + e.Message); }
            }
            Debug.Log("[PROFIL] page du Livre ouverte : " + after + " sur " + ArcanaPages.Count);
            return Cheat.Has(Cheats.PagesKey) ? 0 : after;
        }

        // ---------------------------------------------------------------- les codes de triche de la bêta (21 décembre)

        private static Cheats _cheats;
        private static bool _cheatFile;

        /// <summary>Fichier « triches.txt », à côté des deux autres : ce que le menu « CODES DE TRICHE » a ouvert, à part de ce qui est gagné.</summary>
        public static string CheatsPath => Path.Combine(Application.persistentDataPath, "triches.txt");

        /// <summary>La triche posée (lue une fois). Un essai « -deck-… » ne lit ni n'écrit le fichier : il part toujours sans triche.</summary>
        private static Cheats Cheat
        {
            get
            {
                if (_cheats != null) return _cheats;
                _cheatFile = true;
                foreach (string a in Environment.GetCommandLineArgs())
                    if (a != null && a.StartsWith("-deck-", StringComparison.Ordinal) && a != "-deck-steam") _cheatFile = false;
                string text = "";
                try { if (_cheatFile && TitleMenu.CheatMenu && File.Exists(CheatsPath)) text = File.ReadAllText(CheatsPath); }
                catch (Exception e) { Debug.LogWarning("[PROFIL] triches illisibles : " + e.Message); }
                _cheats = Cheats.Parse(text);
                return _cheats;
            }
        }

        public static bool AnyCheat => Cheat.Any;
        public static bool Cheated(string key) => Cheat.Has(key);

        /// <summary>Ce héros (ou « pages ») est-il gagné pour de vrai, sans la triche ?</summary>
        public static bool Earned(string key) => key == Cheats.PagesKey ? EarnedPages >= ArcanaPages.Count : Unlocked.Contains(key);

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
            if (!_cheatFile) return;
            try { File.WriteAllText(CheatsPath, _cheats.Format()); }
            catch (Exception e) { Debug.LogWarning("[PROFIL] triches non écrites : " + e.Message); }
        }

        /// <summary>Pour le test : un nombre de pages donné, sans fichier.</summary>
        public static void DebugSetPages(int n) { _pagesTest = true; _pages = Math.Max(0, Math.Min(ArcanaPages.Count, n)); }
        private static bool _pagesTest;

        /// <summary>Pour le test : repartir d'une liste donnée, sans fichier.</summary>
        public static void DebugSet(params string[] ids)
        {
            _argsRead = true; _testNone = true; _testAll = false;
            _unlocked = Unlocks.Parse(string.Join(",", ids ?? new string[0]));
        }
    }
}
