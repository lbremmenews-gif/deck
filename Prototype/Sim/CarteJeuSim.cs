using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;

namespace Deck.Sim
{
    /// Des parties entières sur la grande carte, avec les vrais combats : `dotnet run -c Release --project Prototype/Sim -- cartejeu 200`.
    public static class CarteJeuSim
    {
        private static readonly string[] Classes = { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent };

        public static void Go(string[] args)
        {
            int games = args.Length > 0 ? int.Parse(args[0]) : 200;
            int table = 0, door = 0, night = 0, dead = 0, steps = 0, fights = 0, deck = 0, gained = 0, trib = 0, right = 0, wrong = 0, councils = 0, finalReached = 0, finalWon = 0;
            var deadAt = new List<int>();
            for (int n = 0; n < games; n++)
            {
                ulong seed = (ulong)(1000 + n);
                var g = new ArcanaGame(ArcanaContent.Build(), seed, FlowOptions.GrandMap());
                for (int i = 0; i < 4; i++) g.AddPlayer(Classes[i]);
                g.Start(); g.AutoBags();
                int start = g.Run.Party[0].Deck.Count;
                var rng = new Rng(seed * 7919 + 1);
                int f = 0; bool inFight = false, final = false; int guard = 0;
                while (g.Phase != FlowPhase.Over && guard++ < 2000000)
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
                        bool now = g.Phase == FlowPhase.Combat;
                        if (now && !inFight) f++;
                        inFight = now;
                        if (g.Final) final = true;
                    }
                }
                bool won = g.Run.Outcome == RunOutcome.Table;
                if (won) table++;
                if (final) { finalReached++; if (won) finalWon++; if (g.Grid.Pos.Kind == CaseKind.Porte) door++; else night++; }
                else { dead++; deadAt.Add(g.Grid.Steps); }
                steps += g.Grid.Steps; fights += f; councils += g.Councils;
                deck += g.Run.Party.Sum(l => l.Deck.Count); gained += g.Run.Party.Sum(l => l.Deck.Count) - 4 * start;
                trib += g.Run.Exorcisms + g.Run.WrongVerdicts; right += g.Run.Exorcisms; wrong += g.Run.WrongVerdicts;
            }
            Func<int, string> pc = x => (100 * x / Math.Max(1, games)) + " %";
            Console.WriteLine("Grande carte, " + games + " parties de robots (vrais combats)");
            Console.WriteLine("  la table gagne            : " + pc(table));
            Console.WriteLine("  combat final atteint      : " + pc(finalReached) + " (Porte trouvée " + pc(door) + ", Nuit " + pc(night) + "), gagné " + (100 * finalWon / Math.Max(1, finalReached)) + " % des fois");
            Console.WriteLine("  table morte en chemin     : " + pc(dead) + (deadAt.Count > 0 ? " (au pas " + (deadAt.Sum() / deadAt.Count) + " en moyenne)" : ""));
            Console.WriteLine("  pas par partie            : " + (steps * 10 / games) / 10.0);
            Console.WriteLine("  combats par partie        : " + (fights * 10 / games) / 10.0);
            Console.WriteLine("  Conseils par partie       : " + (councils * 10 / games) / 10.0);
            Console.WriteLine("  cartes par deck à la fin  : " + (deck * 10 / games / 4) / 10.0 + " (dont gagnées " + (gained * 10 / games / 4) / 10.0 + ")");
            Console.WriteLine("  tribunal : démasque " + pc(right) + ", condamne un innocent " + pc(wrong));
        }
    }
}
