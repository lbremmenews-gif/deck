using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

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
        public const string English = "en";

        private static string _lang = French;
        private static readonly Dictionary<string, string> Exact = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, string> Folded = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<string, List<Template>> Buckets = new Dictionary<string, List<Template>>(StringComparer.Ordinal);
        private static readonly List<Template> Loose = new List<Template>();
        private static readonly List<KeyValuePair<string, string>> Pieces = new List<KeyValuePair<string, string>>();
        private static readonly Dictionary<string, string> Cache = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly object Gate = new object();

        /// <summary>Textes affichés en anglais sans traduction trouvée (pour compléter la table).</summary>
        public static readonly HashSet<string> Missing = new HashSet<string>(StringComparer.Ordinal);

        /// <summary>Change à chaque changement de langue ou de table : les écrans s'en servent pour se réafficher.</summary>
        public static int Version { get; private set; }

        public static string Lang => _lang;
        public static bool IsFrench => _lang == French;
        public static int Count => Exact.Count + Loose.Count + CountBuckets();

        private sealed class Template
        {
            public Regex Pattern;
            public string Target;
            public int Holes;
        }

        public static void SetLanguage(string lang)
        {
            lang = string.IsNullOrEmpty(lang) ? French : lang.ToLowerInvariant();
            if (lang != French && lang != English) lang = French;
            lock (Gate)
            {
                if (_lang == lang) return;
                _lang = lang;
                Cache.Clear();
                Version++;
            }
        }

        /// <summary>Charge (ou complète) la table de traduction de la langue étrangère.</summary>
        public static void Load(string table)
        {
            if (string.IsNullOrEmpty(table)) return;
            lock (Gate)
            {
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
                }
                Cache.Clear();
                Version++;
            }
        }

        public static void Clear()
        {
            lock (Gate)
            {
                Exact.Clear(); Folded.Clear(); Buckets.Clear(); Loose.Clear(); Pieces.Clear(); Cache.Clear(); Missing.Clear();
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

        private static void Add(string fr, string en)
        {
            if (!HoleRx.IsMatch(fr))
            {
                Exact[fr] = en;
                string f = Fold(fr);
                if (f.Length > 0 && !Folded.ContainsKey(f)) Folded[f] = en;
                string t = fr.Trim();
                if (t.Length >= 4 && t.Length <= 60 && (fr.StartsWith(" ") || fr.EndsWith(" ") || t.IndexOf(' ') > 0))
                    Pieces.Add(new KeyValuePair<string, string>(fr, en));
                return;
            }
            // Modèle : les {n} deviennent des captures ; le texte fixe doit correspondre mot pour mot.
            var rx = new StringBuilder("^");
            int last = 0, holes = 0;
            if (!HasLetters(HoleRx.Replace(fr, ""))) return; // « {0} » seul : rien à traduire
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
            var tpl = new Template { Pattern = new Regex(rx.ToString(), RegexOptions.Singleline), Target = target, Holes = holes };
            string prefix = fr.Substring(0, HoleRx.Match(fr).Index);
            if (prefix.Length >= 3) Bucket(prefix.Substring(0, 3)).Add(tpl);
            else Loose.Add(tpl);
        }

        private static List<Template> Bucket(string key)
        {
            if (!Buckets.TryGetValue(key, out var list)) { list = new List<Template>(); Buckets[key] = list; }
            return list;
        }

        private static int CountBuckets()
        {
            int n = 0;
            foreach (var b in Buckets.Values) n += b.Count;
            return n;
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
            if (_lang == French || string.IsNullOrEmpty(s) || !HasLetters(s)) return s;
            lock (Gate)
            {
                if (Cache.TryGetValue(s, out string hit)) return hit;
                string r = Translate(s, 0) ?? Fallback(s);
                if (Cache.Count > 20000) Cache.Clear();
                Cache[s] = r;
                return r;
            }
        }

        /// <summary>Traduction stricte : null si rien ne correspond (sert aux essais).</summary>
        public static string TryT(string s)
        {
            lock (Gate) return Translate(s, 0);
        }

        private static string Translate(string s, int depth)
        {
            if (string.IsNullOrEmpty(s) || !HasLetters(s)) return s;
            if (depth > 6) return null;
            if (Exact.TryGetValue(s, out string en)) return en;

            // Espaces autour : on les garde.
            string trimmed = s.Trim();
            if (trimmed.Length != s.Length && trimmed.Length > 0)
            {
                string inner = Translate(trimmed, depth + 1);
                if (inner != null)
                {
                    int lead = s.IndexOf(trimmed, StringComparison.Ordinal);
                    return s.Substring(0, lead) + inner + s.Substring(lead + trimmed.Length);
                }
                return null;
            }

            // Majuscules (« QUITTER ») : on cherche sans tenir compte de la casse et on remet en majuscules.
            if (Folded.TryGetValue(Fold(s), out en))
                return IsUpper(s) ? en.ToUpperInvariant() : en;

            string viaTemplate = MatchTemplate(s, depth);
            if (viaTemplate != null) return viaTemplate;

            // Plusieurs lignes : chacune à part.
            if (s.IndexOf('\n') >= 0) return Join(s.Split('\n'), "\n", depth);

            // Balises de mise en forme (<b>, <size=…>, <color=…>) : on traduit le texte entre elles.
            if (s.IndexOf('<') >= 0 && s.IndexOf('>') > s.IndexOf('<'))
            {
                string tagged = BetweenTags(s, depth);
                if (tagged != null) return tagged;
            }

            // Séparateurs courants entre deux morceaux.
            foreach (string sep in Seps)
            {
                int at = s.IndexOf(sep, StringComparison.Ordinal);
                if (at > 0 && at + sep.Length < s.Length)
                {
                    string a = Translate(s.Substring(0, at), depth + 1);
                    string b = a == null ? null : Translate(s.Substring(at + sep.Length), depth + 1);
                    if (a != null && b != null) return a + sep + b;
                }
            }

            // Phrases : chacune à part.
            var sentences = SplitSentences(s);
            if (sentences.Count > 1) return Join(sentences.ToArray(), "", depth);

            // Un nombre seul dans le texte : on essaie le texte avec « {0} ».
            return null;
        }

        private static readonly string[] Seps = { " — ", " · ", " : ", " • ", " | ", " / ", ", " };

        private static string Join(string[] parts, string sep, int depth)
        {
            var b = new StringBuilder();
            bool ok = true;
            for (int i = 0; i < parts.Length; i++)
            {
                if (i > 0) b.Append(sep);
                string t = Translate(parts[i], depth + 1);
                if (t == null) { ok = false; t = parts[i]; }
                b.Append(t);
            }
            return ok ? b.ToString() : null;
        }

        private static List<string> SplitSentences(string s)
        {
            var list = new List<string>();
            int start = 0;
            for (int i = 0; i < s.Length - 1; i++)
            {
                char c = s[i];
                if ((c == '.' || c == '!' || c == '?' || c == '…') && s[i + 1] == ' ')
                {
                    list.Add(s.Substring(start, i + 2 - start));
                    start = i + 2;
                }
            }
            if (start < s.Length) list.Add(s.Substring(start));
            return list;
        }

        private static readonly Regex TagRx = new Regex(@"<[^<>]+>", RegexOptions.Compiled);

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

        private static string MatchTemplate(string s, int depth)
        {
            if (s.Length >= 3 && Buckets.TryGetValue(s.Substring(0, 3), out var list))
            {
                string r = TryList(list, s, depth);
                if (r != null) return r;
            }
            return TryList(Loose, s, depth);
        }

        private static string TryList(List<Template> list, string s, int depth)
        {
            foreach (var tpl in list)
            {
                Match m = tpl.Pattern.Match(s);
                if (!m.Success) continue;
                var values = new string[tpl.Holes];
                for (int i = 0; i < tpl.Holes; i++)
                {
                    string v = m.Groups[i + 1].Value;
                    values[i] = HasLetters(v) ? (Translate(v, depth + 1) ?? v) : v;
                }
                return NumHoleRx.Replace(tpl.Target, x =>
                {
                    int n = int.Parse(x.Groups[1].Value);
                    return n < values.Length ? values[n] : x.Value;
                });
            }
            return null;
        }

        /// <summary>Dernier recours : on remplace les morceaux connus, du plus long au plus court, et on note le texte.</summary>
        private static string Fallback(string s)
        {
            if (Missing.Count < 5000) Missing.Add(s);
            if (Pieces.Count == 0) return s;
            if (_sortedPieces == null || _sortedPieces.Count != Pieces.Count)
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
