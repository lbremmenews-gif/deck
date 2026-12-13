using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;

namespace Deck.Sim
{
    /// Mesure ce que le Conseil change : `dotnet run -c Release --project Prototype/Sim -- conseil 300`.
    /// Des robots jouent des parties entières, avec et sans Conseil ; on compte qui gagne, qui est élu Chef,
    /// où finissent les Atouts, combien de pièges sautent.
    public static class ConseilSim
    {
        private static readonly string[] Classes = { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent };

        public static void Go(string[] args)
        {
            int games = args.Length > 0 ? int.Parse(args[0]) : 200;
            foreach (bool full in new[] { false, true })
                foreach (bool council in new[] { false, true })
                    Batch(full, council, full ? Math.Max(20, games / 3) : games);
        }

        private static void Batch(bool full, bool council, int games)
        {
            ArcanaCatalog cat = ArcanaContent.Build();
            int table = 0, final = 0, councils = 0, chiefP = 0, watched = 0, watchedP = 0, traps = 0, sprung = 0, taken = 0, atouts = 0, atoutsP = 0, played = 0;
            for (int s = 1; s <= games; s++)
            {
                FlowOptions opt = full ? FlowOptions.Full() : FlowOptions.Short();
                opt.Council = council;
                var g = new ArcanaGame(cat, (ulong)s, opt);
                for (int i = 0; i < 4; i++) g.AddPlayer(Classes[i], "J" + (i + 1));
                g.Start();
                var rng = new Rng((ulong)s * 7919 + 1);
                int steps = 0;
                while (g.Phase != FlowPhase.Over && steps++ < 2000000)
                {
                    bool moved = false;
                    for (int seat = 0; seat < 4 && g.Phase != FlowPhase.Over; seat++)
                    {
                        FlowPhase before = g.Phase;
                        bool ok = g.BotStep(seat, rng);
                        if (!ok)
                        {
                            FlowIntent it = FlowBot.Act(g.ViewFor(seat), rng);
                            if (it != null)
                            {
                                ok = g.Apply(it);
                                if (ok && it.Kind == IntentKind.CouncilTrap) traps++;
                                if (!ok && g.Phase == FlowPhase.Combat) ok = g.Apply(FlowIntent.Of(seat, it.Kind == IntentKind.BossPlay ? IntentKind.BossCommit : IntentKind.EndTurn));
                                if (!ok && g.Phase == FlowPhase.Hotel) ok = g.Apply(FlowIntent.Of(seat, IntentKind.HotelReady));
                            }
                        }
                        moved |= ok;
                        if (before == FlowPhase.Council && g.Phase != FlowPhase.Council)
                        {
                            councils++;
                            if (g.Chief == g.Run.Possessed) chiefP++;
                            if (g.Watched >= 0) { watched++; if (g.Watched == g.Run.Possessed) watchedP++; }
                        }
                    }
                    foreach (FlowEvent e in g.Drain())
                    {
                        if (e.vfx == "atout_piege") sprung++;
                        if (e.key == "conseil_requisition") taken++;
                        if (e.kind == "CardPlayed" && cat.Cards.TryGetValue(e.card, out ArcanaCard d) && d.Rarity == Rarity.Atout) played++;
                        if (e.kind == "CombatStarted" && g.Final) final++;
                    }
                    if (!moved) break;
                }
                if (g.Run.Outcome == RunOutcome.Table) table++;
                for (int i = 0; i < 4; i++)
                {
                    int n = g.Run.Party[i].Deck.Count(c => c.Def.Rarity == Rarity.Atout);
                    atouts += n; if (i == g.Run.Possessed) atoutsP += n;
                }
            }
            Console.WriteLine((full ? "Six chapitres" : "Partie courte") + (council ? ", AVEC Conseil" : ", sans Conseil") + " (" + games + " parties)");
            Console.WriteLine("  la table gagne : " + (100.0 * table / games).ToString("0") + " % ; combat final atteint : " + (100.0 * final / games).ToString("0") + " %");
            if (council && councils > 0)
                Console.WriteLine("  Conseils par partie : " + (1.0 * councils / games).ToString("0.0") + " ; Chef = le possédé " + (100.0 * chiefP / councils).ToString("0") + " % ; surveillance posée " + (100.0 * watched / councils).ToString("0")
                    + " % des Conseils, sur le possédé " + (watched > 0 ? (100.0 * watchedP / watched).ToString("0") : "0") + " % ; réquisitions " + (1.0 * taken / councils).ToString("0.00") + " par Conseil ; pièges posés " + (1.0 * traps / councils).ToString("0.00")
                    + ", sautés " + (1.0 * sprung / councils).ToString("0.00") + " ; Atouts joués par partie " + (1.0 * played / games).ToString("0.0") + " ; Atouts restés chez le possédé " + (atouts > 0 ? (100.0 * atoutsP / atouts).ToString("0") : "0") + " %");
        }
    }
}
