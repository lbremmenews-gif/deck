using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;

namespace Deck.Sim
{
    /// La variété des événements d'une partie à l'autre : `dotnet run -c Release --project Prototype/Sim -- evenements 40 10`
    /// (40 tables qui jouent chacune 10 parties de suite, robots, vrais combats).
    /// MEMOIRE=30 : l'hôte retient les 30 derniers événements vus (0 : aucune mémoire, comme avant le 19 décembre).
    /// Un événement sur deux se joue (Loïc, 25 décembre) : « à choix » compte à part ceux qui se votent, pour voir qu'ils restent nombreux et variés.
    /// MYSTERES=25 : la part des cases « mystère » sur les étages, en % ; LONGUE_VUE=6 : un mystère sur 6 est la Longue-Vue ; TRESOR=2.
    public static class EvenementsSim
    {
        public static int Go(string[] args)
        {
            int tables = args.Length > 0 ? int.Parse(args[0]) : 40, serie = args.Length > 1 ? int.Parse(args[1]) : 10;
            int memory = int.TryParse(Environment.GetEnvironmentVariable("MEMOIRE"), out int m) ? m : ArcanaGame.EventMemory;
            if (int.TryParse(Environment.GetEnvironmentVariable("LONGUE_VUE"), out int lv)) ArcanaGame.LongueVueOdds = lv;
            // PEAGE=4 : un combat sur 4 propose le Péage ; PEAGE_ETAGE=1 : un Péage par étage au plus (0 : sans plafond)
            if (int.TryParse(Environment.GetEnvironmentVariable("PEAGE"), out int pg)) ArcanaGame.TollOdds = pg;
            if (int.TryParse(Environment.GetEnvironmentVariable("PEAGE_ETAGE"), out int pe)) ArcanaGame.TollPerFloor = pe;
            // BOITE=2 : tant qu'elle n'est pas sortie, un mystère à choix sur 2 est la Boîte de Schrödinger (0 : jamais) ; BOITE_PAS=6 : dans les 6 premiers pas d'un étage
            if (int.TryParse(Environment.GetEnvironmentVariable("BOITE"), out int bo)) ArcanaGame.CatsOdds = bo;
            if (int.TryParse(Environment.GetEnvironmentVariable("BOITE_PAS"), out int bp)) ArcanaGame.CatsSteps = bp;
            string[] classes = { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent };
            var moments = new SortedDictionary<string, int>(StringComparer.Ordinal); var ordinary = new Dictionary<string, int>();
            int games = 0, won = 0, ordCount = 0, redites1 = 0, redites3 = 0, gamesNoOrd = 0, ordTotal = 0, played = 0, chosen = 0, votes = 0, votes3 = 0, cats = 0; long steps = 0, fights = 0, catFights = 0;
            var distinctAfter = new long[serie]; var votesAfter = new long[serie];
            bool Voted(string id) => !id.StartsWith("mini_") && id != ArcanaGame.BackroomsId && id != ArcanaGame.CatsMemory;
            for (int t = 0; t < tables; t++)
            {
                var recent = new List<string>(); var past = new List<List<string>>(); var all = new HashSet<string>();
                for (int n = 0; n < serie; n++)
                {
                    ulong seed = (ulong)(5000 + t * 100 + n);
                    FlowOptions opt = FlowOptions.GrandMap();
                    if (int.TryParse(Environment.GetEnvironmentVariable("MYSTERES"), out int pct)) opt.Map.FloorEventPercent = pct;
                    if (int.TryParse(Environment.GetEnvironmentVariable("COMBATS"), out int cpct)) opt.Map.FloorCombatPercent = cpct;
                    if (int.TryParse(Environment.GetEnvironmentVariable("TRESOR"), out int tres)) opt.Map.TresorOdds = tres;
                    opt.RecentEvents = new List<string>(recent);
                    ArcanaCatalog cat = ArcanaContent.Build(); ArcanaSim.Env(cat);
                    ordTotal = cat.Events.Count;
                    var g = new ArcanaGame(cat, seed, opt);
                    for (int i = 0; i < 4; i++) g.AddPlayer(classes[i]);
                    g.Start(); g.AutoBags();
                    var rng = new Rng(seed * 7919 + 1);
                    int guard = 0; FlowPhase last = FlowPhase.Over; string lastKey = null; bool inFight = false;
                    while (g.Phase != FlowPhase.Over && guard++ < 60000)
                    {
                        for (int seat = 0; seat < 4 && g.Phase != FlowPhase.Over; seat++)
                        {
                            if (!g.BotStep(seat, rng))
                            {
                                FlowIntent it = FlowBot.Act(g.ViewFor(seat), rng);
                                if (it != null)
                                {
                                    bool ok = g.Apply(it);
                                    if (!ok && g.Phase == FlowPhase.Combat) g.Apply(FlowIntent.Of(seat, it.Kind == IntentKind.BossPlay ? IntentKind.BossCommit : IntentKind.EndTurn));
                                    if (!ok && g.Phase == FlowPhase.Hotel) g.Apply(FlowIntent.Of(seat, IntentKind.HotelReady));
                                }
                            }
                            bool now = g.Phase == FlowPhase.Combat; if (now && !inFight) { fights++; if (g.Run.Cats.On) catFights++; } inFight = now;
                            // ce que la table croise hors combat : événements votés, lieux à vote, lieux à lire, épreuves
                            string key = null;
                            if (g.Phase == FlowPhase.Event) key = "événement : " + (g.EventId ?? "?");
                            else if (g.Phase == FlowPhase.Place) key = "lieu : " + g.ViewFor(0).grid.placeId;
                            else if (g.Phase == FlowPhase.MapInfo) key = "avis : " + g.ViewFor(0).grid.title;
                            else if (g.Phase == FlowPhase.Trial) key = "épreuve";
                            if (key != null && (g.Phase != last || key != lastKey)) moments[key] = moments.TryGetValue(key, out int c0) ? c0 + 1 : 1;
                            last = g.Phase; lastKey = key;
                        }
                    }
                    games++; cats += g.CatsSeen; if (g.Run.Outcome == RunOutcome.Table) won++; played += g.EventsPlayed; chosen += g.EventsChosen;
                    if (g.Grid != null) steps += g.Grid.TotalSteps;
                    List<string> shown = g.EventsShown.ToList();
                    ordCount += shown.Count; if (shown.Count == 0) gamesNoOrd++;
                    foreach (string id in shown) ordinary[id] = ordinary.TryGetValue(id, out int c1) ? c1 + 1 : 1;
                    // redites : un événement de cette partie déjà vu à la partie d'avant, ou dans les trois d'avant
                    if (past.Count > 0) redites1 += shown.Count(past[past.Count - 1].Contains);
                    redites3 += shown.Count(id => past.Skip(Math.Max(0, past.Count - 3)).Any(p => p.Contains(id)));
                    votes += shown.Count(Voted); votes3 += shown.Count(id => Voted(id) && past.Skip(Math.Max(0, past.Count - 3)).Any(p => p.Contains(id)));
                    past.Add(shown); foreach (string id in shown) all.Add(id);
                    distinctAfter[n] += all.Count; votesAfter[n] += all.Count(Voted);
                    recent = ArcanaGame.Remember(recent, shown, memory);
                }
            }
            Console.WriteLine("Variété des événements : " + tables + " tables × " + serie + " parties de suite, mémoire de l'hôte " + memory + " événements");
            Console.WriteLine("  la table gagne              : " + (100 * won / games) + " % ; pas par partie " + (steps / (double)games).ToString("0.0") + " ; combats par partie " + (fights / (double)games).ToString("0.0"));
            Console.WriteLine("  événements ordinaires       : " + (ordCount / (double)games).ToString("0.00") + " par partie (parties sans aucun : " + (100 * gamesNoOrd / games) + " %), sur " + ordinary.Count + " différents sortis (" + ordTotal + " au catalogue)");
            Console.WriteLine("  redites                     : " + (100.0 * redites1 / Math.Max(1, ordCount)).ToString("0.0") + " % déjà vus à la partie d'avant, " + (100.0 * redites3 / Math.Max(1, ordCount)).ToString("0.0") + " % dans les trois d'avant");
            Console.WriteLine("  événements différents vus   : " + string.Join(", ", Enumerable.Range(0, serie).Select(i => "après " + (i + 1) + " : " + (distinctAfter[i] / (double)tables).ToString("0.0"))));
            Console.WriteLine("  joués et à choix            : " + (played / (double)games).ToString("0.00") + " joués et " + (chosen / (double)games).ToString("0.00") + " à choix ou à lire par partie (" + 100 * played / Math.Max(1, played + chosen) + " % joués)");
            Console.WriteLine("  dont récits votés           : " + (votes / (double)games).ToString("0.00") + " par partie, sur " + ordinary.Keys.Count(Voted) + " différents sortis ; " + (100.0 * votes3 / Math.Max(1, votes)).ToString("0.0") + " % déjà vus dans les trois parties d'avant ; différents vus : " + string.Join(", ", Enumerable.Range(0, serie).Select(i => "après " + (i + 1) + " : " + (votesAfter[i] / (double)tables).ToString("0.0"))));
            Console.WriteLine("  la Boîte de Schrödinger     : dans " + (100 * cats / games) + " % des parties, " + (catFights / (double)Math.Max(1, cats)).ToString("0.0") + " combats avec des chats");
            Console.WriteLine("  hors combat, par partie :");
            foreach (var kv in moments.OrderByDescending(x => x.Value).Where(x => !x.Key.StartsWith("événement : ") || !ordinary.ContainsKey(x.Key.Substring(12))))
                Console.WriteLine("    " + kv.Key.PadRight(44) + (kv.Value / (double)games).ToString("0.00"));
            Console.WriteLine("  le plus sorti des ordinaires : " + string.Join(", ", ordinary.OrderByDescending(x => x.Value).Take(5).Select(x => x.Key + " " + (100 * x.Value / games) + " %"))
                + " ; le moins : " + string.Join(", ", ordinary.OrderBy(x => x.Value).Take(5).Select(x => x.Key + " " + (100 * x.Value / games) + " %")) + " (part des parties)");
            return 0;
        }
    }
}
