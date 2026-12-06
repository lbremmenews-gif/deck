using System;
using System.Linq;
using Deck.Rules;

namespace Deck.Sim
{
    public static class Program
    {
        public static int Main(string[] args)
        {
            int players = args.Length > 0 ? int.Parse(args[0]) : 1;
            int games = args.Length > 1 ? int.Parse(args[1]) : 500;
            Catalog catalog = PrototypeContent.Build();

            Combat sample = Run(catalog, players, 1);
            Console.WriteLine("=== Partie d'exemple (graine 1, " + players + " joueur(s)) ===");
            foreach (GameEvent e in Combat.VisibleTo(sample.Log, 0)) Console.WriteLine(e);

            int wins = 0;
            int rounds = 0;
            double hpLost = 0;
            for (ulong seed = 1; seed <= (ulong)games; seed++)
            {
                Combat combat = Run(catalog, players, seed);
                if (combat.Phase == Phase.Victory) wins++;
                rounds += combat.Round;
                hpLost += 1.0 - (double)combat.Heroes.Sum(h => h.Hp) / combat.Heroes.Sum(h => h.MaxHp);
            }
            Console.WriteLine();
            Console.WriteLine("=== " + games + " parties, bots au hasard, " + players + " joueur(s) ===");
            Console.WriteLine("Victoires : " + (100.0 * wins / games).ToString("0.0") + " %");
            Console.WriteLine("Tours moyens : " + ((double)rounds / games).ToString("0.0"));
            Console.WriteLine("PV perdus en moyenne : " + (100.0 * hpLost / games).ToString("0") + " %");
            return 0;
        }

        private static Combat Run(Catalog catalog, int players, ulong seed)
        {
            var combat = new Combat(catalog, seed);
            string[] classes = { "guerrier", "bouffon", "pretre", "mage" };
            for (int p = 0; p < players; p++) combat.AddHero(p, classes[p]);
            combat.Start("combat_1");
            var botRng = new Rng(seed * 7919);
            while (!combat.Over && combat.Round < 50)
                foreach (Hero hero in combat.Heroes.ToList())
                    RandomBot.PlayTurn(combat, hero.PlayerId, botRng);
            return combat;
        }
    }
}
