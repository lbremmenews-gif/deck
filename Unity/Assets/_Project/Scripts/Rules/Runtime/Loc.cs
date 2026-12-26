using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Deck.Rules.Arcana;

namespace Deck.Rules
{
    /// <summary>
    /// Langue du jeu. Le jeu est écrit en français partout (règles, écrans, essais) ;
    /// la traduction se fait seulement au moment d'afficher un texte, avec une table « français → autre langue ».
    /// Rien ne change donc pour les règles, les essais et les identifiants : en français, T(s) rend s tel quel.
    ///
    /// Table : une entrée par ligne, « français TAB traduction ». \n et \t s'écrivent avec une barre oblique.
    /// {0}, {1}… marquent un morceau variable (un nombre, un nom) ; il est retraduit à part puis remis à sa place.
    /// </summary>
    public static class Loc
    {
        public const string French = "fr";
        public const string English = "en", Spanish = "es", Italian = "it", German = "de", Russian = "ru", Chinese = "zh";

        /// Les langues du jeu, dans l'ordre des Réglages, et leur nom dans leur propre langue.
        public static readonly string[] Codes = { French, English, Spanish, Italian, German, Russian, Chinese };
        public static readonly string[] Names = { "Français", "English", "Español", "Italiano", "Deutsch", "Русский", "简体中文" };

        /// Les petits mots et la ponctuation que le code colle entre deux morceaux traduits.
        private sealed class Speech
        {
            public string And = " and ", Open = "\"", Close = "\"", Colon = ": ", Semi = "; ", Comma = ", ", Stop = ".", Shout = "{0}!", Ask = "{0}?", Between = ", ";
            public string[] Articles = new string[0];   // au milieu d'une phrase, l'article d'un nom perd sa majuscule
            public string[] Joined = new string[0];     // « de El » → « del » : avant, après, avant, après…
            public bool Cjk, KeepCase;                  // pas d'espace entre les mots ; les noms gardent leur majuscule
        }

        private static readonly Dictionary<string, Speech> Speeches = new Dictionary<string, Speech>
        {
            [English] = new Speech { Articles = new[] { "The " } },
            [Spanish] = new Speech { And = " y ", Shout = "¡{0}!", Ask = "¿{0}?", Open = "«", Close = "»", Articles = new[] { "El ", "La ", "Los ", "Las " }, Joined = new[] { "de el ", "del ", "a el ", "al ", "De el ", "Del ", "A el ", "Al " } },
            [Italian] = new Speech { And = " e ", Open = "«", Close = "»", Articles = new[] { "Il ", "Lo ", "La ", "L'", "I ", "Gli ", "Le " }, Joined = ItalianJoined() },
            [German] = new Speech { And = " und ", Open = "„", Close = "“", KeepCase = true, Articles = new[] { "Der ", "Die ", "Das " } },
            [Russian] = new Speech { And = " и ", Open = "«", Close = "»" },
            [Chinese] = new Speech { And = "和", Open = "“", Close = "”", Colon = "：", Semi = "；", Comma = "，", Between = "、", Stop = "。", Shout = "{0}！", Ask = "{0}？", Cjk = true, KeepCase = true },
        };

        /// « di il Rospo » → « del Rospo », « a la Civetta » → « alla Civetta »…
        private static string[] ItalianJoined()
        {
            var r = new List<string>();
            string[] small = { "di", "a", "da", "in", "su" }, big = { "de", "a", "da", "ne", "su" };
            string[] art = { "il ", "lo ", "la ", "l'", "i ", "gli ", "le " }, end = { "l ", "llo ", "lla ", "ll'", "i ", "gli ", "lle " };
            for (int i = 0; i < small.Length; i++)
                for (int k = 0; k < art.Length; k++)
                {
                    r.Add(small[i] + " " + art[k]); r.Add(big[i] + end[k]);
                    r.Add(Capital(small[i]) + " " + art[k]); r.Add(Capital(big[i]) + end[k]);
                }
            return r.ToArray();
        }

        private static string Capital(string s) => char.ToUpperInvariant(s[0]) + s.Substring(1);
        private static string Lowered(string s) => char.ToLowerInvariant(s[0]) + s.Substring(1);

        private static Speech _speech = Speeches[English];
        private static string _table = English;

        private static string _lang = French;
        private static readonly Dictionary<string, string> Exact = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> Folded = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly List<Template> Templates = new List<Template>();
        private static GramIndex _index, _indexUp;
        /// Phrases où chaque nombre (ou trou) est remplacé par une même marque : « Inflige 12 dégâts. » retrouve « Inflige 8 dégâts. ».
        private static readonly Dictionary<string, Numbered> Numbers = new Dictionary<string, Numbered>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Numbered> NumbersUp = new Dictionary<string, Numbered>(StringComparer.Ordinal); // les mêmes, écrites en majuscules
        private static readonly List<KeyValuePair<string, string>> Pieces = new List<KeyValuePair<string, string>>();
        private static readonly Dictionary<string, string> Cache = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> Memo = new Dictionary<string, string>(StringComparer.Ordinal);   // morceaux déjà cherchés 
        private static readonly Dictionary<string, int> Unknown = new Dictionary<string, int>(StringComparer.Ordinal);   // morceaux sans traduction, et la profondeur où on les a cherchés
        private static readonly List<Template> Dressed = new List<Template>();   // les modèles écrits avec leurs balises (« <b>à {0} pas</b>… »)
        private static readonly HashSet<string> FrenchWords = new HashSet<string>(StringComparer.Ordinal);
        private static readonly object Gate = new object();

        /// <summary>Textes affichés en anglais sans traduction trouvée (pour compléter la table).</summary>
        public static readonly HashSet<string> Missing = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>Change à chaque changement de langue ou de table : les écrans s'en servent pour se réafficher.</summary>
        public static int Version { get; private set; }

        public static string Lang => _lang;
        public static bool IsFrench => _lang == French;
        public static int Count => Exact.Count + Templates.Count;

        private sealed class Template
        {
            public string Source;    // l'expression, construite au premier besoin (il y en a des milliers)
            public string Anchor;    // le plus long morceau fixe : sans lui, inutile d'essayer
            public string AnchorUp;
            public string Target;
            public int Holes;
            public bool Pointed;     // la phrase entière, avec son point
            public bool Dressed;     // écrit avec ses balises
            public bool Lines;       // écrit sur plusieurs lignes ; les autres ne mordent jamais sur la ligne d'à côté (le Journal en aligne seize)
            public int Order;        // son tour d'arrivée
            public bool Bare;        // une phrase à espaces, prise sans eux : après la même écrite telle quelle dans la table
            public int Rank;
            public int Fixed;        // nombre de lettres fixes : les modèles les plus précis passent d'abord
            public int Still;        // et de signes fixes : « Événement : {0} » avant « Événement {0} »
            private Regex _rx, _rxUp, _rxLong;
            public Regex Pattern => _rx ??= new Regex(Source, RegexOptions.Singleline | RegexOptions.CultureInvariant);
            /// Le même, trous au plus long : « Fil du Rasoir du Crapaud » se coupe au dernier « du ».
            public Regex Longest => _rxLong ??= new Regex(Source.Replace("(.+?)", "(.+)"), RegexOptions.Singleline | RegexOptions.CultureInvariant);
            public Regex Upper => _rxUp ??= new Regex(Source, RegexOptions.Singleline | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
        }

        /// Range chaque modèle sous quatre lettres rares de son morceau fixe : un texte n'essaie que les modèles dont il contient les quatre lettres.
        private sealed class GramIndex
        {
            private readonly Dictionary<ulong, List<Template>> _by = new Dictionary<ulong, List<Template>>();
            private readonly List<Template> _short = new List<Template>();
            private readonly HashSet<ulong> _seen = new HashSet<ulong>();

            public GramIndex(List<Template> all, bool upper)
            {
                var often = new Dictionary<ulong, int>();
                foreach (var t in all)
                {
                    string a = upper ? t.AnchorUp : t.Anchor;
                    for (int i = 0; i + 4 <= a.Length; i++) { ulong g = Gram(a, i); often.TryGetValue(g, out int n); often[g] = n + 1; }
                }
                foreach (var t in all)
                {
                    string a = upper ? t.AnchorUp : t.Anchor;
                    if (a.Length < 4) { _short.Add(t); continue; }
                    ulong best = Gram(a, 0);
                    for (int i = 1; i + 4 <= a.Length; i++) { ulong g = Gram(a, i); if (often[g] < often[best]) best = g; }
                    if (!_by.TryGetValue(best, out var list)) _by[best] = list = new List<Template>();
                    list.Add(t);
                }
            }

            private static ulong Gram(string s, int i) => (ulong)s[i] << 48 | (ulong)s[i + 1] << 32 | (ulong)s[i + 2] << 16 | s[i + 3];

            /// Les modèles possibles pour ce texte (ou pour son autre écriture), du plus précis au plus vague.
            public List<Template> For(string s, string also = null)
            {
                var r = new List<Template>(_short);
                _seen.Clear();
                Gather(s, r);
                if (also != null) Gather(also, r);
                r.Sort((x, y) => x.Rank.CompareTo(y.Rank));
                return r;
            }

            private void Gather(string s, List<Template> r)
            {
                for (int i = 0; i + 4 <= s.Length; i++)
                {
                    ulong g = Gram(s, i);
                    if (_by.TryGetValue(g, out var list) && _seen.Add(g)) r.AddRange(list);
                }
            }
        }

        private sealed class Numbered
        {
            public string Target;    // {0}, {1}… = le nombre à cette place dans le français
            public int Holes;        // combien de ces nombres étaient déjà des trous dans la table
        }

        public static void SetLanguage(string lang)
        {
            lang = string.IsNullOrEmpty(lang) ? French : lang.ToLowerInvariant();
            if (Array.IndexOf(Codes, lang) < 0) lang = French;
            lock (Gate)
            {
                if (_lang == lang) return;
                _lang = lang;
                Cache.Clear();
                Version++;
            }
        }

        /// <summary>Charge (ou complète) la table de traduction d'une langue étrangère ; une autre langue remplace la précédente.
        /// « spare » : la table anglaise ; ses phrases entières servent quand la langue choisie n'a pas encore les siennes.</summary>
        public static void Load(string table, string lang = English, string spare = null)
        {
            if (string.IsNullOrEmpty(table)) return;
            lock (Gate)
            {
                if (lang != _table) { Clear(); _table = lang; _speech = Speeches[lang]; }
                var whole = new List<KeyValuePair<string, string>>();
                foreach (string raw in table.Split('\n'))
                {
                    string line = raw.TrimEnd('\r');
                    if (line.Length == 0 || line[0] == '#') continue;
                    int tab = line.IndexOf('\t');
                    if (tab <= 0) continue;
                    string fr = Unescape(line.Substring(0, tab));
                    string en = Unescape(line.Substring(tab + 1));
                    if (en.Length == 0) continue;
                    Add(fr, en);
                    Learn(fr);
                    whole.Add(new KeyValuePair<string, string>(fr, en));
                }
                Whole.AddRange(whole);
                _cases = null;
                AddMolts(whole);
                foreach (var pair in whole) AddParts(pair.Key, pair.Value);
                AddShort(whole);
                if (spare != null) AddSpare(spare, new HashSet<string>(whole.Select(p => p.Key), StringComparer.Ordinal));
                Templates.Sort(BySharpness);
                for (int i = 0; i < Templates.Count; i++) Templates[i].Rank = i;
                Dressed.Clear();
                Dressed.AddRange(Templates.FindAll(t => t.Dressed));
                _index = new GramIndex(Templates, false);
                _indexUp = new GramIndex(Templates, true);
                _sortedPieces = null;
                Memo.Clear();
                Hasty.Clear();
                Unknown.Clear();
                Cache.Clear();
                Version++;
            }
        }

        private const string PartsHeader = "# Morceaux de phrases";

        /// <summary>Les phrases anglaises que la langue n'a pas, même une fois découpées ; jamais les morceaux, qui mêleraient deux langues dans une phrase.</summary>
        private static void AddSpare(string table, HashSet<string> known)
        {
            Templates.Sort(BySharpness);
            for (int i = 0; i < Templates.Count; i++) Templates[i].Rank = i;
            _index = new GramIndex(Templates, false);
            _indexUp = new GramIndex(Templates, true);
            _sortedPieces = null;
            var more = new List<KeyValuePair<string, string>>();
            foreach (string raw in table.Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                if (line == PartsHeader) break;
                int tab = line.IndexOf('\t');
                if (tab <= 0 || line[0] == '#' || known.Contains(Unescape(line.Substring(0, tab)))) continue;
                string fr = Unescape(line.Substring(0, tab));
                if (Translate(HoleRx.Replace(fr, "7"), 0) == null) more.Add(new KeyValuePair<string, string>(fr, Unescape(line.Substring(tab + 1))));
            }
            foreach (var pair in more) Add(pair.Key, pair.Value);
        }

        public static void Clear()
        {
            lock (Gate)
            {
                Whole.Clear(); _cases = null; Exact.Clear(); Folded.Clear(); Numbers.Clear(); NumbersUp.Clear(); Templates.Clear(); Dressed.Clear(); FrenchWords.Clear(); _index = _indexUp = null; Memo.Clear(); Hasty.Clear(); Unknown.Clear(); Pieces.Clear(); Cache.Clear(); Missing.Clear();
                Version++;
            }
        }

        public static string Escape(string s) => s.Replace("\\", "\\\\").Replace("\n", "\\n").Replace("\t", "\\t").Replace("\r", "");

        private static string Unescape(string s)
        {
            if (s.IndexOf('\\') < 0) return s;
            var b = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (c == '\\' && i + 1 < s.Length)
                {
                    char e = s[++i];
                    b.Append(e == 'n' ? '\n' : e == 't' ? '\t' : e);
                }
                else b.Append(c);
            }
            return b.ToString();
        }

        private static readonly Regex HoleRx = new Regex(@"\{(\w+)\}", RegexOptions.Compiled);
        private static readonly Regex NumHoleRx = new Regex(@"\{(\d+)\}", RegexOptions.Compiled);

        private static readonly Regex TailRx = new Regex(@"[\w.!?…»)](?<! x)(\{\w+\})$", RegexOptions.Compiled);

        /// Un bout qui peut manquer, collé à la fin (« Ton Armure tient{0} ») : la phrase vaut aussi sans lui.
        private static void AddShort(List<KeyValuePair<string, string>> whole)
        {
            foreach (var pair in whole)
            {
                if (pair.Key[pair.Key.Length - 1] != '}') continue;
                Match m = TailRx.Match(pair.Key);
                string hole = m.Groups[1].Value;
                if (m.Success && pair.Value.EndsWith(hole, StringComparison.Ordinal))
                    AddPart(pair.Key.Substring(0, pair.Key.Length - hole.Length), pair.Value.Substring(0, pair.Value.Length - hole.Length));
            }
        }

        /// Les écrans coupent parfois un texte (une phrase sur deux, ce qui suit les deux-points) : chaque phrase vaut aussi seule,
        /// quand le français et l'anglais en ont le même nombre.
        private static void AddParts(string fr, string en)
        {
            if (fr.IndexOf('\n') >= 0 || fr.IndexOf('<') >= 0) return;
            List<string> a = SplitSentences(fr), b = SplitSentences(en);
            if (a.Count == b.Count)
                for (int i = 0; i < a.Count; i++)
                {
                    string f = a[i].Trim(), e = b[i].Trim();
                    if (a.Count > 1) AddPart(f, e);
                    string colon = _speech.Colon;
                    int x = f.IndexOf(" : ", StringComparison.Ordinal), y = e.IndexOf(colon, StringComparison.Ordinal);
                    if (x <= 0 || y <= 0 || f.IndexOf(" : ", x + 1, StringComparison.Ordinal) >= 0 || e.IndexOf(colon, y + 1, StringComparison.Ordinal) >= 0) continue;
                    AddPart(f.Substring(0, x), e.Substring(0, y));
                    AddPart(f.Substring(x + 3), e.Substring(y + colon.Length));
                }
        }

        private static void AddPart(string fr, string en)
        {
            if (fr.Length < 4 || en.Length < 2 || !HasLetters(fr) || Folded.ContainsKey(Fold(fr))) return;
            var holes = new HashSet<string>();
            foreach (Match m in HoleRx.Matches(fr)) holes.Add(m.Value);
            int need = 1 + 2 * holes.Count;   // « {0} pour {1} », coupé d'une phrase, dirait n'importe quoi ailleurs
            foreach (Match m in HoleRx.Matches(en)) if (!holes.Remove(m.Value)) return;
            if (holes.Count > 0) return;
            string bare = HoleRx.Replace(fr, "");
            int letters = 0;
            foreach (char c in bare) if (char.IsLetter(c)) letters++;
            if (letters < Math.Max(4, need)) return;
            if (char.IsUpper(fr[0]) && char.IsLower(en[0])) en = Capital(en);   // seule, elle commence une phrase
            _part = true;
            AddOne(fr, en);
            _part = false;
        }

        private static bool _part;

        private static int BySharpness(Template a, Template b)
        {
            int d = b.Fixed.CompareTo(a.Fixed);
            if (d == 0) d = b.Still.CompareTo(a.Still);
            if (d == 0) d = a.Bare.CompareTo(b.Bare);
            if (d == 0) d = a.Holes.CompareTo(b.Holes);
            if (d == 0) d = string.CompareOrdinal(a.Source, b.Source);
            return d != 0 ? d : a.Order.CompareTo(b.Order);   // deux fois la même phrase : la première de la table
        }

        private static readonly Regex NumOrHoleRx = new Regex(@"\{\w+\}|\d+", RegexOptions.Compiled);
        private static readonly Regex DigitsRx = new Regex(@"\d+", RegexOptions.Compiled);

        /// La phrase sans ses nombres, et sa traduction où chaque nombre sait d'où il vient.
        private static void AddNumbered(string fr, string en)
        {
            var from = new List<string>();
            foreach (Match m in NumOrHoleRx.Matches(fr)) from.Add(m.Value);
            if (from.Count == 0) return;
            int holes = from.FindAll(x => x[0] == '{').Count;   // « encore {0} fois » passe avant « encore 1 fois »
            string key = NumOrHoleRx.Replace(fr, "\u0001");
            if (Numbers.TryGetValue(key, out var first) && first.Holes >= holes) return;
            var used = new bool[from.Count];
            string target = NumOrHoleRx.Replace(en, m =>
            {
                for (int i = 0; i < used.Length; i++) if (!used[i] && from[i] == m.Value) { used[i] = true; return "{" + i + "}"; }
                int again = from.IndexOf(m.Value);
                return again >= 0 ? "{" + again + "}" : m.Value;
            });
            foreach (bool u in used) if (!u) return; // un nombre s'écrit en lettres en anglais : la phrase ne vaut que telle quelle
            Numbers[key] = new Numbered { Target = target, Holes = holes };
            if (HasLetters(key)) NumbersUp[Fold(key)] = Numbers[key];
        }

        private static string MatchNumbered(string s)
        {
            if (!DigitsRx.IsMatch(s)) return null;
            string key = DigitsRx.Replace(s, "\u0001");
            bool shout = false; // « LA BOUÉE N° 1 » : la table dit « La bouée n° 3 »
            if (!Numbers.TryGetValue(key, out var n) && !(shout = IsUpper(s) && NumbersUp.TryGetValue(Fold(key), out n))) return null;
            var values = new List<string>();
            foreach (Match m in DigitsRx.Matches(s)) values.Add(m.Value);
            return Fill(shout ? n.Target.ToUpperInvariant() : n.Target, values);
        }

        private static bool HasArticle(string name)
        {
            foreach (string the in _speech.Articles)
                if (name.Length > the.Length && char.ToUpperInvariant(name[0]) == the[0] && string.CompareOrdinal(name, 1, the, 1, the.Length - 1) == 0) return true;
            return false;
        }

        private static readonly Regex MidNameRx = new Regex(@"^(?:(?:le|la|les) |l')\p{Lu}", RegexOptions.Compiled | RegexOptions.CultureInvariant);

        /// « le Rat » : un nom, dont l'article a perdu sa majuscule au milieu d'une phrase. Traduit sans article (« Крыса », « Justice »), il garde la sienne ;
        /// avec le sien, il la perd aussi, même en allemand (« was der Mond vorhat »).
        private static bool StaysUp(string fr, string said) => MidNameRx.IsMatch(fr) ? !HasArticle(said) : _speech.KeepCase;

        /// Un texte que la table n'a qu'en capitales (« DER MOND »), demandé sans crier. En allemand les noms gardent leur majuscule : chaque mot reprend
        /// donc la casse qu'il a le plus souvent dans les autres lignes. Un mot jamais vu ailleurs (« ENGLISH ») est pris pour un nom.
        private static string Calm(string shout)
        {
            if (_cases == null)
            {
                var seen = new Dictionary<string, Dictionary<string, int>>(StringComparer.Ordinal);
                foreach (var pair in Whole)
                {
                    if (IsUpper(pair.Key) || IsUpper(pair.Value) && !_speech.Cjk) continue;   // celles qui crient ne disent rien
                    foreach (Match m in WordRx.Matches(pair.Value))
                    {
                        // en tête de phrase, la majuscule ne dit rien du mot : elle ne compte que s'il n'est nulle part ailleurs
                        int k = m.Index - 1;
                        while (k >= 0 && !char.IsLetterOrDigit(pair.Value[k]) && ".!?:\n•„“".IndexOf(pair.Value[k]) < 0) k--;
                        bool first = !_speech.Cjk && (k < 0 || !char.IsLetterOrDigit(pair.Value[k]));
                        string word = CaseKey(m.Value);
                        if (!seen.TryGetValue(word, out var forms)) seen[word] = forms = new Dictionary<string, int>(StringComparer.Ordinal);
                        forms.TryGetValue(m.Value, out int n);
                        forms[m.Value] = n + (first ? 1 : 1000);
                    }
                }
                _cases = seen.ToDictionary(p => p.Key, p => p.Value.OrderByDescending(f => f.Value).ThenBy(f => f.Key, StringComparer.Ordinal).First().Key, StringComparer.Ordinal);
            }
            return CapsRx.Replace(shout, m => _cases.TryGetValue(CaseKey(m.Value), out string word) ? word : Capital(m.Value.ToLowerInvariant()));
        }

        private static string CaseKey(string word) => word.ToUpperInvariant().Replace("ß", "SS");
        private static readonly Regex WordRx = new Regex(@"(?<!\{)[\p{Lu}\p{Ll}]{2,}", RegexOptions.Compiled | RegexOptions.CultureInvariant);
        private static readonly Regex CapsRx = new Regex(@"[\p{Lu}ß]{2,}", RegexOptions.Compiled | RegexOptions.CultureInvariant);
        private static readonly List<KeyValuePair<string, string>> Whole = new List<KeyValuePair<string, string>>();   // les lignes de la langue, pour y lire la casse des mots
        private static Dictionary<string, string> _cases;

        private static string Fill(string target, IList<string> values)
        {
            bool article = false;
            string r = NumHoleRx.Replace(target, x =>
            {
                int n = int.Parse(x.Groups[1].Value);
                if (n >= values.Count) return x.Value;
                string v = values[n];
                // « in the hand of the Toad » : l'article perd sa majuscule au milieu d'une phrase.
                if (x.Index < 2 || target[x.Index - 1] != ' ' || !char.IsLetter(target[x.Index - 2]) && target[x.Index - 2] != ',' || !HasArticle(v)) return v;
                article = true;
                return Lowered(v);
            });
            if (article)
                for (int i = 0; i + 1 < _speech.Joined.Length; i += 2)
                {
                    string two = _speech.Joined[i];
                    for (int at = 0; (at = r.IndexOf(two, at, StringComparison.Ordinal)) >= 0; at++)
                        if (at == 0 || !char.IsLetter(r[at - 1])) r = r.Substring(0, at) + _speech.Joined[i + 1] + r.Substring(at + two.Length);
                }
            return r;
        }

        private static readonly Regex PluralRx = new Regex(@"\[([^\[\]|]*)\|([^\[\]|]*)(?:\|([^\[\]|]*))?\]", RegexOptions.Compiled), VisibleNumRx = new Regex(@"(\d+)(?![^<]*>)", RegexOptions.Compiled | RegexOptions.RightToLeft);

        /// Pluriels : « 3 [carta|cartas] » (un, plusieurs) ; en russe « 3 [карта|карты|карт] » (1, 2 à 4, 5 et plus). Le nombre est le dernier écrit avant.
        private static string Plural(string s)
        {
            if (s == null || s.IndexOf('[') < 0) return s;
            return PluralRx.Replace(s, m =>
            {
                Match num = VisibleNumRx.Match(s, 0, m.Index);
                long n = num.Success && num.Length < 10 ? long.Parse(num.Value) : -1;
                if (!m.Groups[3].Success) return m.Groups[n == 1 || n == 0 && _table == Russian ? 1 : 2].Value;
                if (n < 0) return m.Groups[3].Value;
                long d = n % 10, h = n % 100;
                return m.Groups[d == 1 && h != 11 ? 1 : d >= 2 && d <= 4 && (h < 12 || h > 14) ? 2 : 3].Value;
            });
        }

        private static void Add(string fr, string en)
        {
            // Un bout de phrase collé derrière un autre (« Pioche 1. » + « Chaque morsure fait 2 dégâts. ») doit aussi se trouver seul.
            if (HoleRx.IsMatch(fr) && fr.Trim().Length != fr.Length && fr.Trim().Length > 0) AddOne(fr.Trim(), en.Trim(), true);
            AddOne(fr, en);
        }

        /// La version améliorée d'une carte perd souvent son « Mue. » final.
        private static void AddMolts(List<KeyValuePair<string, string>> all)
        {
            if (!Exact.TryGetValue("Mue.", out string molt)) return;
            foreach (var p in all)
                if (p.Key.EndsWith(" Mue.", StringComparison.Ordinal) && p.Value.EndsWith(molt, StringComparison.Ordinal) && p.Value.Length > molt.Length)
                    AddOne(p.Key.Substring(0, p.Key.Length - 5), p.Value.Substring(0, p.Value.Length - molt.Length).TrimEnd());
        }

        private static void AddOne(string fr, string en, bool bare = false)
        {
            AddNumbered(fr, en);
            if (!HoleRx.IsMatch(fr))
            {
                Exact[fr] = en;
                string f = Fold(fr);
                bool shout = IsUpper(fr);
                if (f.Length > 0 && (!Folded.TryGetValue(f, out string known) || IsUpper(known) && !shout))
                    Folded[f] = en;
                string t = fr.Trim();
                if (!_part && t.Length >= 4 && t.Length <= 60 && (fr.StartsWith(" ") || fr.EndsWith(" ") || t.IndexOf(' ') > 0))
                    Pieces.Add(new KeyValuePair<string, string>(fr, en));
                return;
            }
            // Modèle : les {n} deviennent des captures ; le texte fixe doit correspondre mot pour mot.
            var rx = new StringBuilder("^");
            int last = 0, holes = 0;
            string still = HoleRx.Replace(fr, "");
            if (!HasLetters(still) && still.Length < 6) return; // « {0} » seul : rien à traduire
            var order = new List<string>();
            foreach (Match m in HoleRx.Matches(fr))
            {
                rx.Append(Regex.Escape(fr.Substring(last, m.Index - last)));
                rx.Append("(.+?)");
                order.Add(m.Groups[1].Value);
                last = m.Index + m.Length;
                holes++;
            }
            rx.Append(Regex.Escape(fr.Substring(last)));
            rx.Append('$');
            // La cible se réécrit avec les numéros de capture (ordre d'apparition en français).
            string target = HoleRx.Replace(en, m =>
            {
                int at = order.IndexOf(m.Groups[1].Value);
                return at < 0 ? m.Value : "{" + at + "}";
            });
            string anchor = "";
            int letters = 0;
            foreach (string part in HoleRx.Split(fr).Where((x, i) => i % 2 == 0))
            {
                if (part.Length > anchor.Length) anchor = part;
                foreach (char c in part) if (char.IsLetter(c)) letters++;
            }
            var tpl = new Template { Source = rx.ToString(), Anchor = anchor, AnchorUp = anchor.ToUpperInvariant(), Target = target, Holes = holes, Fixed = letters, Still = still.Length, Pointed = fr[fr.Length - 1] == '.', Dressed = fr.IndexOf('<') >= 0, Lines = fr.IndexOf('\n') >= 0, Bare = bare, Order = Templates.Count };
            Templates.Add(tpl);
        }

        private static string Fold(string s) => s.Trim().ToUpperInvariant();

        private static bool HasLetters(string s)
        {
            foreach (char c in s) if (char.IsLetter(c)) return true;
            return false;
        }

        private static bool IsUpper(string s)
        {
            bool any = false;
            foreach (char c in s)
            {
                if (!char.IsLetter(c)) continue;
                if (char.IsLower(c)) return false;
                any = true;
            }
            return any;
        }

        /// <summary>Le texte à afficher dans la langue choisie.</summary>
        public static string T(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            if (_lang == French) return Meld(s);
            if (!HasLetters(s)) return s;
            s = Plain(s);
            lock (Gate)
            {
                if (Cache.TryGetValue(s, out string hit)) return hit;
                string r = Tidy(Translate(s, 0) ?? Loosely(s) ?? Fallback(s));
                if (Cache.Count > 20000) Cache.Clear();
                Cache[s] = r;
                return r;
            }
        }

        private static readonly Regex MeldRx = new Regex(@"(?<!\w)([Àà]|[Dd]e) ((?:<[^<>]+>)*)(Les?) (?=(?:<[^<>]+>)*\p{Lu})", RegexOptions.Compiled | RegexOptions.CultureInvariant);

        /// Les héros, les anges et les familiers dont le nom porte un article, au milieu d'une phrase. Un titre de carte ou de relique garde sa majuscule.
        private static readonly Lazy<Regex> MidRx = new Lazy<Regex>(() =>
        {
            ArcanaCatalog c = ArcanaContent.Build();
            IEnumerable<string> names = c.Classes.Values.Select(h => h.Name).Concat(c.Foes.Values.Select(f => f.Name)).Concat(c.Familiars.Values.Select(f => f.Name));
            string all = string.Join("|", names.Where(n => ArticleRx.IsMatch(n)).Distinct().Select(n => Regex.Escape(n.Substring(1)).Replace("\\ ", "[ \u00A0](?:<[^<>]+>)*")));   // « Le <nobr>Serpent 0.</nobr> » aussi
            return new Regex(@"(?<=[\p{Ll},:][ \u00A0](?:<[^<>]+>)*)L(?=(?:" + all + @")(?!\w))", RegexOptions.Compiled | RegexOptions.CultureInvariant);
        });

        /// Le français ne reçoit que des retouches : les règles collent un nom derrière « à » ou « de » (« elle va à Le Rat »), et on lit « elle va au Rat » ;
        /// derrière un autre mot (« Seul Le Rat le blesse »), on lit « Seul le Rat le blesse ».
        private static string Meld(string s)
        {
            if (s.IndexOf("Le", StringComparison.Ordinal) >= 0)
                s = MeldRx.Replace(s, m =>
                {
                    bool to = m.Groups[1].Length == 1, many = m.Groups[3].Length == 3;
                    string word = to ? many ? "aux" : "au" : many ? "des" : "du";
                    return (char.IsUpper(m.Value[0]) ? Capital(word) : word) + " " + m.Groups[2].Value;
                });
            if (s.IndexOf(" L", StringComparison.Ordinal) > 0 || s.IndexOf(">L", StringComparison.Ordinal) > 0) s = MidRx.Value.Replace(s, "l");
            return Once(Agreed(s));
        }

        private static readonly Regex ManyRx = new Regex(@"(?<!\d)(\d+)((?: \p{L}+\(s\))+)|(?<=\(1 (?:paré|PV restant))s(?=\))", RegexOptions.Compiled | RegexOptions.CultureInvariant);

        /// « 1 Stigmate(s) » se lit « 1 Stigmate », « 2 Membre(s) fantôme(s) » « 2 Membres fantômes », et « (1 parés) » « (1 paré) ».
        private static string Agreed(string s) => s.IndexOf("s)", StringComparison.Ordinal) < 0 ? s
            : ManyRx.Replace(s, m => m.Groups[1].Value + m.Groups[2].Value.Replace("(s)", m.Groups[1].Value == "1" || m.Groups[1].Value == "0" ? "" : "s"));

        private static readonly char[] Points = { '.', '。' };

        /// Un nom ou un effet qui finit déjà par un signe (« Bis ! », « +20 PV max. »), puis le point de la phrase : le point de trop s'en va.
        private static string Once(string s)
        {
            if (s.IndexOf("<alpha", StringComparison.Ordinal) >= 0) return s;   // WaitDots : ses trois points, dont certains transparents
            for (int i = s.IndexOfAny(Points); i >= 0; i = i < s.Length ? s.IndexOfAny(Points, i) : -1)
            {
                int k = i - 1;
                while (k > 0 && s[k] == '>' && s.LastIndexOf('<', k) >= 0) k = s.LastIndexOf('<', k) - 1;   // « <b>Bis !</b>. »
                bool twice = k >= 0 && s[k] == s[i] && (k == 0 || s[k - 1] != s[i]) && (i + 1 == s.Length || s[i + 1] != s[i]);   // « ... » reste
                if (twice || k >= 0 && "!?…！？".IndexOf(s[k]) >= 0) s = s.Remove(i, 1); else i++;
            }
            return s;
        }

        private static bool _loose;

        /// Un joueur peut s'appeler « Chat » ou « Pas » : si rien ne va autrement, un mot français inconnu passe pour son nom.
        private static string Loosely(string s)
        {
            _loose = true;
            try { return Translate(s, 0); }
            finally { _loose = false; }
        }

        /// <summary>Traduction stricte : null si rien ne correspond, ou si un mot français resterait au milieu (sert aux essais).</summary>
        public static string TryT(string s)
        {
            lock (Gate) return Tidy(Translate(Plain(s), 0));
        }

        /// Les espaces insécables et les &lt;nobr> (CombatScreen.KeepTogether) tiennent ensemble des mots français : la table ne les connaît pas.
        private static string Plain(string s)
        {
            if (s == null) return null;
            if (s.IndexOf('\u00A0') >= 0) s = s.Replace('\u00A0', ' ');
            return s.IndexOf("nobr>", StringComparison.Ordinal) < 0 ? s : s.Replace("<nobr>", "").Replace("</nobr>", "");
        }

        private static readonly Regex WideGapRx = new Regex(@"(?<=[。，：！？；、”])((?:<[^<>]+>)*) +", RegexOptions.Compiled);

        /// Le chinois ne met pas d'espace après sa ponctuation.
        private static string Tidy(string s) => s == null ? null : Once(!_speech.Cjk ? s : WideGapRx.Replace(ThinStopRx.Replace(s, "。"), "$1"));

        /// Un point français resté après un mot chinois.
        private static readonly Regex ThinStopRx = new Regex(@"(?<=[\u3400-\u9fff）”])\.(?!\w)", RegexOptions.Compiled);

        /// Plusieurs phrases à la suite : on prend à chaque fois la plus longue suite connue d'un bloc (un titre, puis tout un récit).
        private static string BySentences(string s, int depth)
        {
            var parts = SplitSentences(s);
            int n = parts.Count;
            if (n < 2) return null;
            var best = new string[n + 1];
            best[n] = "";
            for (int i = n - 1; i >= 0; i--)
            {
                var run = new StringBuilder();
                for (int k = i; k < n; k++) run.Append(parts[k]);
                for (int j = n; j > i && best[i] == null; j--)
                {
                    if (best[j] != null && !(i == 0 && j == n))
                    {
                        string t = Translate(run.ToString(), depth + 1, true);
                        if (t != null) best[i] = t + best[j];
                    }
                    run.Length -= parts[j - 1].Length;
                }
            }
            return best[0];
        }

        /// whole : la phrase d'un bloc, sans la couper en plusieurs.
        private static string Translate(string s, int depth, bool whole = false)
        {
            if (string.IsNullOrEmpty(s) || !HasLetters(s)) return s;
            string key = whole ? "\u0002" + s : s;
            if (_loose)
            {
                // le nom inconnu n'est que dans un morceau : les autres gardent leur traduction stricte
                _loose = false;
                string firm = Translate(s, depth, whole);
                _loose = true;
                if (firm != null) return firm;
                key = "\u0003" + key;
            }
            if (Memo.TryGetValue(key, out string hit))
            {
                if (!Hasty.TryGetValue(key, out int from)) return hit;
                if (from <= depth) { _cuts++; return hit; }
            }
            if (Unknown.TryGetValue(key, out int tried) && tried <= depth) return null; // déjà cherché d'aussi haut : rien de neuf plus bas
            int cuts = _cuts;
            string r = Plural(Seek(s, depth, whole));
            if (Memo.Count + Unknown.Count > 40000) { Memo.Clear(); Unknown.Clear(); Hasty.Clear(); }
            if (r == null) { Unknown[key] = depth; return null; }
            Memo[key] = r;
            if (_cuts == cuts) Hasty.Remove(key); else Hasty[key] = depth;
            return r;
        }

        /// Trouvé trop bas, là où la recherche s'arrête : plus haut, on cherche encore. Sans cela, un texte dépendrait de ceux affichés avant lui.
        private static readonly Dictionary<string, int> Hasty = new Dictionary<string, int>(StringComparer.Ordinal);
        private static int _cuts;

        private static string Seek(string s, int depth, bool whole)
        {
            if (string.IsNullOrEmpty(s) || !HasLetters(s)) return s;
            if (Exact.TryGetValue(s, out string en)) return en;

            // Espaces autour : on les garde.
            string trimmed = s.Trim();
            if (trimmed.Length != s.Length && trimmed.Length > 0)
            {
                string inner = Translate(trimmed, depth + 1, whole);
                if (inner != null)
                {
                    int lead = s.IndexOf(trimmed, StringComparison.Ordinal);
                    return s.Substring(0, lead) + inner + s.Substring(lead + trimmed.Length);
                }
                return null;
            }

            // Majuscules (« QUITTER ») : on cherche sans tenir compte de la casse et on remet en majuscules.
            if (Folded.TryGetValue(Fold(s), out en))
            {
                en = en.Trim();
                if (en.Length == 0) return en;
                if (IsUpper(s)) return en.ToUpperInvariant();
                if (_speech.KeepCase) { if (IsUpper(en)) en = Calm(en); }
                else if (IsUpper(en) && en.Length > 3) en = en.Substring(0, 1) + en.Substring(1).ToLowerInvariant().Replace("melchisedec", "Melchisedec");
                int first = 0; // « ¿QUÉ CARTA? » : la première lettre n'est pas toujours le premier signe
                while (first < en.Length - 1 && !char.IsLetter(en[first])) first++;
                return char.IsUpper(s[0]) ? en.Substring(0, first) + char.ToUpperInvariant(en[first]) + en.Substring(first + 1) : char.IsLower(s[0]) && !StaysUp(s, en) ? Lowered(en) : en;
            }
            if (depth > 6) { _cuts++; return null; }

            // « • La bonne âme : Le Hibou. » : la puce d'une liste se garde, sa ligne se traduit.
            if (s.Length > 2 && s[0] == '•' && s[1] == ' ' && s.IndexOf('\n') < 0)
            {
                string item = Translate(s.Substring(2), depth + 1, whole);
                if (item != null) return "• " + item;
            }

            bool tags = s.IndexOf('<') >= 0 && TagRx.IsMatch(s);
            // « du Rat », « au Rat » : les phrases de la table disent « de {0} », « à {0} ».
            string open = tags ? null : Uncontract(s);
            string counted = MatchNumbered(s) ?? (open == null ? null : MatchNumbered(open));
            if (counted != null) return counted;

            // Une liste de noms de la table (« Cape et Babiole, Ventre Dur ») passe avant les modèles, qui la couperaient au milieu d'un nom.
            string names = KnownList(s) ?? (tags ? null : Ballots(s, depth));
            if (names != null) return names;

            // Des lignes toutes connues telles quelles : un modèle ne doit pas en avaler deux d'un coup.
            if (s.IndexOf('\n') >= 0)
            {
                string[] rows = s.Split('\n');
                int known = 0;
                for (; known < rows.Length; known++)
                {
                    string row = rows[known];
                    if (!HasLetters(row)) continue;
                    if (Exact.TryGetValue(row, out en) || (en = MatchNumbered(row)) != null) rows[known] = Plural(en); else break;
                }
                if (known == rows.Length) return string.Join("\n", rows);
            }

            // Dans un trou de modèle, « toi 6, rendu 3  ·  Le Crapaud 2, rendu 0 » : chacun pour soi, avant qu'un modèle n'avale le voisin.
            if (depth > 0 && !tags && s.IndexOf("  ·  ", StringComparison.Ordinal) > 0)
            {
                string each = Join(s.Split(new[] { "  ·  " }, StringSplitOptions.None), "  ·  ", depth);
                if (each != null) return each;
            }

            char end = s[s.Length - 1];
            // « 6 dégâts. [Vive] » : la mention tamponnée sur une carte, après son texte.
            int stamp = end == ']' && !tags ? s.LastIndexOf(" [", StringComparison.Ordinal) : -1;
            if (stamp > 0)
            {
                string card = Translate(s.Substring(0, stamp), depth + 1, whole), mention = Translate(s.Substring(stamp + 2, s.Length - stamp - 3), depth + 1, true);
                if (card != null && mention != null) return card + " [" + mention + "]";
            }
            // Une phrase de la table qui porte son point passe avant la même coupée de son point.
            if (end == '.' && !tags && _index != null && s.IndexOf(". ", StringComparison.Ordinal) < 0)
            {
                string pointed = TryList(_index.For(s, open).FindAll(t => t.Pointed), s, depth, false, false, null, open);
                if (pointed != null) return pointed;
            }
            // « Le Rat+ » : la carte améliorée. « Phrase. » : la phrase sans son point.
            if ((end == '+' || end == '.' && s.IndexOf(". ", StringComparison.Ordinal) < 0) && s.Length > 2)
            {
                string body = s.Substring(0, s.Length - 1).TrimEnd();
                if (Exact.TryGetValue(body, out en) || (en = MatchNumbered(body)) != null || (end == '.' && (en = Translate(body, depth + 1, true)) != null)) return en + (end == '.' ? _speech.Stop : "+");
            }
            int space = s.LastIndexOf(' ');
            if (space > 0 && char.IsDigit(end) && s.IndexOf(", ", StringComparison.Ordinal) < 0 && DigitsRx.Match(s, space + 1).Length == s.Length - space - 1)
            {
                string named = s.Substring(0, space); // « Le Rat 78 » ; en majuscules, « AVEU 2 », le titre d'une bulle
                if (Exact.TryGetValue(named, out en) || IsUpper(named) && (Folded.ContainsKey(Fold(named)) || Folded.ContainsKey(Fold(named + "."))) && (en = Translate(named, depth + 1, true)) != null || NameLike(named) && named.IndexOf('.') < 0 && (en = named) != null) return en + s.Substring(space);
            }
            if (char.IsLetterOrDigit(end) && s.Length > 6)
            {
                string dotted = s + ".";
                if ((Exact.TryGetValue(dotted, out en) || (en = MatchNumbered(dotted)) != null) && en.EndsWith(_speech.Stop, StringComparison.Ordinal)) return en.Substring(0, en.Length - 1);
                // « LE SÉRAPHIN », en majuscules : la table ne l'a que dans « Le Séraphin. Il se couvre le visage… »
                if (IsUpper(s) && Folded.TryGetValue(Fold(dotted), out en) && en.EndsWith(_speech.Stop, StringComparison.Ordinal)) return en.Substring(0, en.Length - 1).ToUpperInvariant();
            }
            if (s[0] == '«' && end == '»' && s.IndexOf('«', 1) < 0 && s.Length > 4)
            {
                string inner = s.Substring(1, s.Length - 2).Trim(), quoted = inner.Length == 1 ? inner : Translate(inner, depth + 1);   // « A » : une lettre de la planche Ouija
                if (quoted != null) return _speech.Open + quoted + _speech.Close;
            }

            bool several = !tags && s.IndexOf(". ", StringComparison.Ordinal) > 0;
            if (!tags)
            {
                string viaTemplate = MatchTemplate(s, depth, several, open);
                if (viaTemplate != null) return viaTemplate;
            }

            // Plusieurs lignes : un paragraphe connu d'un bloc, sinon chaque ligne à part.
            if (s.IndexOf('\n') >= 0)
            {
                string block = tags ? TryList(Dressed, s, depth, false) ?? MatchTemplate(s, depth) : null;
                if (block == null && s.IndexOf("\n\n", StringComparison.Ordinal) > 0) block = Join(s.Split(new[] { "\n\n" }, StringSplitOptions.None), "\n\n", depth - 1);
                return block ?? Join(s.Split('\n'), "\n", depth - 1) ?? (tags ? BetweenTags(s, depth) : several ? MatchTemplate(s, depth) : null);
            }

            // Des comptes côte à côte, séparés par du vide : « 12 attaques   5 parades ».
            if (tags && s.IndexOf("   ", StringComparison.Ordinal) > 0)
            {
                string each = Join(s.Split(new[] { "   " }, StringSplitOptions.None), "   ", depth);
                if (each != null) return each;
            }

            // Mots mis en gras, en couleur, en grand : on traduit la phrase entière, puis on remet la mise en forme sur les mêmes mots.
            // La table peut aussi donner la phrase avec ses balises : elle passe d'abord.
            if (tags) return TryList(Dressed, s, depth, false) ?? Styled(s, depth) ?? BetweenTags(s, depth) ?? MatchTemplate(s, depth);

            // Plusieurs phrases : l'une après l'autre, avant que « et » ou « : » ne coupe au milieu de l'une d'elles.
            if (!whole)
            {
                string bits = BySentences(s, depth);
                if (bits != null) return bits;
            }

            // « DIEU ! », « Le Rat… » : les mots sont connus, chaque langue met sa ponctuation.
            if (s.Length > 2 && !tags && (end == '…' ? char.IsLetterOrDigit(s[s.Length - 2]) : (end == '!' || end == '?') && s[s.Length - 2] == ' ' && char.IsLetterOrDigit(s[s.Length - 3])))
            {
                string word = Translate(s.Substring(0, s.Length - 1).TrimEnd(), depth + 1, true);
                if (word != null) return (end == '!' ? _speech.Shout : end == '?' ? _speech.Ask : "{0}…").Replace("{0}", word);
            }

            // Une longue liste : « Aile Repliée, Aube+, Miracle ».
            if (s.IndexOf(", ", StringComparison.Ordinal) != s.LastIndexOf(", ", StringComparison.Ordinal))
            {
                string[] parts = s.Split(new[] { ", " }, StringSplitOptions.None);
                bool all = Array.TrueForAll(parts, Capitalized);
                string items = Join(parts, all ? _speech.Between : _speech.Comma, depth, all && parts[parts.Length - 1].IndexOf(" et ", StringComparison.Ordinal) > 0);
                if (items != null) return items;
            }
            if (s.IndexOf(" ; ", StringComparison.Ordinal) > 0)
            {
                string items = Join(s.Split(new[] { " ; " }, StringSplitOptions.None), _speech.Semi, depth);
                if (items != null) return items;
            }

            // Séparateurs courants entre deux morceaux.
            foreach (string sep in Seps)
            {
                int at = s.IndexOf(sep, StringComparison.Ordinal);
                if (at > 0 && at + sep.Length < s.Length)
                {
                    string left = s.Substring(0, at), right = s.Substring(at + sep.Length);
                    bool named = !_loose || sep == ", " || sep == " et ";   // « Loïc : blanc » : le nom d'un joueur reste tel quel
                    string ta = Translate(left, depth + 1), a = ta ?? (named && NameLike(left) ? left : null);
                    string tb = a == null ? null : Translate(right, depth + 1), b = a == null ? null : tb ?? (named && NameLike(right) ? right : null);
                    if (tb != null && sep == ", " && right.IndexOf(" et ", StringComparison.Ordinal) > 0 && Listed(left, right) && HasArticle(b)) b = Lowered(b);   // « The Toad, the Rat and the Dog »
                    if (a != null && b != null && (ta != null || tb != null) && (a != left || b != right || !named || !HasLetters(left) || !HasLetters(right))) return a + (sep == " et " ? _speech.And : sep == " : " ? _speech.Colon : sep == " ; " ? _speech.Semi : sep == ", " ? Listed(left, right) ? _speech.Between : _speech.Comma : sep) + b;
                }
            }

            // Une majuscule mise ou ôtée après une coupe : « un ange au choix… » / « Un ange au choix… ».
            if (char.IsLetter(s[0]) && s.Length > 3)
            {
                bool low = char.IsLower(s[0]);
                string flip = (low ? char.ToUpperInvariant(s[0]) : char.ToLowerInvariant(s[0])) + s.Substring(1);
                string f = MatchNumbered(flip) ?? (tags ? null : MatchTemplate(flip, depth, several));
                if (!string.IsNullOrEmpty(f)) return !low ? Capital(f) : StaysUp(s, f) ? f : Lowered(f);
            }

            // « +3 BRÛLURE », « 2 Braise », « ✋ Le Rat » : le mot est connu ; le nombre, ou le signe, se garde.
            Match gain = GainRx.Match(s);
            if (gain.Success && !tags)
            {
                string word = Translate(gain.Groups[2].Value, depth + 1, true);
                if (word != null) return gain.Groups[1].Value + word;
            }

            // Une phrase d'un bloc ne se laisse pas avaler avec sa voisine ; le texte entier, en dernier, si.
            return !whole && several ? MatchTemplate(s, depth) : null;
        }

        private static readonly Regex GainRx = new Regex(@"^(\+?\d+ |[\p{So}·]+ +)([\p{L}«][^.]*)$", RegexOptions.Compiled | RegexOptions.CultureInvariant);
        private static readonly string[] Seps = { " — ", " · ", " : ", " • ", " | ", " / ", " ; ", ", ", " et " };

        private static readonly Regex DuRx = new Regex(@"\bdu (?=[A-ZÀ-Ý])", RegexOptions.Compiled), AuRx = new Regex(@"\bau (?=[A-ZÀ-Ý])", RegexOptions.Compiled),
            DesRx = new Regex(@"\bdes (?=[A-ZÀ-Ý])", RegexOptions.Compiled), AuxRx = new Regex(@"\baux (?=[A-ZÀ-Ý])", RegexOptions.Compiled);

        /// L'inverse, pour un nom qui portait déjà son article : « Fil de Le Rasoir » redevient « Fil du Rasoir ».
        private static string Contract(string s)
        {
            string r = s.Replace("à Les ", "aux ").Replace("de Les ", "des ").Replace("à Le ", "au ").Replace("de Le ", "du ");
            return r == s ? null : r;
        }

        private static string Uncontract(string s)
        {
            string r = AuxRx.Replace(DesRx.Replace(AuRx.Replace(DuRx.Replace(s, "de Le "), "à Le "), "de Les "), "à Les ");
            return r == s ? null : r;
        }

        private static string KnownList(string s)
        {
            if (s.IndexOf(", ", StringComparison.Ordinal) < 0) return null;
            string[] parts = s.Split(new[] { ", " }, StringSplitOptions.None);
            string sep = parts.Length > 2 ? Array.TrueForAll(parts, Capitalized) ? _speech.Between : _speech.Comma : Listed(parts[0], parts[1]) ? _speech.Between : _speech.Comma;
            for (int i = 0; i < parts.Length; i++)
            {
                bool plus = parts[i].EndsWith("+", StringComparison.Ordinal);
                if (!Exact.TryGetValue(plus ? parts[i].Substring(0, parts[i].Length - 1) : parts[i], out string t)) return null;
                parts[i] = plus ? t + "+" : t;
            }
            return string.Join(sep, parts);
        }

        /// Une liste de noms (« Le Rat, Loïc et Zorglub »), pas une phrase (« Sinon, personne n'a rien ») : le chinois ne met pas la même virgule.
        private static bool Listed(string left, string right) => Capitalized(left) && Capitalized(right) && (ArticleRx.IsMatch(left) || ArticleRx.IsMatch(right) || NameLike(left) && !Exact.ContainsKey(left));
        private static bool Capitalized(string s) => s.Length > 0 && char.IsUpper(s[0]);
        private static readonly Regex ArticleRx = new Regex(@"^(?:Le|La|Les) |^L'", RegexOptions.Compiled);

        private static readonly Regex VoteRx = new Regex(@", (?=\d+ pour « )", RegexOptions.Compiled);

        /// Les votes. Dans l'urne : « 2 pour « Fouiller les poches », 1 pour « Attendre » ». Qui a voté pour qui : « Loïc : Marie, Marie : blanc »,
        /// rien que des noms, de joueurs ou de la table, deux par deux.
        private static string Ballots(string s, int depth)
        {
            if (s.IndexOf(", ", StringComparison.Ordinal) < 0) return null;
            if (char.IsDigit(s[0]) && VoteRx.IsMatch(s)) return Join(VoteRx.Split(s), _speech.Comma, depth);
            if (s.IndexOf(" : ", StringComparison.Ordinal) < 0) return null;
            string[] parts = s.Split(new[] { ", " }, StringSplitOptions.None);
            for (int i = 0; i < parts.Length; i++)
            {
                string[] two = parts[i].Split(new[] { " : " }, StringSplitOptions.None);
                if (two.Length != 2) return null;
                for (int k = 0; k < 2; k++)
                    if (Exact.TryGetValue(two[k], out string t)) two[k] = t;
                    else if (!NameLike(two[k])) return null;
                parts[i] = two[0] + _speech.Colon + two[1];
            }
            return string.Join(_speech.Comma, parts);
        }

        /// names : « Le Crapaud, Le Rat, Le Serpent et Le Chien » ; l'article ne garde sa majuscule que devant le premier.
        private static string Join(string[] parts, string sep, int depth, bool names = false)
        {
            var b = new StringBuilder();
            bool known = false;
            for (int i = 0; i < parts.Length; i++)
            {
                if (i > 0) b.Append(sep);
                string t = Translate(parts[i], depth + 1);
                if (t != null) known |= HasLetters(t);
                else if (_loose || !NameLike(parts[i].Trim())) return null;
                b.Append(t == null ? parts[i] : names && i > 0 && HasArticle(t) ? Lowered(t) : t);   // un nom de joueur parmi des morceaux connus
            }
            return known ? b.ToString() : null;
        }

        private static List<string> SplitSentences(string s)
        {
            var list = new List<string>();
            int start = 0;
            for (int i = 0; i < s.Length - 1; i++)
            {
                char c = s[i];
                if ((c == '。' || c == '！' || c == '？') && s[i + 1] != '”' || c == '”' && i > 0 && "。！？".IndexOf(s[i - 1]) >= 0 && "。，、；：）".IndexOf(s[i + 1]) < 0)
                {
                    list.Add(s.Substring(start, i + 1 - start)); // en chinois, pas d'espace entre deux phrases
                    start = i + 1;
                    continue;
                }
                bool stop = c == '.' || c == '!' || c == '?' || c == '…';
                // « Personne ne regarde. » puis la suite, si elle commence une phrase (« Crie « Ici ! » là où est ta patte » n'en fait qu'une)
                if (c == '»' && i >= 2) stop = ".!?…".IndexOf(s[s[i - 1] == ' ' ? i - 2 : i - 1]) >= 0 && i + 2 < s.Length && !char.IsLower(s[i + 2]);
                if (stop && s[i + 1] == ' ' && i + 2 < s.Length && s[i + 2] != '»')
                {
                    list.Add(s.Substring(start, i + 2 - start));
                    start = i + 2;
                }
            }
            if (start < s.Length) list.Add(s.Substring(start));
            return list;
        }

        private static readonly Regex TagRx = new Regex(@"<[^<>]+>", RegexOptions.Compiled);

        private static readonly Regex DropCapRx = new Regex(@"^<b>(<font=[^<>]+><size=[^<>]+><color=[^<>]+>)(\p{L})(</color></size></font>)(?=['’]?\p{L})", RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private sealed class Span { public string Open, Close; public int Start, End; }

        /// « Donne <b>2</b> <b>Marques</b>. » : la phrase nue est traduite d'un bloc, puis chaque mot décoré est retrouvé dans l'anglais.
        /// Rend null si une balise n'entoure rien (image, espace…) ou si la phrase nue n'est pas connue.
        private static string Styled(string s, int depth)
        {
            // Une carte qui commence par un mot-clé (« <b>[V]eille</b>. 4 dégâts… ») : la grande lettre rouge est posée DANS le gras. On traduit
            // sans elle, puis on la repose sur la première lettre de la traduction (43 cartes restaient à moitié en français, 24 décembre).
            Match cap = DropCapRx.Match(s);
            if (cap.Success)
            {
                string whole = Translate("<b>" + cap.Groups[2].Value + s.Substring(cap.Length), depth + 1);
                if (whole == null) return null;
                int i = 0;
                while (i < whole.Length && whole[i] == '<') { int j = whole.IndexOf('>', i); if (j < 0) return whole; i = j + 1; }
                return i >= whole.Length || !char.IsLetter(whole[i]) ? whole : whole.Substring(0, i) + cap.Groups[1].Value + whole[i] + cap.Groups[3].Value + whole.Substring(i + 1);
            }
            var plain = new StringBuilder();
            var spans = new List<Span>();
            var open = new List<KeyValuePair<string, int>>();
            string closing = "";
            int spanStart = -1, last = 0;
            foreach (Match m in TagRx.Matches(s))
            {
                plain.Append(s, last, m.Index - last);
                last = m.Index + m.Length;
                if (m.Value[1] != '/')
                {
                    if (open.Count > 0 && plain.Length > open[open.Count - 1].Value) return null; // décor dans un décor déjà commencé
                    if (open.Count == 0) { closing = ""; spanStart = plain.Length; }
                    if (closing.Length > 0) return null;
                    open.Add(new KeyValuePair<string, int>(m.Value, plain.Length));
                }
                else
                {
                    if (open.Count == 0) return null;
                    string name = m.Value.Substring(2, m.Value.Length - 3);
                    string opener = open[open.Count - 1].Key;
                    if (string.CompareOrdinal(opener, 1, name, 0, name.Length) != 0) return null;
                    if (closing.Length > 0 && plain.Length != spans[spans.Count - 1].End || plain.Length == spanStart) return null;
                    if (closing.Length == 0) spans.Add(new Span { Open = "", Start = spanStart, End = plain.Length });
                    closing += m.Value;
                    Span sp = spans[spans.Count - 1];
                    sp.Open = opener + sp.Open;
                    sp.Close = closing;
                    open.RemoveAt(open.Count - 1);
                }
            }
            if (open.Count > 0 || spans.Count == 0) return null;
            plain.Append(s, last, s.Length - last);
            string bare = plain.ToString();
            string en = Translate(bare, depth + 1);
            if (en == null) return null;

            var b = new StringBuilder();
            int at = 0;
            foreach (Span sp in spans)
            {
                string word = bare.Substring(sp.Start, sp.End - sp.Start);
                int found, length;
                if (sp.Start == 0 && sp.End == bare.Length) { found = 0; length = en.Length; }
                else if (sp.Start == 0 && word.Length == 1 && bare.Length > 1 && char.IsLetter(bare[1]) || sp.Start == 0 && word.Length == 1 && char.IsLetter(word[0])) { found = FirstLetter(en); length = 1; } // lettrine
                else found = Locate(en, word, at, depth, out length);
                if (found < at || found + length > en.Length) continue; // mot introuvable en anglais : la phrase reste, sans décor
                b.Append(en, at, found - at).Append(sp.Open).Append(en, found, length).Append(sp.Close);
                at = found + length;
            }
            return b.Append(en, at, en.Length - at).ToString();
        }

        private static int FirstLetter(string s)
        {
            for (int i = 0; i < s.Length; i++) if (char.IsLetter(s[i])) return i;
            return 0;
        }

        private static int Locate(string en, string word, int at, int depth, out int length)
        {
            if (HasLetters(word))
            {
                string w = Translate(word, depth + 1);
                if (w != null)
                {
                    // « Marks » dans « Mark », « Броня » dans « Брони » : la fin du mot peut changer
                    int least = _table == English ? w.EndsWith("s", StringComparison.Ordinal) && w.Length > 4 ? w.Length - 1 : w.Length : _speech.Cjk ? w.Length : Math.Max(3, w.Length - 3);
                    for (int cut = w.Length; cut >= least || cut == w.Length; cut--)
                    {
                        string x = w.Substring(0, cut);
                        int i = Word(en, x, at);
                        if (i < 0) continue;
                        length = x.Length;
                        while (i + length < en.Length && Spelled(en[i + length])) length++;
                        return i;
                    }
                }
                length = 0;
                return -1;
            }
            length = word.Length;
            return Word(en, word, at);
        }

        /// Une lettre d'un mot écrit en lettres : en chinois, les mots se touchent.
        private static bool Spelled(char c) => char.IsLetter(c) && c < 0x2E80;

        /// Un mot entier (le début du mot suffit : « Mark » trouve « Marks »).
        private static int Word(string s, string w, int from)
        {
            for (int i = s.IndexOf(w, from, StringComparison.OrdinalIgnoreCase); i >= 0; i = i + 1 < s.Length ? s.IndexOf(w, i + 1, StringComparison.OrdinalIgnoreCase) : -1)
            {
                if (i > 0 && (char.IsDigit(s[i - 1]) || Spelled(s[i - 1]) && Spelled(w[0]))) continue;
                int e = i + w.Length;
                if (char.IsDigit(w[w.Length - 1]) && e < s.Length && char.IsDigit(s[e])) continue;
                return i;
            }
            return -1;
        }

        private static string BetweenTags(string s, int depth)
        {
            var b = new StringBuilder();
            int last = 0;
            bool any = false;
            foreach (Match m in TagRx.Matches(s))
            {
                string part = s.Substring(last, m.Index - last);
                if (HasLetters(part))
                {
                    string t = Translate(part, depth + 1);
                    if (t == null) return null;
                    b.Append(t);
                    any = true;
                }
                else b.Append(part);
                b.Append(m.Value);
                last = m.Index + m.Length;
            }
            if (last == 0) return null;
            string tail = s.Substring(last);
            if (HasLetters(tail))
            {
                string t = Translate(tail, depth + 1);
                if (t == null) return null;
                b.Append(t);
                any = true;
            }
            else b.Append(tail);
            return any ? b.ToString() : s;
        }

        /// calm : aucun trou n'avale la fin d'une phrase et le début d'une autre. open : la phrase, avec « de Le Rat » pour « du Rat ».
        private static string MatchTemplate(string s, int depth, bool calm = false, string open = null)
        {
            if (_index == null) return null;
            // Une phrase coupée de son point essaie aussi les modèles qui portent le leur, à leur rang.
            string dotted = s.Length > 6 && char.IsLetterOrDigit(s[s.Length - 1]) ? s + "." : null;
            string r = TryList(_index.For(dotted ?? s, open == null || dotted == null ? open : open + "."), s, depth, false, calm, dotted, open);
            // Titre mis en majuscules après coup : « IL TE MANQUE 12 PIÈCES ».
            return r != null || !IsUpper(s) ? r : TryList(_indexUp.For(dotted ?? s), s, depth, true, calm, dotted);
        }

        private static string TryList(List<Template> list, string text, int depth, bool upper, bool calm = false, string dotted = null, string open = null)
        {
            foreach (var tpl in list)
            {
                bool cut = dotted != null && tpl.Pointed;
                string t = TryOne(tpl, cut ? dotted : text, depth, upper, calm) ?? (open == null ? null : TryOne(tpl, cut ? open + "." : open, depth, upper, calm));
                if (t == null || cut && !t.EndsWith(_speech.Stop, StringComparison.Ordinal)) continue;
                if (cut) t = t.Substring(0, t.Length - 1);
                return upper ? t.ToUpperInvariant() : t;
            }
            return null;
        }

        private static string TryOne(Template tpl, string s, int depth, bool upper, bool calm)
            => s.IndexOf(upper ? tpl.AnchorUp : tpl.Anchor, StringComparison.Ordinal) < 0 ? null
                : Filled(tpl, (upper ? tpl.Upper : tpl.Pattern).Match(s), depth, calm) ?? (upper || tpl.Holes < 2 ? null : Filled(tpl, tpl.Longest.Match(s), depth, calm));

        private static readonly Regex CountedRx = new Regex(@"^[^:]+ : \d+$", RegexOptions.Compiled);

        private static string Filled(Template tpl, Match m, int depth, bool calm)
        {
            if (!m.Success) return null;
            var values = new string[tpl.Holes];
            for (int i = 0; i < tpl.Holes; i++)
            {
                string v = m.Groups[i + 1].Value;
                // un modèle presque vide (« Combat n° {0} ») n'avale pas toute une phrase, ni « Le {0} » toute une liste
                if (calm && v.IndexOf(". ", StringComparison.Ordinal) >= 0 || !tpl.Lines && v.IndexOf('\n') >= 0 || Overflows(v) || v == "Le" || v == "La" || v == "Les") return null;
                if (tpl.Fixed < 12 && (v.IndexOf(" : ", StringComparison.Ordinal) >= 0 || v.IndexOf(" — ", StringComparison.Ordinal) >= 0 || v.IndexOf(". ", StringComparison.Ordinal) >= 0 || v.IndexOf("  ·  ", StringComparison.Ordinal) >= 0)) return null;
                if (tpl.Fixed < 5 && v.IndexOf(", ", StringComparison.Ordinal) >= 0 && !Exact.ContainsKey(v)) return null;
                if (m.Groups[i + 1].Index == 0 && CountedRx.IsMatch(v)) return null;   // « Le Serpent : 112 PV laissés aux anges » se coupe aux deux-points, pas après le nombre
                // « LE DÉPART (TRAVERSÉE) » : la parenthèse d'abord, sinon l'article passe avant le nom
                if (tpl.Fixed < 4 && (v.IndexOf(" · ", StringComparison.Ordinal) >= 0 || "…!?".IndexOf(v[v.Length - 1]) >= 0 || v[v.Length - 1] == ')' && v.IndexOf(" (", StringComparison.Ordinal) > 0)) return null;
                values[i] = HasLetters(v) ? Translate(v, depth + 1) ?? (Contract(v) is string c ? Translate(c, depth + 1) : null) : v;
                if (values[i] != null) continue;
                // « LOÏC (TOI) » : la parenthèse suffit ; « sur Loïc », mais pas « Le Seuil », un titre inconnu
                if (!NameLike(v) || tpl.Fixed <= 3 && tpl.Holes == 1 && tpl.Anchor.IndexOf('(') < 0 && (_loose || tpl.Anchor.Length > 0 && (tpl.Anchor[0] == 'L' || tpl.Anchor[0] == 'l'))) return null;
                values[i] = v;
            }
            string r = Fill(tpl.Target, values);
            // « Encore un sabotage. » → « One sabotage left. » : le trou passé en tête prend la majuscule de la phrase.
            if (tpl.Target[0] == '{' && r.Length > 0 && char.IsLower(r[0]) && char.IsUpper(m.Value[0]) && m.Groups[1].Index > 0 && Array.IndexOf(values, m.Groups[1].Value) < 0) r = Capital(r);
            return r;
        }

        /// « A », 2 pour « B » : un trou écrit entre guillemets ne va pas chercher la fin d'un autre.
        private static bool Overflows(string v)
        {
            int open = 0;
            foreach (char c in v)
                if (c == '«') open++;
                else if (c == '»' && --open < 0) return true;
            return false;
        }

        /// Les mots écrits en minuscules dans les phrases françaises ; « Loïc » ou « Salem », toujours avec leur majuscule, restent des noms.
        private static void Learn(string fr)
        {
            for (int i = 0; i < fr.Length; i++)
            {
                int from = i;
                while (i < fr.Length && char.IsLetter(fr[i])) i++;
                if (i - from > 1 && char.IsLower(fr[from])) FrenchWords.Add(fr.Substring(from, i - from));
            }
        }

        /// « Sinon », « pas 5 », « À 1 » : un mot des phrases du jeu, pas un nom de joueur.
        private static bool HasFrenchWord(string v)
        {
            for (int i = 0; i < v.Length; i++)
            {
                int from = i;
                while (i < v.Length && char.IsLetter(v[i])) i++;
                if (i - from > 1 && FrenchWords.Contains(v.Substring(from, i - from).ToLowerInvariant()) || i - from == 1 && (v[from] == 'à' || v[from] == 'À')) return true;
            }
            return false;
        }

        /// Un nom de joueur (14 signes au plus) reste tel quel ; un morceau de phrase inconnu fait chercher un autre modèle.
        private static bool NameLike(string v)
        {
            if (v.Length > 16 || !_loose && HasFrenchWord(v)) return false;
            if (char.IsLower(v[0]) && (v.IndexOf(' ') >= 0 || v.IndexOf('\'') >= 0)) return false;
            for (int i = 0; i < v.Length; i++)
            {
                char c = v[i];
                if (c == '.' && i < v.Length - 1 || c == ':' || c == ',' || c == '«' || c == '»' || c == '(' || c == ')' || c == '<') return false;
                if (c == ' ' && i + 1 < v.Length && char.IsLower(v[i + 1])) return false;
            }
            return true;
        }

        /// <summary>Dernier recours : on remplace les morceaux connus, du plus long au plus court, et on note le texte.</summary>
        private static string Fallback(string s)
        {
            if (Array.IndexOf(Names, s) >= 0) return s;
            // un nom de joueur au-dessus d'une phrase connue : la phrase est traduite, le nom reste
            if (s.IndexOf('\n') >= 0) return string.Join("\n", s.Split('\n').Select(l => HasLetters(l) ? Translate(l, 1) ?? Fallback(l) : l));
            // une phrase inconnue parmi d'autres : les autres sont traduites
            var parts = SplitSentences(s);
            if (parts.Count > 1) return string.Concat(parts.Select(p => HasLetters(p) ? Translate(p, 1) ?? Fallback(p) : p));
            if (Missing.Count < 5000) Missing.Add(s);
            if (Pieces.Count == 0) return s;
            if (_sortedPieces == null)
            {
                _sortedPieces = new List<KeyValuePair<string, string>>(Pieces);
                _sortedPieces.Sort((a, b) => b.Key.Length.CompareTo(a.Key.Length));
            }
            string r = s;
            foreach (var p in _sortedPieces)
                if (r.IndexOf(p.Key, StringComparison.Ordinal) >= 0) r = r.Replace(p.Key, p.Value);
            return r;
        }

        private static List<KeyValuePair<string, string>> _sortedPieces;
    }
}
