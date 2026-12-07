using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules.Arcana;

namespace Deck.Sim
{
    public static class ArcanaSim
    {
        private static readonly string[] All = { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent };
        public static readonly string[] Chapter = { "marge", "choeur", "soupcon", "pendu", "CAMP", "lune" };

        public sealed class Stat
        {
            public int Games, Wins;
            public double Rounds, HpLeft, Arcanes, Reactions, Downs;
            public readonly double[] Dmg = new double[4];
            public override string ToString() =>
                string.Format("victoires {0,5:0.0} % | tours {1,4:0.0} | PV restants {2,3:0} % | Grands Arcanes {3:0.00} | réactions {4,4:0.0} | héros à terre {5:0.00}",
                    100.0 * Wins / Games, Rounds / Games, 100 * HpLeft / Games, Arcanes / Games, Reactions / Games, Downs / Games);
        }

        public static ArcanaCombat Fight(ArcanaCatalog cat, string encounter, List<HeroLoadout> team, ulong seed, Func<int, BotStyle> style, int traitor = -1)
        {
            var c = new ArcanaCombat(cat, seed) { TraitorPlayer = traitor };
            foreach (HeroLoadout l in team) c.AddHero(l);
            c.Start(encounter);
            ArcanaBot.PlayCombat(c, style);
            return c;
        }

        public static List<HeroLoadout> Team(ArcanaCatalog cat, int players, ulong seed)
        {
            var classes = All.ToList();
            if (players < 4) new Deck.Rules.Rng(seed * 7919).Shuffle(classes);
            return classes.Take(players).Select((cls, i) => HeroLoadout.Starter(cat, i, cls)).ToList();
        }

        public static Stat Encounter(ArcanaCatalog cat, string encounter, int players, int games, Func<int, BotStyle> style, int traitor = -1)
        {
            var st = new Stat();
            for (ulong seed = 1; seed <= (ulong)games; seed++)
            {
                ArcanaCombat c = Fight(cat, encounter, Team(cat, players, seed), seed, style, traitor);
                Add(st, c);
            }
            return st;
        }

        private static void Add(Stat st, ArcanaCombat c)
        {
            st.Games++;
            if (c.Phase == APhase.Victory) st.Wins++;
            st.Rounds += c.Round;
            st.HpLeft += (double)c.Heroes.Sum(h => h.Hp) / c.Heroes.Sum(h => h.MaxHp);
            st.Arcanes += c.GrandArcanes;
            st.Reactions += c.Reactions;
            st.Downs += c.Heroes.Count(h => !h.Alive);
            double total = Math.Max(1, c.Heroes.Sum(h => h.DamageDealt));
            foreach (HeroUnit h in c.Heroes) st.Dmg[Array.IndexOf(All, h.Class.Id)] += h.DamageDealt / total;
        }

        public sealed class RunStat
        {
            public int Games, Wins;
            public double Rounds, Arcanes, Grafts;
            public readonly int[] DiedAt = new int[Chapter.Length];
            public readonly double[] HpAfter = new double[Chapter.Length];
            public readonly int[] Reached = new int[Chapter.Length];
        }

        public static RunStat Runs(ArcanaCatalog cat, int players, int games, Func<int, BotStyle> style, int traitor = -1, bool loot = true)
        {
            var rs = new RunStat();
            for (ulong seed = 1; seed <= (ulong)games; seed++)
            {
                var rng = new Deck.Rules.Rng(seed * 104729);
                List<HeroLoadout> team = Team(cat, players, seed);
                int t = traitor == -2 ? rng.Next(players) : traitor;
                bool alive = true;
                rs.Games++;
                for (int i = 0; i < Chapter.Length && alive; i++)
                {
                    if (Chapter[i] == "CAMP")
                    {
                        foreach (HeroLoadout l in team) l.Hp = Math.Min(l.MaxHp, l.Hp + l.MaxHp * 30 / 100);
                        rs.Reached[i]++;
                        rs.HpAfter[i] += (double)team.Sum(l => l.Hp) / team.Sum(l => l.MaxHp);
                        continue;
                    }
                    Func<int, BotStyle> st = p => p == t ? BotStyle.Traitre : style(p);
                    ArcanaCombat c = Fight(cat, Chapter[i], team, seed * 31 + (ulong)i, st, t);
                    rs.Rounds += c.Round;
                    rs.Arcanes += c.GrandArcanes;
                    rs.Reached[i]++;
                    if (c.Phase != APhase.Victory) { alive = false; rs.DiedAt[i]++; break; }
                    team = c.Loadouts();
                    foreach (HeroLoadout l in team)
                    {
                        HeroUnit h = c.HeroOf(l.PlayerId);
                        if (!h.Alive) l.Hp = l.MaxHp / 4;
                        if (loot && i < 3)
                        {
                            HeroClass cls = cat.Classes[l.ClassId];
                            string card = cls.Loot[rng.Next(cls.Loot.Count)];
                            if (l.Slots.All(s => s.CardId != card) && rng.Next(100) < 50)
                            {
                                int slot = 1 + rng.Next(2);
                                l.Slots[slot] = new SlotLoadout { CardId = card };
                            }
                        }
                    }
                    rs.HpAfter[i] += (double)team.Sum(l => l.Hp) / team.Sum(l => l.MaxHp);
                }
                if (alive) rs.Wins++;
                rs.Grafts += team.Sum(l => l.Slots.Sum(s => s.Grafts.Count));
            }
            return rs;
        }

        public static void Go(string[] args)
        {
            ArcanaCatalog cat = ArcanaContent.Build();
            string env(string k) => Environment.GetEnvironmentVariable(k);
            if (env("HP") != null) cat.Balance.FoeHpPercent = int.Parse(env("HP"));
            if (env("DMG") != null) cat.Balance.FoeDamagePercent = int.Parse(env("DMG"));
            if (env("GA") != null) cat.Balance.GrandArcanePerStack = int.Parse(env("GA"));
            if (env("PH") != null) cat.Balance.HpByPlayers = env("PH").Split(',').Select(int.Parse).ToArray();
            if (env("PD") != null) cat.Balance.DamageByPlayers = env("PD").Split(',').Select(int.Parse).ToArray();
            int games = args.Length > 1 ? int.Parse(args[1]) : 2000;
            string mode = args.Length > 0 ? args[0] : "tout";

            if (mode == "json")
            {
                var opt = new System.Text.Json.JsonSerializerOptions { IncludeFields = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
                opt.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
                Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new { cards = cat.Cards, grafts = cat.Grafts, foes = cat.Foes, classes = cat.Classes, encounters = cat.Encounters, balance = cat.Balance }, opt));
                return;
            }
            if (mode == "exemple")
            {
                ArcanaCombat c = Fight(cat, args.Length > 2 ? args[2] : "marge", Team(cat, 4, 1), (ulong)games, _ => BotStyle.Coordonne);
                foreach (ArcanaEvent e in c.VisibleTo(c.Log, 0)) Console.WriteLine(e);
                return;
            }

            Console.WriteLine("=== Combats isolés, 4 joueurs coordonnés (" + games + " combats) ===");
            foreach (string enc in cat.Encounters.Keys)
            {
                Stat s = Encounter(cat, enc, 4, games, _ => BotStyle.Coordonne);
                Console.WriteLine(enc.PadRight(8) + s);
            }
            Stat share = Encounter(cat, "lune", 4, games, _ => BotStyle.Coordonne);
            Console.WriteLine("Part des dégâts directs (boss) : " + string.Join(", ", All.Select((a, i) => a + " " + (100 * share.Dmg[i] / share.Games).ToString("0") + " %")));

            Console.WriteLine("\n=== La coordination paie-t-elle ? (boss La Lune) ===");
            Console.WriteLine("coordonnés  " + Encounter(cat, "lune", 4, games, _ => BotStyle.Coordonne));
            Console.WriteLine("chacun pour soi " + Encounter(cat, "lune", 4, games, _ => BotStyle.Solo));

            Console.WriteLine("\n=== Chapitre complet (3 combats, élite, camp, boss) ===");
            for (int p = 4; p >= 1; p--) Print("coordonnés, " + p + " joueur(s)", Runs(cat, p, games, _ => BotStyle.Coordonne));
            Print("chacun pour soi, 4 joueurs", Runs(cat, 4, games, _ => BotStyle.Solo));
            Print("3 alliés + 1 traître (hasard)", Runs(cat, 4, games, _ => BotStyle.Coordonne, -2));
            for (int t = 0; t < 4; t++) Print("  traître = " + All[t], Runs(cat, 4, games, _ => BotStyle.Coordonne, t));
        }

        private static void Print(string label, RunStat r)
        {
            Console.WriteLine(label.PadRight(32) + string.Format("victoires {0,5:0.0} % | tours {1,4:0.0} | Grands Arcanes {2:0.0} | greffes {3:0.0} | morts par étape [{4}] | PV après [{5}]",
                100.0 * r.Wins / r.Games, r.Rounds / r.Games, r.Arcanes / r.Games, r.Grafts / r.Games,
                string.Join(" ", r.DiedAt.Select(d => (100.0 * d / r.Games).ToString("0"))),
                string.Join(" ", r.HpAfter.Select((h, i) => r.Reached[i] == 0 ? "-" : (100 * h / Math.Max(1, r.Reached[i] - r.DiedAt[i])).ToString("0")))));
        }
    }
}
