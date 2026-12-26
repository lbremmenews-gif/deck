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
                _cut = false;
                base.text = Typo.Keep(Loc.T(value));
                LocFit.Ask(this);
            }
        }

        /// <summary>Affiche un morceau déjà traduit (coupé dans « Shown ») ; « french » est ce que rend « text ».</summary>
        public void Put(string french, string shown)
        {
            _src = french;
            _ver = Loc.Version;
            _cut = true;
            base.text = Typo.Keep(shown);
            LocFit.Ask(this);
        }

        /// <summary>Le même sur n'importe quel texte de l'écran : une phrase déjà traduite, à ne pas traduire une seconde fois
        /// (« angels » contient « ange » : elle ressortait abîmée, et comptait parmi les textes manquants).</summary>
        public static void PutShown(TMP_Text t, string shown)
        {
            if (t is LocText l) l.Put(shown, shown); else t.text = shown;
        }

        /// <summary>Le texte réellement affiché (traduit).</summary>
        public string Shown => base.text;

        // ------------------------------------------------------------------ la place d'un mot traduit

        private bool _cut;                  // posé par Put : « text » n'est pas la phrase française entière, on ne peut pas la mesurer
        private float _full, _fitted;       // la taille voulue par le code, et celle que la place impose (0 : aucune)
        private float _least, _lowered;     // un texte qui choisit seul sa taille : la plus petite permise par le code, et celle que la place impose
        private Vector2 _box;               // la boîte au moment de la mesure
        internal bool Asked;                // déjà dans la file de LocFit

        /// <summary>Une traduction plus longue que sa boîte rapetisse, sans jamais descendre sous 60 % ; ce qui débordait déjà en français reste comme il était.</summary>
        internal void Fit()
        {
            if (_fitted > 0f && Mathf.Abs(fontSize - _fitted) < 0.01f) fontSize = _full;
            if (_lowered > 0f && Mathf.Abs(fontSizeMin - _lowered) < 0.01f) fontSizeMin = _least;
            _fitted = _lowered = 0f;
            string shown = Shown;
            if (Loc.IsFrench || font == null || string.IsNullOrEmpty(shown) || !_cut && shown == _src) return;
            _box = rectTransform.rect.size;
            float w = _box.x - margin.x - margin.z, h = _box.y - margin.y - margin.w;
            if (w < 2f) return; // pas encore placé, ou sans boîte
            if (enableAutoSizing) { Lower(shown, w, h); return; }
            float full = fontSize, k = textWrappingMode == TextWrappingModes.NoWrap ? OneLine(shown, w) : Lines(shown, w, h, full);
            if (k > 0.99f) return;
            _full = full;
            fontSize = _fitted = full * Mathf.Max(LocFit.Least, k);
            LocFit.Note(shown, k);
        }

        private float OneLine(string shown, float w)
        {
            float need = GetPreferredValues(shown).x;
            if (need <= w + 1f) return 1f;
            float french = _cut ? 0f : GetPreferredValues(_src).x;
            float room = french > w + 1f ? french * 1.1f : w; // le français dépassait déjà : la boîte n'est pas la vraie limite
            return room / need;
        }

        private float Lines(string shown, float w, float h, float full)
        {
            string word = LocFit.Longest(shown);
            float widest = word.Length > 0 ? GetPreferredValues(word).x : 0f, k = widest > w ? w / widest : 1f;
            float french = _cut ? 0f : GetPreferredValues(_src, w, 0f).y, room = Mathf.Max(h, french) + full * 0.4f;
            while (k > LocFit.Least)
            {
                fontSize = full * k;
                if (GetPreferredValues(shown, w, 0f).y <= room) break;
                k -= 0.04f;
            }
            fontSize = full;
            return k;
        }

        /// <summary>
        /// Un texte qui choisit seul sa taille s'arrête à la plus petite permise, puis déborde. Une traduction qui n'y tient pas encore a le droit
        /// de descendre un peu plus bas, jamais sous 10. Tout se mesure à la plus grande taille : à moitié moins grand, un texte prend moitié moins de place.
        /// </summary>
        private void Lower(string shown, float w, float h)
        {
            float min = fontSizeMin, max = fontSizeMax, floor = Mathf.Max(10f, min * LocFit.Least), size = min;
            if (max < 1f || min <= floor) return;
            if (textWrappingMode == TextWrappingModes.NoWrap)
            {
                float need = GetPreferredValues(shown).x * min / max;
                if (need <= w + 1f) return;
                float french = _cut ? 0f : GetPreferredValues(_src).x * min / max;
                size = min * Mathf.Max(w, french) / need;
            }
            else
            {
                string word = LocFit.Longest(shown);
                float widest = word.Length > 0 ? GetPreferredValues(word).x * min / max : 0f;
                if (widest > w) size = min * w / widest;
                float french = _cut ? 0f : GetPreferredValues(_src, w * max / min, 0f).y * min / max, room = Mathf.Max(h, french) + 1f;
                while (size > floor && GetPreferredValues(shown, w * max / size, 0f).y * size / max > room) size -= min * 0.04f;
            }
            if (size > min * 0.99f) return;
            _least = min;
            fontSizeMin = _lowered = Mathf.Max(floor, size);
            LocFit.Note(shown, size / min);
        }

        /// La boîte a changé de taille après coup (le code place souvent un texte après l'avoir écrit).
        protected override void OnRectTransformDimensionsChange()
        {
            base.OnRectTransformDimensionsChange();
            if (_src != null && (rectTransform.rect.size - _box).sqrMagnitude > 4f) LocFit.Ask(this);
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Live.Add(this);
            if (_src != null && _ver != Loc.Version) text = _src;
            else if (_src != null) LocFit.Ask(this);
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
    /// La place des mots traduits (25 décembre) : juste avant de dessiner l'écran, chaque texte changé est mesuré dans sa boîte. En français, rien ne se passe.
    /// Pour trouver ces textes sans lancer le jeu : dotnet run --project Docs/outils/langue -- place es.
    /// </summary>
    public static class LocFit
    {
        public const float Least = 0.6f;
        public static bool On = true;
        private static readonly List<LocText> Waiting = new List<LocText>();
        private static readonly Dictionary<string, float> Tight = new Dictionary<string, float>();

        public static void Start() => Canvas.preWillRenderCanvases += All;

        internal static void Ask(LocText t)
        {
            if (t.Asked || !On) return;
            t.Asked = true;
            Waiting.Add(t);
        }

        private static void All()
        {
            if (Waiting.Count == 0) return;
            LocText[] now = Waiting.ToArray();
            Waiting.Clear();
            foreach (LocText t in now)
            {
                if (t == null) continue;
                t.Asked = false;
                if (!t.isActiveAndEnabled) continue; // il redemande quand on le rallume
                try { t.Fit(); }
                catch (Exception e) { On = false; Debug.LogWarning("LocFit arrêté : " + e.Message); return; }
            }
        }

        internal static void Note(string shown, float k) { if (Tight.Count < 2000) Tight[shown] = k; }

        /// <summary>Les textes serrés depuis la dernière fois, du plus petit au plus grand : « 72 TAB texte ».</summary>
        public static List<string> Report()
        {
            var l = new List<string>();
            foreach (KeyValuePair<string, float> p in Tight) l.Add(Mathf.RoundToInt(p.Value * 100f).ToString("00") + "\t" + Loc.Escape(p.Key));
            l.Sort(StringComparer.Ordinal);
            Tight.Clear();
            return l;
        }

        /// <summary>
        /// Le plus long mot d'un texte : un mot allemand ne se coupe pas au milieu, il doit tenir sur sa ligne. Vide s'il est court, ou en
        /// chinois : là, les mots se suivent sans espace et la ligne se coupe où elle veut (une phrase entière passait pour un mot trop large).
        /// </summary>
        internal static string Longest(string shown)
        {
            string word = "";
            foreach (string part in Plain(shown)) if (part.Length > word.Length) word = part;
            if (word.Length <= 6) return "";
            foreach (char c in word) if (c >= '\u2E80') return "";
            return word;
        }

        /// Les mots d'un texte, sans ses balises.
        internal static string[] Plain(string s) => System.Text.RegularExpressions.Regex.Replace(s, "<[^>]*>", "").Split(Gaps, StringSplitOptions.RemoveEmptyEntries);
        private static readonly char[] Gaps = { ' ', '\n', '\u00A0', '-', '/' };
    }

    /// <summary>
    /// Les coupures de ligne : dans toutes les langues, un nombre reste avec son mot (« 5 / Schritte ») ; en français, jamais un « ? », un « : » ou
    /// un « » » seul au début d'une ligne, ni un tout petit dernier mot seul sur la dernière. Chaque espace concernée devient insécable, à l'affichage
    /// seulement ; le texte garde sa longueur.
    /// </summary>
    public static class Typo
    {
        private const char Hard = '\u00A0';
        private const int LongText = 40, TinyWord = 6, CountedWord = 9;   // sous 40 lettres, une étiquette peut se couper où elle veut

        public static string Keep(string s)
        {
            if (string.IsNullOrEmpty(s) || s.IndexOf(' ') < 0 || (!Loc.IsFrench && s.Length <= LongText)) return s;
            char[] c = null;
            for (int i = 1; i < s.Length - 1; i++)
            {
                if (s[i] != ' ') continue;
                char before = s[i - 1], after = s[i + 1];
                bool hold = Loc.IsFrench && (after == '?' || after == '!' || after == ':' || after == ';' || after == '»' || after == '%' || before == '«'
                            || (after == 'P' && char.IsDigit(before) && i + 2 < s.Length && s[i + 2] == 'V')   // « 12 PV »
                            || (before == 'V' && i > 1 && string.CompareOrdinal(s, i - 2, "PV max", 0, 6) == 0));
                if (hold || (s.Length > LongText && char.IsDigit(before) && char.IsLetter(after) && WordAt(s, i + 1) <= CountedWord)) (c ??= s.ToCharArray())[i] = Hard;
            }
            int last = s.LastIndexOf(' ');
            if (Loc.IsFrench && s.Length > LongText && last > 0 && s.Length - last - 1 <= TinyWord && s.IndexOf('>', last) < 0 && s.IndexOf('\n', last) < 0)
                (c ??= s.ToCharArray())[last] = Hard;
            return c == null ? s : new string(c);
        }

        /// <summary>
        /// Écrit un texte français, traduit, dans une boîte large de « box » : sur une ligne s'il y tient, quitte à descendre un peu sous fontSizeMax
        /// (jusqu'à « least »), sinon coupé comme Verses. Rend le nombre de lignes. Le texte choisit seul sa taille (enableAutoSizing).
        /// </summary>
        public static int PutVerses(TMP_Text t, string french, float box, float least, int most)
        {
            LocBoot.Ensure();
            string shown = Keep(Loc.T(french ?? ""));
            float max = t.fontSizeMax, whole = t.GetPreferredValues(shown, 9999f, 0f).x;
            int lines = 1;
            if (whole > box && whole * least <= box * max) t.fontSizeMax = max * box / whole * 0.985f;   // laissé à lui-même, il coupait : « … pour chacun : / Épidémie. »
            else shown = Verses(t, shown, box * max / least, most, out lines);
            if (t is LocText l) l.Put(french, shown); else t.text = shown;
            return lines;
        }

        /// Les lettres du mot qui commence là.
        private static int WordAt(string s, int from) { int i = from; while (i < s.Length && char.IsLetter(s[i])) i++; return i - from; }

        /// <summary>
        /// Coupe un texte de deux à quatre lignes là où la voix s'arrêterait : à la fin d'une phrase si les lignes restent proches, sinon à une
        /// virgule, sinon au plus égal. Laissé à sa largeur, le Lecteur disait « Ses babioles sont à qui veut. Personne / ne veut. » (26 décembre).
        /// shown est déjà traduit ; t donne la police, à sa plus grande taille. Rend le texte tel quel s'il tient sur une ligne, s'il est déjà coupé,
        /// ou s'il lui faudrait plus de « most » lignes (lines vaut alors most + 1).
        /// </summary>
        public static string Verses(TMP_Text t, string shown, float width, int most, out int lines)
        {
            lines = 1;
            if (string.IsNullOrEmpty(shown) || shown.IndexOf('\n') >= 0) return shown;
            float whole = t.GetPreferredValues(shown, 9999f, 0f).x;
            if (whole <= width) return shown;
            // les endroits où l'on peut couper : la fin de la ligne d'avant, le début de la suivante, ce que la coupe coûte, la place du texte jusque-là
            float gap = t.GetPreferredValues("n n", 9999f, 0f).x - t.GetPreferredValues("nn", 9999f, 0f).x;
            var end = new List<int> { 0 }; var next = new List<int> { 0 };
            var cost = new List<float> { 0f }; var upTo = new List<float> { 0f }; var from = new List<float> { 0f };
            for (int i = 1; i < shown.Length; i++)
            {
                char before = shown[i - 1];
                bool space = shown[i] == ' ', sign = before >= '\u3000' && "。！？；，、：".IndexOf(before) >= 0;   // le chinois n'a pas d'espaces : on coupe après un signe
                if (!space && !sign) continue;
                float w = t.GetPreferredValues(shown.Substring(0, i), 9999f, 0f).x;
                end.Add(i); next.Add(space ? i + 1 : i); upTo.Add(w); from.Add(space ? w + gap : w);
                // jamais sur un petit mot si l'on peut (« l'un de / vous »)
                bool small = space && (i < 4 || shown[i - 2] == ' ' || shown[i - 3] == ' ' || shown[i - 4] == ' ');
                cost.Add(".!?…»。！？".IndexOf(before) >= 0 ? 0f : ",;:；，、：".IndexOf(before) >= 0 ? 0.25f : small ? 0.75f : 0.6f);
            }
            end.Add(shown.Length); next.Add(shown.Length); upTo.Add(whole); from.Add(whole); cost.Add(0f);
            int n = end.Count;
            for (lines = 2; lines <= most; lines++)
            {
                float even = whole / lines;
                var best = new float[lines + 1, n]; var prev = new int[lines + 1, n];
                for (int l = 0; l <= lines; l++) for (int j = 0; j < n; j++) best[l, j] = l == 0 && j == 0 ? 0f : float.MaxValue;
                for (int l = 1; l <= lines; l++)
                    for (int j = 1; j < n; j++)
                        for (int k = 0; k < j; k++)
                        {
                            float w = upTo[j] - from[k];
                            if (best[l - 1, k] == float.MaxValue || w > width) continue;
                            float c = best[l - 1, k] + cost[j] + (w - even) / even * ((w - even) / even);
                            if (c < best[l, j]) { best[l, j] = c; prev[l, j] = k; }
                        }
                if (best[lines, n - 1] == float.MaxValue) continue;
                for (int l = lines, j = prev[lines, n - 1]; l > 1; l--, j = prev[l, j])
                    shown = shown.Substring(0, end[j]) + "\n" + shown.Substring(next[j]);
                return shown;
            }
            return shown;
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
            LocFit.Start();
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
            LocArt.Refresh();
        }

        /// <summary>Les textes restés en français pendant une partie dans une autre langue, pour compléter la table (fichier à côté des réglages).</summary>
        public static void DumpMissing()
        {
            DumpTight();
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

        /// <summary>Les textes qu'il a fallu rapetisser, pour leur trouver une traduction plus courte (langue_serres_xx.txt, au même endroit).</summary>
        private static void DumpTight()
        {
            List<string> l = Loc.IsFrench ? null : LocFit.Report();
            if (l == null || l.Count == 0) return;
            try { File.WriteAllLines(Path.Combine(Application.persistentDataPath, "langue_serres_" + Loc.Lang + ".txt"), l); }
            catch (Exception) { }
        }
    }
}
