using System;
using System.Collections.Generic;
using System.IO;
using Deck.Rules;
using TMPro;
using UnityEngine;

namespace Deck.UI
{
    /// <summary>
    /// Version anglaise (21 décembre, Loïc : « tout ce qui manque ») : tous les textes du jeu sont des LocText.
    /// Le code écrit toujours en français ; l'affichage passe par Loc.T, qui traduit si la langue choisie est l'anglais.
    /// Relire « text » rend le texte français d'origine : les écrans et les essais au clic qui comparent des mots français marchent dans les deux langues.
    /// </summary>
    public class LocText : TextMeshProUGUI
    {
        private string _src;
        private int _ver = -1;
        private static readonly HashSet<LocText> Live = new HashSet<LocText>();

        public override string text
        {
            get => _src ?? base.text;
            set
            {
                LocBoot.Ensure();
                _src = value;
                _ver = Loc.Version;
                base.text = Loc.T(value);
            }
        }

        /// <summary>Le texte réellement affiché (traduit).</summary>
        public string Shown => base.text;

        protected override void OnEnable()
        {
            base.OnEnable();
            Live.Add(this);
            if (_src != null && _ver != Loc.Version) text = _src;
        }

        protected override void OnDestroy()
        {
            Live.Remove(this);
            base.OnDestroy();
        }

        /// <summary>Réaffiche tous les textes vivants (après un changement de langue).</summary>
        public static void RefreshAll()
        {
            foreach (LocText t in new List<LocText>(Live))
                if (t != null && t._src != null) t.text = t._src;
        }
    }

    /// <summary>La place que prendra un texte français une fois affiché dans la langue choisie (à la place de GetPreferredValues).</summary>
    public static class LocMeasure
    {
        public static Vector2 Measure(this TMP_Text t, string french) { LocBoot.Ensure(); return t.GetPreferredValues(Loc.T(french)); }
        public static Vector2 Measure(this TMP_Text t, string french, float width, float height) { LocBoot.Ensure(); return t.GetPreferredValues(Loc.T(french), width, height); }
    }

    /// <summary>Choix de la langue (Réglages, LANGUE ; PlayerPrefs « langue ») et chargement de la table Resources/Loc/en.</summary>
    public static class LocBoot
    {
        private static bool _done;

        public static void Ensure()
        {
            if (_done) return;
            _done = true;
            var table = Resources.Load<TextAsset>("Loc/en");
            if (table != null) Loc.Load(table.text);
            Loc.SetLanguage(Chosen());
            Application.quitting += DumpMissing;
        }

        /// <summary>Les essais « -deck-… » jouent en français (leurs mots attendus sont français), sauf « -deck-en ».</summary>
        private static string Chosen()
        {
            bool test = false;
            foreach (string a in Environment.GetCommandLineArgs())
            {
                if (a == "-deck-en") return Loc.English;
                if (a != null && a.StartsWith("-deck-", StringComparison.Ordinal)) test = true;
            }
            if (test) return Loc.French;
            string saved = PlayerPrefs.GetString("langue", "");
            if (saved == Loc.French || saved == Loc.English) return saved;
            return Application.systemLanguage == SystemLanguage.French ? Loc.French : Loc.English;
        }

        public static string Language { get { Ensure(); return Loc.Lang; } }

        public static void Set(string lang)
        {
            Ensure();
            PlayerPrefs.SetString("langue", lang);
            PlayerPrefs.Save();
            Loc.SetLanguage(lang);
            LocText.RefreshAll();
        }

        /// <summary>Les textes restés en français pendant une partie en anglais, pour compléter la table (fichier à côté des réglages).</summary>
        public static void DumpMissing()
        {
            if (Loc.IsFrench || Loc.Missing.Count == 0) return;
            try
            {
                string path = Path.Combine(Application.persistentDataPath, "langue_manquants.txt");
                var old = new HashSet<string>(File.Exists(path) ? File.ReadAllLines(path) : new string[0]);
                foreach (string s in Loc.Missing) old.Add(Loc.Escape(s));
                File.WriteAllLines(path, old);
            }
            catch (Exception) { }
        }
    }
}
