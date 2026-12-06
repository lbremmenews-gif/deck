using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules;

namespace Deck.Sim
{
    public static class Program
    {
        private static readonly string[] Classes = { "guerrier", "bouffon", "pretre", "mage" };

        public static int Main(string[] args)
        {
            string mode = args.Length > 0 ? args[0] : "partie";
            int players = args.Length > 1 ? int.Parse(args[1]) : 4;
            int games = args.Length > 2 ? int.Parse(args[2]) : 500;
            Catalog catalog = PrototypeContent.Build();
            RunBot.UseRandomPlay = args.Length > 3 && args[3] == "hasard";
            if (mode == "combat") Combats(catalog, players, games);
            else Runs(catalog, players, games);
            return 0;
        }

        private static void Combats(Catalog catalog, int players, int games)
        {
            Combat sample = RunCombat(catalog, players, 1);
            Console.WriteLine("=== Combat d'exemple (graine 1, " + players + " joueur(s)) ===");
            foreach (GameEvent e in Combat.VisibleTo(sample.Log, 0)) Console.WriteLine(e);

            int wins = 0;
            int rounds = 0;
            double hpLost = 0;
            for (ulong seed = 1; seed <= (ulong)games; seed++)
            {
                Combat combat = RunCombat(catalog, players, seed);
                if (combat.Phase == Phase.Victory) wins++;
                rounds += combat.Round;
                hpLost += 1.0 - (double)combat.Heroes.Sum(h => h.Hp) / combat.Heroes.Sum(h => h.MaxHp);
            }
            Console.WriteLine();
            Console.WriteLine("=== " + games + " combats, bots au hasard, " + players + " joueur(s) ===");
            Console.WriteLine("Victoires : " + (100.0 * wins / games).ToString("0.0") + " %");
            Console.WriteLine("Tours moyens : " + ((double)rounds / games).ToString("0.0"));
            Console.WriteLine("PV perdus en moyenne : " + (100.0 * hpLost / games).ToString("0") + " %");
        }

        private static Combat RunCombat(Catalog catalog, int players, ulong seed)
        {
            var combat = new Combat(catalog, seed);
            for (int p = 0; p < players; p++) combat.AddHero(p, Classes[p]);
            combat.Start("combat_1");
            var botRng = new Rng(seed * 7919);
            while (!combat.Over && combat.Round < 50)
                foreach (Hero hero in combat.Heroes.ToList())
                    RandomBot.PlayTurn(combat, hero.PlayerId, botRng);
            return combat;
        }

        private static void Runs(Catalog catalog, int players, int games)
        {
            Run sample = PlayRun(catalog, players, 1);
            Console.WriteLine("=== Partie d'exemple (graine 1, " + players + " joueur(s)), événements publics clés ===");
            var keys = new HashSet<EventKind>
            {
                EventKind.ChapterStarted, EventKind.CombatStarted, EventKind.Victory, EventKind.Defeat, EventKind.CampRevealed,
                EventKind.Defiled, EventKind.ForgeFailed, EventKind.RunWon, EventKind.RunLost, EventKind.Downed
            };
            foreach (GameEvent e in sample.Log.Where(e => e.Visibility == Visibility.Public && keys.Contains(e.Kind))) Console.WriteLine(e);

            int wins = 0;
            var reached = new int[catalog.Chapters.Count + 1];
            long rounds = 0;
            for (ulong seed = 1; seed <= (ulong)games; seed++)
            {
                Run run = PlayRun(catalog, players, seed);
                if (run.Phase == RunPhase.Victory) wins++;
                reached[run.Phase == RunPhase.Victory ? catalog.Chapters.Count : run.ChapterIndex]++;
                rounds += run.Log.Count(e => e.Kind == EventKind.RoundStarted);
            }
            Console.WriteLine();
            Console.WriteLine("=== " + games + " parties, bots " + (RunBot.UseRandomPlay ? "au hasard" : "gloutons") + ", " + players + " joueur(s) ===");
            Console.WriteLine("Victoires : " + (100.0 * wins / games).ToString("0.0") + " %");
            for (int i = 0; i < catalog.Chapters.Count; i++)
                Console.WriteLine("Défaites au chapitre " + (i + 1) + " : " + (100.0 * reached[i] / games).ToString("0.0") + " %");
            Console.WriteLine("Tours de combat par partie : " + ((double)rounds / games).ToString("0.0"));
        }

        private static Run PlayRun(Catalog catalog, int players, ulong seed)
        {
            var setups = Enumerable.Range(0, players).Select(p => new PlayerSetup { PlayerId = p, ClassId = Classes[p] });
            var run = new Run(catalog, seed, setups);
            run.Start();
            var botRng = new Rng(seed * 104729);
            int guard = 0;
            while (run.Phase != RunPhase.Victory && run.Phase != RunPhase.Defeat && guard++ < 2000) RunBot.Step(run, botRng);
            return run;
        }
    }
}
