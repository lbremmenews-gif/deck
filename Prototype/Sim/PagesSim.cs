using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;

namespace Deck.Sim
{
    /// Les Pages du Livre (20 décembre) : ce que chaque nouveauté pèse dans une partie de robots.
    /// `dotnet run -c Release --project Prototype/Sim -- pages 800` ; PAGES=12 (défaut), ANGES_COUPS=100, SEEDOFF, HEROS=crapaud,rat,poisson,chien.
    /// Pour chaque carte, relique ou événement : dans combien de parties il finit chez la table (ou sort), et la part de ces parties que la table gagne,
    /// à comparer à la même mesure pour le jeu de base (une chose prise tard va avec une partie longue, donc gagnée plus souvent : on compare à la moyenne).
    public static class PagesSim
    {
        public static int Go(string[] args)
        {
            // `pages liste` : les douze pages telles que l'écran les montrera (JSON : titre, ligne, cartes avec leur texte et leur amélioration…)
            if (args.Length > 0 && args[0] == "liste")
            {
                var js = new System.Text.Json.JsonSerializerOptions { IncludeFields = true, WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
                Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(ArcanaGame.PagesOf(), js));
                return 0;
            }
            int games = args.Length > 0 ? int.Parse(args[0]) : 400;
            int pages = int.TryParse(Environment.GetEnvironmentVariable("PAGES"), out int p) ? p : ArcanaPages.Count;
            int off = int.TryParse(Environment.GetEnvironmentVariable("SEEDOFF"), out int o) ? o : 0;
            string[] classes = (Environment.GetEnvironmentVariable("HEROS") ?? "crapaud,rat,hibou,serpent").Split(',');
            var have = new Dictionary<string, int[]>();   // id → { parties, gagnées }
            int won = 0; long relicSum = 0, upSum = 0, deckSum = 0, heroes = 0, steps = 0, fights = 0;
            for (int n = 0; n < games; n++)
            {
                ulong seed = (ulong)(9000 + n + off);
                ArcanaCatalog cat = ArcanaContent.Build();
                if (int.TryParse(Environment.GetEnvironmentVariable("ANGES_COUPS"), out int acp)) cat.Balance.FoeDamagePercent = acp;
                string pagesSans = Environment.GetEnvironmentVariable("PAGES_SANS");   // comme pour « cartejeu » : garder fermé un genre ou des objets
                if (pagesSans != null)
                {
                    var sans = new HashSet<string>(pagesSans.Split(','));
                    foreach (ArcanaCard cd in cat.Cards.Values) if (cd.Page > 0 && (sans.Contains("cartes") || sans.Contains(cd.Id))) cd.Page = 99;
                    foreach (Relic rl in cat.Relics.Values) if (rl.Page > 0 && (sans.Contains("reliques") || sans.Contains(rl.Id))) rl.Page = 99;
                    foreach (VoteEvent ve in cat.Events.Values) if (ve.Page > 0 && (sans.Contains("evenements") || sans.Contains(ve.Id))) ve.Page = 99;
                }
                FlowOptions opt = FlowOptions.GrandMap();
                opt.Pages = pages;
                var g = new ArcanaGame(cat, seed, opt);
                foreach (string c in classes) g.AddPlayer(c);
                g.Start(); g.AutoBags();
                var rng = new Rng(seed * 7919 + 1);
                int guard = 0;
                while (g.Phase != FlowPhase.Over && guard++ < 60000)
                    for (int seat = 0; seat < classes.Length && g.Phase != FlowPhase.Over; seat++)
                    {
                        if (g.BotStep(seat, rng)) continue;
                        FlowIntent it = FlowBot.Act(g.ViewFor(seat), rng);
                        if (it == null) continue;
                        bool ok = g.Apply(it);
                        if (!ok && g.Phase == FlowPhase.Combat) g.Apply(FlowIntent.Of(seat, it.Kind == IntentKind.BossPlay ? IntentKind.BossCommit : IntentKind.EndTurn));
                        if (!ok && g.Phase == FlowPhase.Hotel) g.Apply(FlowIntent.Of(seat, IntentKind.HotelReady));
                    }
                bool w = g.Run.Outcome == RunOutcome.Table;
                for (int i = 0; i < g.Run.Party.Count; i++)
                {
                    if (i == g.Run.Possessed) continue;
                    heroes++; relicSum += g.Run.Party[i].Relics.Count; upSum += g.Run.Party[i].Deck.Count(c => c.Up); deckSum += g.Run.Party[i].Deck.Count;
                }
                steps += g.Run.Walked;
                if (w) won++;
                var seen = new HashSet<string>();
                for (int i = 0; i < g.Run.Party.Count; i++)
                {
                    if (i == g.Run.Possessed) continue;
                    foreach (CardInst c in g.Run.Party[i].Deck) if (c.Def.Rarity != Rarity.Depart) seen.Add("carte:" + c.Def.Id);
                    foreach (string r in g.Run.Party[i].Relics) seen.Add("relique:" + r);
                }
                foreach (string e in g.EventsShown) seen.Add("evenement:" + e);
                foreach (string id in seen)
                {
                    if (!have.TryGetValue(id, out int[] a)) have[id] = a = new int[2];
                    a[0]++; if (w) a[1]++;
                }
            }
            Console.WriteLine("Pages ouvertes : " + pages + ", " + games + " parties, la table gagne " + (won * 100.0 / games).ToString("0.0") + " %");
            Console.WriteLine("  à la fin, par héros de la table : " + (relicSum * 1.0 / heroes).ToString("0.00") + " reliques, " + (deckSum * 1.0 / heroes).ToString("0.0") + " cartes dont "
                + (upSum * 1.0 / heroes).ToString("0.0") + " améliorées ; " + (steps * 1.0 / games).ToString("0.0") + " pas par partie");
            ArcanaCatalog c0 = ArcanaContent.Build();
            int PageOf(string key)
            {
                string id = key.Substring(key.IndexOf(':') + 1);
                if (key.StartsWith("carte:")) return c0.Cards[id].Page;
                if (key.StartsWith("relique:")) return c0.Relics[id].Page;
                return c0.Events[id].Page;
            }
            foreach (string kind in new[] { "carte:", "relique:", "evenement:" })
            {
                var basis = have.Where(kv => kv.Key.StartsWith(kind) && PageOf(kv.Key) == 0 && kv.Value[0] >= 5).ToList();
                double bg = basis.Sum(kv => kv.Value[0]), bw = basis.Sum(kv => kv.Value[1]);
                double perGame = basis.Count == 0 ? 0 : bg / basis.Count;
                Console.WriteLine("\n" + kind.TrimEnd(':').ToUpperInvariant() + "S — jeu de base : " + basis.Count + " objets vus, " + perGame.ToString("0") + " parties chacun en moyenne, la table gagne "
                    + (bg == 0 ? "-" : (bw * 100 / bg).ToString("0.0")) + " % de ces parties");
                foreach (var kv in have.Where(kv => kv.Key.StartsWith(kind) && PageOf(kv.Key) > 0).OrderByDescending(kv => kv.Value[1] * 1.0 / Math.Max(1, kv.Value[0])))
                    Console.WriteLine("  page " + PageOf(kv.Key).ToString().PadLeft(2) + "  " + kv.Key.Substring(kind.Length).PadRight(20) + " " + kv.Value[0].ToString().PadLeft(4) + " parties, gagnées "
                        + (kv.Value[1] * 100.0 / kv.Value[0]).ToString("0.0").PadLeft(5) + " %");
                // les plus fortes du jeu de base, pour comparer
                foreach (var kv in basis.Where(kv => kv.Value[0] >= perGame / 2).OrderByDescending(kv => kv.Value[1] * 1.0 / kv.Value[0]).Take(5))
                    Console.WriteLine("   (base) " + kv.Key.Substring(kind.Length).PadRight(20) + " " + kv.Value[0].ToString().PadLeft(4) + " parties, gagnées " + (kv.Value[1] * 100.0 / kv.Value[0]).ToString("0.0").PadLeft(5) + " %");
            }
            return 0;
        }
    }
}
