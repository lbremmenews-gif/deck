using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Retours des bêta-testeurs du 21 décembre 2026 : « le deuxième traître a moins de fun comparé au premier, car il ne peut plus rien
    /// faire si le premier a tout utilisé » (ArcanaRun.NewHost, ArcanaGame.InquiryNewHost, RevealCan) et « trop facile de trouver qui est
    /// le traître avec les indices » (le doute : ArcanaGame.Inquiry.cs, FlowOptions.Doubt).
    [Collection("Robots de la carte")]
    public class DeuxiemePossedeTests
    {
        private static readonly string[] Classes = { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent };

        private static ArcanaGame Weak(ulong seed, bool doubt = true)
        {
            ArcanaCatalog cat = ArcanaContent.Build();
            cat.Balance.FoeHpPercent = 25;   // des anges en papier : on regarde l'enquête, pas le combat
            FlowOptions opt = FlowOptions.GrandMap();
            opt.Doubt = doubt;
            var g = new ArcanaGame(cat, seed, opt);
            for (int i = 0; i < 4; i++) g.AddPlayer(Classes[i], "J" + (i + 1));
            g.Start();
            g.AutoBags();
            g.Run.BackroomsDue = false;
            return g;
        }

        /// Joue jusqu'au premier tribunal, sans Révélation. Faux si la partie finit avant.
        private static bool ToTribunal(ArcanaGame g, ulong seed)
        {
            bool was = ArcanaGame.BotsReveal;
            ArcanaGame.BotsReveal = false;
            try { GridFlowTests.Play(g, seed, x => x.Phase == FlowPhase.Tribunal); }
            finally { ArcanaGame.BotsReveal = was; }
            return g.Phase == FlowPhase.Tribunal;
        }

        private static void Judge(ArcanaGame g, int accused)
        {
            for (int p = 0; p < 4; p++) g.Apply(FlowIntent.Of(p, IntentKind.Accuse, p == accused ? -1 : accused));
        }

        [Fact]
        public void Demasque_le_possede_laisse_au_suivant_tous_ses_pouvoirs()
        {
            int done = 0;
            for (ulong seed = 1; seed <= 12 && done < 3; seed++)
            {
                ArcanaGame g = Weak(seed);
                if (!ToTribunal(g, seed)) continue;
                int first = g.Run.Possessed;
                // le premier a tout dépensé
                for (int i = 0; i < ArcanaRun.EyeCount; i++) g.Run.EyeUsed[i] = true;
                g.Run.DoorMoveUsed = true; g.Run.DetourUsed = true;
                Judge(g, first);
                int next = g.Run.Possessed;
                Assert.NotEqual(first, next);
                Assert.False(g.Run.DetourUsed);
                Assert.All(Enumerable.Range(0, ArcanaRun.EyeCount), i => Assert.True(g.Run.EyeReady(i)));
                Assert.Equal(2, g.Run.EyesKept);                              // le démasquage coûte un œil au combat final, rien au nouveau possédé
                Assert.Equal(4, g.SabotagesLeft);
                Assert.True(g.ViewFor(next).plantsLeft >= 1);                 // une fausse piste à glisser tout de suite
                Assert.Contains(g.Drain(), e => e.kind == "yeux" && e.vis == 1 && e.forPlayer == next && e.key == "yeux_rendus");
                Assert.All(Enumerable.Range(0, 4), p => Assert.Empty(g.ViewFor(p).fiches));
                done++;
            }
            Assert.True(done > 0, "Aucun tribunal atteint.");
        }

        [Fact]
        public void Au_tribunal_reussi_chacun_voit_la_cinematique_pas_seulement_le_nouvel_hote()
        {
            // lui seul recevait la ligne « possession » : son écran jouait dix secondes de cinématique pendant que les autres l'attendaient au vote du Chef,
            // son nom écrit en toutes lettres (« On attend le Crapaud… »). Chacun la voit, comme au Jugement ; lui seul y lit que c'est lui.
            int done = 0;
            for (ulong seed = 1; seed <= 12 && done < 2; seed++)
            {
                ArcanaGame g = Weak(seed);
                if (!ToTribunal(g, seed)) continue;
                g.Drain();
                Judge(g, g.Run.Possessed);
                List<FlowEvent> told = g.Drain().Where(e => e.kind == "possession").ToList();
                Assert.Equal(new[] { 0, 1, 2, 3 }, told.Select(e => e.forPlayer).OrderBy(p => p));
                Assert.All(told, e => Assert.Equal((1, e.forPlayer == g.Run.Possessed ? "possession_traitre" : "possession_loyal"), (e.vis, e.key)));
                done++;
            }
            Assert.True(done > 0, "Aucun tribunal atteint.");
        }

        [Fact]
        public void Les_vraies_pistes_laissent_toujours_au_moins_deux_suspects()
        {
            int tribunals = 0, two = 0;
            for (ulong seed = 1; seed <= 16; seed++)
            {
                ArcanaGame g = Weak(seed);
                if (!ToTribunal(g, seed)) continue;
                tribunals++;
                int poss = g.Run.Possessed, dbl = g.DoubleOf();
                Assert.NotEqual(poss, dbl);
                Assert.InRange(dbl, 0, 3);
                Assert.True(g.SuspectsLeft() >= 2, "graine " + seed + " : les pistes ont donné le nom du possédé.");
                if (g.SuspectsLeft() == 2) two++;
                Assert.Equal(dbl, g.DoubleOf());                              // il ne change pas quand on le redemande
            }
            Assert.True(tribunals >= 5, "Trop peu de tribunaux : " + tribunals);
            Assert.True(two * 2 > tribunals, "L'enquête doit encore resserrer sur deux noms : " + two + " sur " + tribunals);
        }

        [Fact]
        public void Le_delivre_du_tribunal_n_est_jamais_le_double_du_suivant()
        {
            int done = 0;
            for (ulong seed = 1; seed <= 12 && done < 4; seed++)
            {
                ArcanaGame g = Weak(seed);
                if (!ToTribunal(g, seed)) continue;
                int first = g.Run.Possessed;
                Judge(g, first);
                Assert.NotEqual(first, g.DoubleOf());
                Assert.NotEqual(g.Run.Possessed, g.DoubleOf());
                Assert.Equal(3, g.SuspectsLeft());                            // le délivré est hors de cause, il reste trois suspects
                done++;
            }
            Assert.True(done > 0, "Aucun tribunal atteint.");
        }

        [Fact]
        public void Sans_le_doute_les_pistes_finissent_par_donner_un_nom()
        {
            int one = 0;
            for (ulong seed = 1; seed <= 16 && one == 0; seed++)
            {
                ArcanaGame g = Weak(seed, false);
                Assert.Equal(-1, g.DoubleOf());
                if (ToTribunal(g, seed) && g.SuspectsLeft() == 1) one++;
            }
            Assert.True(one > 0);
        }

        [Fact]
        public void Apres_une_Revelation_vaincue_le_nouveau_possede_peut_se_reveler_a_l_etage_suivant()
        {
            bool was = ArcanaGame.BotsReveal;
            ArcanaGame.BotsReveal = false;
            try
            {
                for (ulong seed = 1; seed <= 30; seed++)
                {
                    ArcanaGame g = Weak(seed);
                    Func<ArcanaGame, bool> can = x => x.Phase == FlowPhase.Combat && x.ViewFor(x.Run.Possessed).grid.canReveal;
                    if (!GridFlowTests.Play(g, seed, can)) continue;
                    int floor = g.Grid.Floor;
                    Assert.True(g.Apply(FlowIntent.Of(g.Run.Possessed, IntentKind.Reveal)));
                    g.Duel.Rogue.Hp = 1; g.Duel.Sync();
                    GridFlowTests.Play(g, seed, x => !x.InRevelation);
                    if (g.Phase == FlowPhase.Over) continue;
                    Assert.False(g.ViewFor(g.Run.Possessed).grid.canReveal);
                    Assert.True(g.ViewFor(g.Run.Possessed).grid.revealUsed);
                    bool early = false;
                    if (!GridFlowTests.Play(g, seed, x => { if (x.Grid.Floor == floor && can(x)) early = true; return x.Grid.Floor > floor && can(x); })) continue;
                    Assert.False(early, "Une seule Révélation par étage.");
                    return;
                }
                Assert.Fail("Aucune partie n'a atteint l'étage d'après une Révélation vaincue.");
            }
            finally { ArcanaGame.BotsReveal = was; }
        }
    }
}
