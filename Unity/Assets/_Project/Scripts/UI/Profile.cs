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
            return Unlocked.Contains(classId);
        }

        /// <summary>Une fin de partie ouvre ce héros. Vrai s'il est nouveau pour ce joueur : c'est alors qu'on montre l'écran « Nouveau héros ».</summary>
        public static bool Add(string classId)
        {
            if (!Unlocks.Add(Unlocked, classId)) return false;
            ReadArgs();
            if (_testAll || _testNone) return true; // essais : on ne touche pas au vrai fichier
            try { File.WriteAllText(FilePath, Unlocks.Format(_unlocked)); }
            catch (Exception e) { Debug.LogWarning("[PROFIL] fichier non écrit : " + e.Message); }
            return true;
        }

        // ---------------------------------------------------------------- les Pages du Livre (20 décembre)

        private static int _pages = -1;

        /// <summary>Fichier « pages.txt », à côté de deblocages.txt : le nombre de Pages du Livre ouvertes sur cette machine (ArcanaPages).</summary>
        public static string PagesPath => Path.Combine(Application.persistentDataPath, "pages.txt");

        /// <summary>Les Pages du Livre ouvertes par ce joueur (0 à ArcanaPages.Count). « -deck-tout-debloque » : toutes ; « -deck-rien-debloque » : aucune.</summary>
        public static int Pages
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

        /// <summary>Une fin de partie que ce joueur a gagnée : la page suivante s'ouvre. Rend son numéro (0 : toutes étaient déjà ouvertes).</summary>
        public static int AddPage()
        {
            int before = Pages, after = ArcanaPages.After(before, true);
            if (after == before) return 0;
            _pages = after;
            ReadArgs();
            if (!_testAll && !_testNone && !_pagesTest)
            {
                try { File.WriteAllText(PagesPath, ArcanaPages.Format(_pages)); }
                catch (Exception e) { Debug.LogWarning("[PROFIL] pages non écrites : " + e.Message); }
            }
            Debug.Log("[PROFIL] page du Livre ouverte : " + after + " sur " + ArcanaPages.Count);
            return after;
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
