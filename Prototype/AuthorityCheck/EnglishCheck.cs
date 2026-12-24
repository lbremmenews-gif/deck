using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Deck.Authority;
using Deck.Rules;
using Deck.Rules.Flow;

namespace Deck.AuthorityCheck
{
    /// « anglais N [manquants.txt] [première graine] [paires.txt] » ou « langue es N … » (es, it, de, ru, zh) : N parties de robots, et tout texte qu'un écran recevrait est cherché dans la table de la langue.
    /// Écrit ceux qui n'ont pas de traduction (un par ligne, avec le champ d'où il vient) ; à compléter dans Resources/Loc.
    public static class EnglishCheck
    {
        /// Champs qui portent un identifiant, jamais un texte à lire.
        private static readonly Regex Ids = new Regex("(^|\\.)(id|key|kind|classId|className|foeId|encounterId|theme|decor|slot|type|art|icon|sound|music|code|seed|phase|version|tag|winner|playerName|scene|picto|rarity|anim|vfx|glyph|hit|style|cardClass|scene)$|Id$|Ids$|Key$|Kind$", RegexOptions.IgnoreCase);

        private static readonly Dictionary<string, string> Seen = new Dictionary<string, string>(StringComparer.Ordinal);
        private static readonly Dictionary<Type, FieldInfo[]> Fields = new Dictionary<Type, FieldInfo[]>();

        public static int Go(int games, string output, int from = 0, string pairs = null, string lang = Loc.English)
        {
            string file = "Unity/Assets/_Project/Resources/Loc/" + lang + ".txt", table = Path.Combine(AppContext.BaseDirectory, "../../../../../" + file);
            Loc.Load(File.ReadAllText(File.Exists(table) ? table : file), lang);
            ArcanaAuthority.CouncilScreens = true;
            ArcanaAuthority.CluesEnabled = true;
            string[][] tables = { new[] { "bouffon", "guerrier", "pretre", "mage" }, new[] { "poisson", "chien", "pretre", "mage" }, new[] { "poisson", "guerrier", "bouffon", "chien" } };
            for (int g = from; g < from + games; g++)
            {
                ArcanaAuthority.GrandMapMode = g % 4 != 3;
                var auth = ArcanaAuthority.NewGame((ulong)(g + 1), tables[g % tables.Length], null, true);
                auth.Start();
                for (int i = 0, idle = 0; i < 60000 && idle < 3 && auth.Game.Phase != FlowPhase.Over; i++)
                {
                    bool acted = false;
                    foreach (int p in auth.Players)
                    {
                        AuthorityUpdate u = auth.BotStep(p);
                        if (u == null) continue;
                        acted |= u.Ok;
                        if (u.Error != null) Note("erreur", u.Error);
                        foreach (var l in u.EventsFor.Values) Walk("ligne", l, 0);
                        Walk("vue", auth.ViewFor(p), 0);
                    }
                    idle = acted ? 0 : idle + 1;
                }
                foreach (int p in auth.Players) Walk("vue", auth.ViewFor(p), 0);
            }
            Walk("codex", ArcanaGame.CodexOf(), 0);

            var clock = System.Diagnostics.Stopwatch.StartNew();
            foreach (string s in Seen.Keys) Loc.TryT(s);
            Console.WriteLine("Traduire " + Seen.Count + " textes jamais vus : " + clock.ElapsedMilliseconds + " ms.");
            if (pairs != null) File.WriteAllLines(pairs, Seen.Select(kv => kv.Value + "\t" + Loc.Escape(kv.Key) + "\t" + Loc.Escape(Loc.TryT(kv.Key) ?? "??")));
            var missing = new List<string>();
            foreach (var kv in Seen)
                if (Loc.TryT(kv.Key) == null) missing.Add(kv.Value + "\t" + Loc.Escape(kv.Key));
            missing.Sort(StringComparer.Ordinal);
            if (output != null) File.WriteAllLines(output, missing);
            else foreach (string m in missing.Take(60)) Console.WriteLine(m);
            Console.WriteLine(games + " parties, " + Seen.Count + " textes différents, " + missing.Count + " sans traduction (" + lang + ").");
            return 0;
        }

        private static void Walk(string path, object o, int depth)
        {
            if (o == null || depth > 9) return;
            if (o is string s) { Note(path, s); return; }
            Type t = o.GetType();
            if (t.IsPrimitive || t.IsEnum) return;
            if (o is IDictionary d) { foreach (object v in d.Values) Walk(path, v, depth + 1); return; }
            if (o is IEnumerable e) { foreach (object v in e) Walk(path, v, depth + 1); return; }
            if (t.Namespace == null || !t.Namespace.StartsWith("Deck", StringComparison.Ordinal)) return;
            if (!Fields.TryGetValue(t, out FieldInfo[] fs)) Fields[t] = fs = t.GetFields(BindingFlags.Public | BindingFlags.Instance);
            foreach (FieldInfo f in fs) if (!Ids.IsMatch(f.Name)) Walk(t.Name + "." + f.Name, f.GetValue(o), depth + 1);
        }

        private static readonly Regex Code = new Regex("^[a-z0-9_,:.]+$");   // « a_la_lune », « corde » : un nom de dessin
        private static readonly Regex Digits = new Regex("\\d+");
        private static readonly HashSet<string> Shapes = new HashSet<string>(StringComparer.Ordinal);

        private static void Note(string path, string s)
        {
            if (s.Length < 2 || !s.Any(char.IsLetter) || Code.IsMatch(s)) return;
            if (Shapes.Add(Digits.Replace(s, "#"))) Seen[s] = path;
        }
    }
}
