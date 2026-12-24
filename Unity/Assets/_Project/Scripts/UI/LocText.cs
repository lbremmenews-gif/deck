using System;
using System.Collections.Generic;
using System.IO;
using Deck.Rules;
using TMPro;
using UnityEngine;

namespace Deck.UI
{
    /// <summary>
    /// Langues du jeu (anglais le 21 décembre, puis espagnol, italien, allemand, russe et chinois le 24) : tous les textes du jeu sont des LocText.
    /// Le code écrit toujours en français ; l'affichage passe par Loc.T, qui traduit dans la langue choisie.
    /// Relire « text » rend le texte français d'origine : les écrans et les essais au clic qui comparent des mots français marchent dans toutes les langues.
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
                base.text = Typo.Keep(Loc.T(value));
            }
        }

        /// <summary>Affiche un morceau déjà traduit (coupé dans « Shown ») ; « french » est ce que rend « text ».</summary>
        public void Put(string french, string shown)
        {
            _src = french;
            _ver = Loc.Version;
            base.text = Typo.Keep(shown);
        }

        /// <summary>Le même sur n'importe quel texte de l'écran : une phrase déjà traduite, à ne pas traduire une seconde fois
        /// (« angels » contient « ange » : elle ressortait abîmée, et comptait parmi les textes manquants).</summary>
        public static void PutShown(TMP_Text t, string shown)
        {
            if (t is LocText l) l.Put(shown, shown); else t.text = shown;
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

    /// <summary>
    /// Les coupures de ligne du français : jamais un « ? », un « : » ou un « » » seul au début d'une ligne, ni un tout petit dernier mot
    /// seul sur la dernière. Chaque espace concernée devient insécable, à l'affichage seulement ; le texte garde sa longueur.
    /// </summary>
    public static class Typo
    {
        private const char Hard = '\u00A0';
        private const int LongText = 40, TinyWord = 6;   // sous 40 lettres, une étiquette peut se couper où elle veut

        public static string Keep(string s)
        {
            if (string.IsNullOrEmpty(s) || !Loc.IsFrench || s.IndexOf(' ') < 0) return s;
            char[] c = null;
            for (int i = 1; i < s.Length - 1; i++)
            {
                if (s[i] != ' ') continue;
                char before = s[i - 1], after = s[i + 1];
                bool hold = after == '?' || after == '!' || after == ':' || after == ';' || after == '»' || after == '%' || before == '«'
                            || (after == 'P' && char.IsDigit(before) && i + 2 < s.Length && s[i + 2] == 'V');   // « 12 PV »
                if (hold) (c ??= s.ToCharArray())[i] = Hard;
            }
            int last = s.LastIndexOf(' ');
            if (s.Length > LongText && last > 0 && s.Length - last - 1 <= TinyWord && s.IndexOf('>', last) < 0 && s.IndexOf('\n', last) < 0)
                (c ??= s.ToCharArray())[last] = Hard;
            return c == null ? s : new string(c);
        }
    }

    /// <summary>La place que prendra un texte français une fois affiché dans la langue choisie (à la place de GetPreferredValues).</summary>
    public static class LocMeasure
    {
        public static Vector2 Measure(this TMP_Text t, string french) { LocBoot.Ensure(); return t.GetPreferredValues(Typo.Keep(Loc.T(french))); }
        public static Vector2 Measure(this TMP_Text t, string french, float width, float height) { LocBoot.Ensure(); return t.GetPreferredValues(Typo.Keep(Loc.T(french)), width, height); }
    }

    /// <summary>
    /// Choix de la langue (Réglages, page LANGUE ; PlayerPrefs « langue ») et chargement de sa table, Resources/Loc/xx.
    /// Une phrase absente d'une langue s'affiche en anglais (Loc/en sert de secours).
    /// </summary>
    public static class LocBoot
    {
        private static bool _done;
        private static string _loaded;

        public static void Ensure()
        {
            if (_done) return;
            _done = true;
            LocFonts.Ready();
            Use(Chosen());
            Application.quitting += DumpMissing;
        }

        /// Charge la table de la langue si ce n'est pas déjà fait, puis la choisit. Sans sa table : l'anglais ; sans l'anglais : le français.
        private static void Use(string lang)
        {
            if (lang != Loc.French && lang != _loaded)
            {
                var english = Resources.Load<TextAsset>("Loc/" + Loc.English);
                var table = lang == Loc.English ? english : Resources.Load<TextAsset>("Loc/" + lang);
                if (table == null) { table = english; lang = Loc.English; }
                if (table == null) lang = Loc.French;
                else { Loc.Load(table.text, lang, lang == Loc.English || english == null ? null : english.text); _loaded = lang; }
            }
            Loc.SetLanguage(lang);
        }

        /// <summary>Les essais « -deck-… » jouent en français (leurs mots attendus sont français), sauf avec « -deck-en », « -deck-es », « -deck-zh »…</summary>
        private static string Chosen()
        {
            bool test = false;
            foreach (string a in Environment.GetCommandLineArgs())
            {
                if (a == null || !a.StartsWith("-deck-", StringComparison.Ordinal)) continue;
                if (Known(a.Substring(6))) return a.Substring(6);
                test = true;
            }
            if (test) return Loc.French;
            string saved = PlayerPrefs.GetString("langue", "");
            return Known(saved) ? saved : FromSystem(Application.systemLanguage);
        }

        private static bool Known(string code) => Array.IndexOf(Loc.Codes, code) >= 0;

        /// Au premier lancement : la langue de l'ordinateur si le jeu la parle, l'anglais sinon.
        private static string FromSystem(SystemLanguage l)
        {
            switch (l)
            {
                case SystemLanguage.French: return Loc.French;
                case SystemLanguage.Spanish: return "es";
                case SystemLanguage.Italian: return "it";
                case SystemLanguage.German: return "de";
                case SystemLanguage.Russian: return "ru";
                case SystemLanguage.Chinese:
                case SystemLanguage.ChineseSimplified:
                case SystemLanguage.ChineseTraditional: return "zh";
                default: return Loc.English;
            }
        }

        public static string Language { get { Ensure(); return Loc.Lang; } }

        public static void Set(string lang)
        {
            Ensure();
            if (!Known(lang) || lang == Loc.Lang) return;
            DumpMissing();
            Use(lang);
            PlayerPrefs.SetString("langue", Loc.Lang);
            PlayerPrefs.Save();
            LocText.RefreshAll();
        }

        /// <summary>Les textes restés en français pendant une partie dans une autre langue, pour compléter la table (fichier à côté des réglages).</summary>
        public static void DumpMissing()
        {
            if (Loc.IsFrench || Loc.Missing.Count == 0) return;
            try
            {
                string path = Path.Combine(Application.persistentDataPath, "langue_manquants.txt");
                var old = new HashSet<string>(File.Exists(path) ? File.ReadAllLines(path) : new string[0]);
                foreach (string s in Loc.Missing) old.Add(Loc.Lang + "\t" + Loc.Escape(s));
                File.WriteAllLines(path, old);
            }
            catch (Exception) { }
        }
    }
}
