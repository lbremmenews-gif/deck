using System;
using System.IO;
using Deck.Authority;
using UnityEngine;

namespace Deck.UI
{
    /// <summary>
    /// Les fichiers de sauvegarde d'une partie en cours (Authority/GameJournal.cs pour le principe) : « partie_solo.sav » et
    /// « partie_en_ligne.sav » (celle de l'hôte), dans le dossier de données du jeu. Écrits toutes les quelques secondes pendant la
    /// partie, effacés à sa fin. Un seul de chaque : une nouvelle partie remplace l'ancienne sauvegarde.
    ///
    /// Les essais automatiques (« -deck-… ») n'écrivent ni n'effacent rien (ils partagent le dossier du jeu de Loïc) ;
    /// « -deck-sauvegarde » les y autorise, pour l'essai de la sauvegarde elle-même, dans des fichiers à part (« essai_partie_… »).
    /// </summary>
    public static class GameSave
    {
        public const string Solo = "solo", Online = "en_ligne";

        /// <summary>Un essai de la sauvegarde (« -deck-sauvegarde ») a ses propres fichiers : la vraie partie sauvegardée du joueur n'est ni lue ni écrasée.</summary>
        private static bool Trial => Array.IndexOf(Environment.GetCommandLineArgs(), "-deck-sauvegarde") >= 0;

        public static string PathOf(string kind) => System.IO.Path.Combine(Application.persistentDataPath, (Trial ? "essai_partie_" : "partie_") + kind + ".sav");

        private static int _enabled = -1;
        public static bool Enabled
        {
            get
            {
                if (_enabled >= 0) return _enabled == 1;
                bool ok = !Application.isBatchMode;
                string[] args = Environment.GetCommandLineArgs();
                if (!Trial)
                    foreach (string a in args) if (a.StartsWith("-deck-") || a == "-foire") ok = false;   // « -foire » : une partie d'essai de la fête, elle remplacerait la vraie
                _enabled = ok ? 1 : 0;
                return ok;
            }
        }

        private static string _build;
        /// <summary>Le tampon de version (Resources/build.txt, comme Deck.Net.BuildStamp) : une sauvegarde ne se relit qu'avec la même version.</summary>
        public static string Build
        {
            get
            {
                if (_build != null) return _build;
                TextAsset t = Resources.Load<TextAsset>("build");
                _build = t != null && !string.IsNullOrWhiteSpace(t.text) ? t.text.Trim() : "sans tampon";
                return _build;
            }
        }

        public static bool Exists(string kind) => Enabled && File.Exists(PathOf(kind));

        /// <summary>Écrit la partie (fichier temporaire puis remplacement : un jeu coupé en pleine écriture garde l'ancienne sauvegarde).</summary>
        public static void Write(string kind, ArcanaAuthority auth, int localSeat)
        {
            if (!Enabled || auth == null || auth.Journal == null) return;
            auth.Journal.mode = kind;
            auth.Journal.localSeat = localSeat;
            auth.Journal.savedAt = DateTime.Now.ToString("dd/MM HH:mm");
            string text = auth.SaveText(Build);
            if (text == null) return;
            string path = PathOf(kind), tmp = path + ".tmp";
            try
            {
                File.WriteAllText(tmp, text);
                if (File.Exists(path)) File.Replace(tmp, path, null);
                else File.Move(tmp, path);
            }
            catch (Exception e) { Debug.LogWarning("[SAUVEGARDE] non écrite : " + e.Message); }
        }

        /// <summary>La sauvegarde relue (null si absente ou illisible ; la raison dans error).</summary>
        public static GameJournal Read(string kind, out string error)
        {
            error = null;
            if (!Exists(kind)) { error = "pas de sauvegarde"; return null; }
            try { return GameJournal.Read(File.ReadAllText(PathOf(kind)), out error); }
            catch (Exception e) { error = e.Message; return null; }
        }

        public static void Delete(string kind)
        {
            if (!Enabled) return;
            try { if (File.Exists(PathOf(kind))) File.Delete(PathOf(kind)); }
            catch (Exception e) { Debug.LogWarning("[SAUVEGARDE] non effacée : " + e.Message); }
        }

        /// <summary>
        /// Une ligne pour l'écran « Reprendre » : héros, date. Null s'il n'y a rien à reprendre. Une sauvegarde d'une autre version du jeu
        /// est effacée ici (elle ne se relirait pas).
        /// </summary>
        public static string Summary(string kind)
        {
            GameJournal j = Read(kind, out _);
            if (j == null) return null;
            if (!string.IsNullOrEmpty(j.build) && j.build != Build) { Debug.Log("[SAUVEGARDE] « " + kind + " » d'une autre version (" + j.build + ") : effacée"); Delete(kind); return null; }
            string hero = j.localSeat >= 0 && j.localSeat < j.classes.Count ? ArcanaAuthority.HeroLabel(ArcanaAuthority.ToArcana(j.classes[j.localSeat])) : "";
            int humans = 0; foreach (string n in j.names) if (!string.IsNullOrEmpty(n)) humans++;
            string who = kind == Online ? (humans > 1 ? humans + " joueurs" : "en ligne") : hero;
            return who + (string.IsNullOrEmpty(j.savedAt) ? "" : " · " + j.savedAt);
        }

        /// <summary>Le héros de la partie sauvegardée (« rat », « crapaud »…), null s'il n'est pas connu.</summary>
        public static string HeroId(string kind)
        {
            GameJournal j = Read(kind, out _);
            return j != null && j.localSeat >= 0 && j.localSeat < j.classes.Count ? ArcanaAuthority.ToArcana(j.classes[j.localSeat]) : null;
        }
    }
}
