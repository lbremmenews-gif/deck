using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// « Détourner la table » (Loïc, 24 décembre : « j'aimerais que […] quand il active, c'est lui qui décide où va aller le groupe sur le prochain
    /// tour, quoi. En haut, en bas, à gauche, c'est lui qui décidera ») : une fois par étage, pendant le vote de direction, le possédé choisit en
    /// secret où ira la table. Chacun vote, lui aussi ; elle part où il a dit, et ne l'apprend qu'à ce moment-là, sans savoir qui.
    /// Même collection que GridFlowTests, qui coupe un moment les sabotages des robots.
    [Collection("Robots de la carte")]
    public class DetournerTableTests
    {
        private static ArcanaGame AtVote(ulong seed = 51, FlowOptions opt = null)
        {
            ArcanaGame g = GridFlowTests.NewGame(seed, opt);
            Assert.True(GridFlowTests.Play(g, seed, x => x.Phase == FlowPhase.GrandMap), "Pas de vote de direction atteint.");
            for (int d = 0; d < 4; d++) { MapCase c = g.Grid.Toward(d); if (c == null) continue; c.Kind = CaseKind.Nuee; c.Mask = CaseKind.Hidden; c.Rigged = false; c.Done = false; c.Encounter = null; }
            if (g.Grid.Door.Kind != CaseKind.Porte) { MapCase to = g.Grid.Cases.First(c => !c.Done && c.Kind == CaseKind.Nuee && GrandMap.Dist(c, g.Grid.Pos) == 4); to.Kind = CaseKind.Porte; g.Grid.Door = to; }
            g.Drain();
            return g;
        }

        private static bool Detour(ArcanaGame g, int dir) => g.Apply(FlowIntent.Of(g.Run.Possessed, IntentKind.Coup, ArcanaGame.CoupDetour, dir));
        private static void Vote(ArcanaGame g, int dir) { for (int p = 0; p < 4; p++) Assert.True(g.Apply(FlowIntent.Of(p, IntentKind.MapMove, dir))); }
        private static void Ack(ArcanaGame g) { for (int p = 0; p < 4; p++) Assert.True(g.Apply(FlowIntent.Of(p, IntentKind.MapAck))); }

        [Fact]
        public void La_table_part_ou_le_possede_a_dit_et_ne_l_apprend_qu_en_partant()
        {
            ArcanaGame g = AtVote();
            int poss = g.Run.Possessed, loyal = (poss + 1) % 4;
            MapCase south = g.Grid.Toward(2);
            GridCoupV coup = Assert.Single(g.ViewFor(poss).grid.coups, c => c.id == ArcanaGame.CoupDetour);
            Assert.Equal("Détourner la table", coup.name);
            Assert.True(coup.can); Assert.False(coup.used); Assert.False(coup.direct); Assert.Equal(-1, coup.aim);
            Assert.Equal(g.ViewFor(poss).grid.dirs, coup.dirs);
            Assert.False(g.Apply(FlowIntent.Of(loyal, IntentKind.Coup, ArcanaGame.CoupDetour, 2)));
            // il choisit : lui seul le sait, la table ne voit rien bouger
            Assert.True(Detour(g, 2));
            Assert.All(g.Drain(), e => { Assert.Equal(1, e.vis); Assert.Equal(poss, e.forPlayer); });
            Assert.True(g.ViewFor(loyal).detourLeft);
            Assert.Equal(-1, g.ViewFor(loyal).secret.detourDir);
            Assert.Equal(2, g.ViewFor(poss).secret.detourDir);
            Assert.Equal(2, g.ViewFor(poss).grid.coups.First(c => c.id == ArcanaGame.CoupDetour).aim);
            Assert.Equal(FlowPhase.GrandMap, g.Phase);
            // tout le monde vote le nord, lui aussi : la table part au sud
            Vote(g, 0);
            Assert.Same(south, g.Grid.Pos);
            Assert.True(g.Detoured);
            Assert.Equal(FlowPhase.MapInfo, g.Phase);
            GridV lv = g.ViewFor(loyal).grid;
            Assert.Equal(ArcanaGame.DetourTitle, lv.title);
            Assert.Equal((0, 2), (lv.detourWant, lv.detourTook));
            Assert.Equal("La table partait au nord. Elle se retrouve au sud.", lv.lines[0]);
            Assert.All(lv.lines, l => Assert.DoesNotContain(g.Run.Party[poss].Name, l));
            Assert.DoesNotContain(g.Drain(), e => e.vis == 0 && e.text.Contains(g.Run.Party[poss].Name));
            Assert.Equal(new[] { 0, 0, 0, 0 }, lv.lastVotes);   // son vote ne le trahit pas
            Assert.False(g.ViewFor(loyal).detourLeft);
            Assert.False(south.Done);
            // l'avis lu, la case s'ouvre comme d'habitude, et le détour est fait pour l'étage
            Ack(g);
            Assert.Equal((-1, -1), (g.ViewFor(loyal).grid.detourWant, g.ViewFor(loyal).grid.detourTook));
            Assert.True(GridFlowTests.Play(g, 51, x => x.Phase == FlowPhase.GrandMap), "Pas de nouveau vote de direction.");
            Assert.True(south.Done);
            Assert.True(g.ViewFor(poss).grid.coups.First(c => c.id == ArcanaGame.CoupDetour).used);
            Assert.False(Detour(g, g.ViewFor(poss).grid.dirs[0]));
            // il revient à l'étage suivant
            g.Run.EyesNewFloor();
            Assert.True(Detour(g, g.ViewFor(poss).grid.dirs[0]));
        }

        [Fact]
        public void Il_peut_changer_d_avis_et_la_direction_choisie_ne_se_repropose_pas()
        {
            ArcanaGame g = AtVote();
            MapCase east = g.Grid.Toward(1);
            Assert.True(Detour(g, 2));
            Assert.False(Detour(g, 2));
            Assert.DoesNotContain(2, g.ViewFor(g.Run.Possessed).grid.coups.First(c => c.id == ArcanaGame.CoupDetour).dirs);
            Assert.True(Detour(g, 1));
            Vote(g, 0);
            Assert.Same(east, g.Grid.Pos);
            Assert.Equal("La table partait au nord. Elle se retrouve à l'est.", g.ViewFor(0).grid.lines[0]);
        }

        [Fact]
        public void Un_detour_que_le_vote_suivait_deja_n_est_pas_depense()
        {
            ArcanaGame g = AtVote();
            int poss = g.Run.Possessed, loyal = (poss + 1) % 4;
            Assert.True(Detour(g, 0));
            g.Drain();
            Vote(g, 0);
            Assert.False(g.Detoured);
            Assert.False(g.Run.DetourUsed);
            Assert.NotEqual(ArcanaGame.DetourTitle, g.ViewFor(loyal).grid.title);
            Assert.True(g.ViewFor(loyal).detourLeft);
            Assert.Contains(g.Drain(), e => e.vis == 1 && e.forPlayer == poss && e.text.Contains("n'est pas dépensé"));
            Assert.Equal(-1, g.ViewFor(poss).secret.detourDir);   // il ne vaut que pour ce déplacement
        }

        [Fact]
        public void Un_nouveau_possede_retrouve_le_detour_mais_pas_celui_que_l_autre_avait_choisi()
        {
            ArcanaGame g = AtVote();
            int poss = g.Run.Possessed, next = (poss + 1) % 4;
            MapCase north = g.Grid.Toward(0);
            Assert.True(Detour(g, 2));
            g.Run.SetPossessed(next);
            Assert.Equal(-1, g.ViewFor(next).secret.detourDir);
            Assert.True(g.ViewFor(next).secret.detour.ready);
            Vote(g, 0);
            Assert.Same(north, g.Grid.Pos);
        }

        [Fact]
        public void Le_detour_l_emporte_aussi_quand_le_Chef_tranche()
        {
            ArcanaGame g = AtVote(51, TrancheTests.Tranche());
            MapCase south = g.Grid.Toward(2);
            Assert.True(Detour(g, 2));
            Assert.True(g.Apply(FlowIntent.Of(g.Grid.Chief, IntentKind.MapMove, 0)));
            Assert.Same(south, g.Grid.Pos);
            Assert.Equal(ArcanaGame.DetourTitle, g.ViewFor(0).grid.title);
        }

        [Fact]
        public void Le_robot_detourne_la_table_pres_de_la_Porte_puis_vote()
        {
            ArcanaGame g = AtVote();
            int poss = g.Run.Possessed;
            GrandMap m = g.Grid;
            m.Door.Kind = CaseKind.Nuee; MapCase near = m.Toward(0); near.Kind = CaseKind.Porte; m.Door = near;
            g.Run.DoorMoveUsed = true;   // la Porte a déjà bougé
            SecretV s = g.ViewFor(poss).secret;
            Assert.Equal(ArcanaGame.DetourId, s.whisperEye);
            Assert.True(s.eyeReady);
            Assert.NotEqual(0, s.whisperTarget);
            FlowIntent lie = FlowBot.PlantLie(g.ViewFor(poss));
            if (lie != null) Assert.True(g.Apply(lie));
            var rng = new Rng(3);
            FlowIntent it = FlowBot.Act(g.ViewFor(poss), rng);
            Assert.Equal((IntentKind.Coup, ArcanaGame.CoupDetour), (it.Kind, it.a));
            Assert.NotEqual(0, it.b);
            Assert.True(g.Apply(it));
            Assert.Contains("C'est décidé", g.ViewFor(poss).secret.whisper);
            for (int i = 0; i < 10; i++) Assert.False(FlowBot.Act(g.ViewFor(poss), rng) is FlowIntent x && x.Kind == IntentKind.Coup && x.a == ArcanaGame.CoupDetour);
        }

        [Fact]
        public void Sans_les_trois_yeux_pas_de_detour()
        {
            ArcanaGame g = AtVote(51, GridFlowTests.OldPossessed());
            Assert.DoesNotContain(g.ViewFor(g.Run.Possessed).grid.coups, c => c.id == ArcanaGame.CoupDetour);
            Assert.False(g.ViewFor(0).detourLeft);
            Assert.False(Detour(g, 0));
        }
    }
}
