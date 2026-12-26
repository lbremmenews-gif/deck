using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;

namespace Deck.Sim
{
    /// Mesure ce que les indices changent : `dotnet run --project Prototype/Sim -- indices 300`.
    /// Des robots jouent des parties entières, avec et sans indices ; on compte les verdicts du tribunal et qui gagne.
    public static class CluesSim
    {
        private static readonly string[] Classes = { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent };

        public static void Go(string[] args)
        {
            int games = args.Length > 0 ? int.Parse(args[0]) : 200;
            foreach (bool full in new[] { false, true })
                foreach (bool clues in new[] { false, true })
                    Batch(full, clues, full ? Math.Max(20, games / 4) : games);
        }

        private static void Batch(bool full, bool clues, int games)
        {
            ArcanaCatalog cat = ArcanaContent.Build();
            int table = 0, hit = 0, wrong = 0, none = 0, trials = 0, vigils = 0, ink = 0, crumbsP = 0, crumbsL = 0, cleanP = 0, topP = 0;
            for (int s = 1; s <= games; s++)
            {
                FlowOptions opt = full ? FlowOptions.Full() : FlowOptions.Short();
                opt.Clues = clues;
                var g = new ArcanaGame(cat, (ulong)s, opt);
                for (int i = 0; i < 4; i++) g.AddPlayer(Classes[i], "J" + (i + 1));
                g.Start();
                var rng = new Rng((ulong)s * 7919 + 1);
                FlowPhase last = g.Phase;
                int ex = 0, wr = 0, steps = 0; bool counted = false;
                while (g.Phase != FlowPhase.Over && steps++ < 2000000)
                {
                    bool moved = false;
                    for (int seat = 0; seat < 4 && g.Phase != FlowPhase.Over; seat++)
                    {
                        FlowPhase before = g.Phase;
                        if (before == FlowPhase.Vigil && !counted)
                        {
                            // dernier à dormir : on relève les miettes juste avant que la nuit se résolve
                            counted = true;
                            int p = g.Run.Possessed;
                            crumbsP += g.CrumbsOf(p); crumbsL += Enumerable.Range(0, 4).Where(i => i != p).Sum(g.CrumbsOf);
                            if (Enumerable.Range(0, 4).Where(i => i != p).All(i => g.CrumbsOf(i) < g.CrumbsOf(p))) topP++;
                        }
                        bool ok = g.BotStep(seat, rng);
                        if (!ok)
                        {
                            FlowIntent it = FlowBot.Act(g.ViewFor(seat), rng);
                            if (it != null)
                            {
                                ok = g.Apply(it);
                                if (!ok && g.Phase == FlowPhase.Combat) ok = g.Apply(FlowIntent.Of(seat, it.Kind == IntentKind.BossPlay ? IntentKind.BossCommit : IntentKind.EndTurn));
                                if (!ok && g.Phase == FlowPhase.Hotel) ok = g.Apply(FlowIntent.Of(seat, IntentKind.HotelReady));
                            }
                        }
                        moved |= ok;
                        if (g.Phase != before)
                        {
                            counted = false;
                            if (g.Phase == FlowPhase.Trial) trials++;
                            if (before == FlowPhase.Vigil)
                            {
                                vigils++;
                                RegisterV r = g.ViewFor(0).register;
                                if (r.retouched) ink++;
                                if (r.cleanest == g.Run.Possessed) cleanP++;
                            }
                            if (before == FlowPhase.Tribunal)
                            {
                                if (g.Run.Exorcisms > ex) hit++; else if (g.Run.WrongVerdicts > wr) wrong++; else none++;
                                ex = g.Run.Exorcisms; wr = g.Run.WrongVerdicts;
                            }
                        }
                    }
                    if (!moved) break;
                }
                if (g.Run.Outcome == RunOutcome.Table) table++;
            }
            int trib = Math.Max(1, hit + wrong + none);
            Console.WriteLine((full ? "Six chapitres" : "Partie courte") + (clues ? ", AVEC indices" : ", sans indices") + " (" + games + " parties)");
            Console.WriteLine("  la table gagne : " + (100.0 * table / games).ToString("0") + " %");
            Console.WriteLine("  tribunaux : " + (hit + wrong + none) + " ; possédé démasqué " + (100.0 * hit / trib).ToString("0") + " %, innocent condamné " + (100.0 * wrong / trib).ToString("0") + " %, personne " + (100.0 * none / trib).ToString("0") + " %");
            if (clues && vigils > 0)
                Console.WriteLine("  épreuves par partie : " + (1.0 * trials / games).ToString("0.0") + " ; miettes à la veillée : possédé " + (1.0 * crumbsP / vigils).ToString("0.0") + ", un loyal " + (crumbsL / 3.0 / vigils).ToString("0.0")
                    + " ; le possédé est le plus sale " + (100.0 * topP / vigils).ToString("0") + " % des nuits ; fiche retouchée " + (100.0 * ink / vigils).ToString("0") + " % des nuits ; palier le plus propre = le possédé " + (100.0 * cleanP / vigils).ToString("0") + " % des nuits");
        }
    }
}
