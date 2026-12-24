using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// « Déplacer la Porte » (Loïc, 13 décembre au soir : « je veux que le traître ait la possibilité une fois de changer l'emplacement de la
    /// porte dans la game aussi »), puis une fois par étage, même si le possédé change (24 décembre : « c'est beaucoup trop que le traître puisse
    /// 2 fois par étage, et à chaque fois qu'il y a un nouveau traître, déplacer la Porte ») : avec les trois yeux, d'un clic pendant le vote de direction, le possédé fait partir
    /// la Porte de l'étage loin de sa place et loin de la table. Toute la table le voit, jamais qui ; les annonces tombent, le Chef de l'étage
    /// relit la boule (sans Chef par étage : on élit un Chef).
    /// Même collection que GridFlowTests, qui coupe un moment les sabotages des robots (ArcanaGame.BotsSabotage, partagé).
    [Collection("Robots de la carte")]
    public class DeplacerPorteTests
    {
        /// Une partie sur la grande carte, arrêtée au premier vote de direction.
        private static ArcanaGame AtVote(ulong seed = 51, FlowOptions opt = null)
        {
            ArcanaGame g = GridFlowTests.NewGame(seed, opt);
            Assert.True(GridFlowTests.Play(g, seed, x => x.Phase == FlowPhase.GrandMap), "Pas de vote de direction atteint.");
            return g;
        }

        /// Met la Porte à « dist » pas de la table (sur une case simple), comme si la table s'en était approchée.
        private static void DoorAt(GrandMap m, int dist)
        {
            MapCase to = m.Cases.First(c => c != m.Pos && !c.Done && (c.Kind == CaseKind.Combat || c.Kind == CaseKind.Event || c.Kind == CaseKind.Nuee) && GrandMap.Dist(c, m.Pos) == dist);
            m.Door.Kind = CaseKind.Nuee; to.Kind = CaseKind.Porte; to.Encounter = null; m.Door = to;
        }

        [Fact]
        public void Le_possede_deplace_la_Porte_une_seule_fois_et_toute_la_table_le_voit()
        {
            ArcanaGame g = AtVote();
            int poss = g.Run.Possessed, loyal = (poss + 1) % 4;
            GrandMap m = g.Grid;
            FlowView pv = g.ViewFor(poss), lv = g.ViewFor(loyal);
            // ce que voit le possédé : le coup, d'un clic, sans case à viser ; et sa page noire
            GridCoupV coup = Assert.Single(pv.grid.coups, c => c.id == ArcanaGame.CoupDoor);
            Assert.Equal("Déplacer la Porte", coup.name);
            Assert.True(coup.can); Assert.True(coup.direct); Assert.False(coup.used); Assert.Empty(coup.dirs); Assert.Equal(1, coup.left);
            Assert.Contains("une fois par étage", coup.text);
            Assert.Equal(ArcanaGame.DoorMoveId, pv.secret.doorMove.id);
            Assert.True(pv.secret.doorMove.ready);
            Assert.Equal(ArcanaGame.CoupDoor, pv.secret.doorMove.a);
            Assert.Contains("déplacer la Porte", pv.secret.rules);
            // la table : rien à cliquer, mais elle sait que le possédé peut encore le faire
            Assert.Empty(lv.grid.coups);
            Assert.True(lv.doorMoveLeft);
            Assert.False(g.Apply(FlowIntent.Of(loyal, IntentKind.Coup, ArcanaGame.CoupDoor, -1)));   // un loyal ne peut pas
            m.AnnounceSure();
            MapCase old = m.Door; int d0 = m.DoorDistance;
            g.Drain();
            Assert.True(g.Apply(FlowIntent.Of(poss, IntentKind.Coup, ArcanaGame.CoupDoor, -1)));
            // la Porte est partie loin de sa place, jamais plus près de la table, sur une case que la table n'a pas vue
            Assert.NotSame(old, m.Door);
            Assert.Equal(CaseKind.Nuee, old.Kind);
            Assert.Equal(CaseKind.Porte, m.Door.Kind);
            Assert.False(m.Door.Seen);
            Assert.True(GrandMap.Dist(old, m.Door) >= m.K.FleeAway, "La Porte n'est qu'à " + GrandMap.Dist(old, m.Door) + " cases de son ancienne place.");
            Assert.True(m.DoorDistance >= d0, "La table était à " + d0 + " pas de la Porte, elle en est à " + m.DoorDistance + ".");
            Assert.All(m.Announces, a => Assert.True(a.Old));
            Assert.False(m.NeedsElection);   // un Chef par étage : il reste, et relira la boule
            int chief = m.Chief;
            // toute la table lit l'avis, sans le nom de celui qui l'a fait ; le possédé lit en plus où elle est
            Assert.Equal(FlowPhase.MapInfo, g.Phase);
            lv = g.ViewFor(loyal);
            Assert.Equal("La Porte a changé de place", lv.grid.title);
            Assert.All(lv.grid.lines, l => Assert.DoesNotContain(g.Run.Party[poss].Name, l));
            Assert.Contains(lv.grid.lines, l => l.Contains("annonces") && l.Contains("Le Chef relira la boule."));
            List<FlowEvent> ev = g.Drain();
            Assert.Contains(ev, e => e.kind == "sabotage" && e.vis == 1 && e.forPlayer == poss && e.text.Contains("Toi seul"));
            Assert.DoesNotContain(ev, e => e.vis == 0 && e.text.Contains(g.Run.Party[poss].Name));
            // une fois par étage
            Assert.True(g.Run.DoorMoveUsed);
            Assert.False(lv.doorMoveLeft);
            GridCoupV after = Assert.Single(g.ViewFor(poss).grid.coups, c => c.id == ArcanaGame.CoupDoor);
            Assert.True(after.used); Assert.False(after.can); Assert.Equal(0, after.left);
            // chacun dit « vu », puis le même Chef relit la boule
            for (int i = 0; i < 4; i++) Assert.True(g.Apply(FlowIntent.Of(i, IntentKind.MapAck)));
            Assert.Equal(FlowPhase.Lantern, g.Phase);
            Assert.Equal(chief, m.Chief);
            Assert.True(g.ViewFor(chief).grid.ballReady);
            Assert.True(GridFlowTests.Play(g, 52, x => x.Phase == FlowPhase.GrandMap), "Pas de nouveau vote de direction.");
            Assert.False(g.Apply(FlowIntent.Of(poss, IntentKind.Coup, ArcanaGame.CoupDoor, -1)));
        }

        [Fact]
        public void Un_nouveau_possede_ne_redeplace_pas_la_Porte_au_meme_etage()
        {
            ArcanaGame g = AtVote();
            int poss = g.Run.Possessed, next = (poss + 1) % 4;
            Assert.True(g.Apply(FlowIntent.Of(poss, IntentKind.Coup, ArcanaGame.CoupDoor, -1)));
            for (int i = 0; i < 4; i++) g.Apply(FlowIntent.Of(i, IntentKind.MapAck));
            g.Run.SetPossessed(next);   // le pacte du Diable, ou un démasquage
            Assert.True(GridFlowTests.Play(g, 53, x => x.Phase == FlowPhase.GrandMap), "Pas de nouveau vote de direction.");
            next = g.Run.Possessed;
            Assert.False(g.ViewFor(next).secret.doorMove.ready);
            Assert.True(Assert.Single(g.ViewFor(next).grid.coups, c => c.id == ArcanaGame.CoupDoor).used);
            Assert.False(g.ViewFor((next + 1) % 4).doorMoveLeft);
            Assert.False(g.Apply(FlowIntent.Of(next, IntentKind.Coup, ArcanaGame.CoupDoor, -1)));
            // à l'étage suivant, elle peut de nouveau bouger, une fois
            g.Run.EyesNewFloor();
            Assert.True(g.ViewFor(next).secret.doorMove.ready);
            Assert.True(g.Apply(FlowIntent.Of(next, IntentKind.Coup, ArcanaGame.CoupDoor, -1)));
            Assert.False(g.Apply(FlowIntent.Of(next, IntentKind.Coup, ArcanaGame.CoupDoor, -1)));
        }

        [Fact]
        public void Sans_les_trois_yeux_le_possede_ne_deplace_pas_la_Porte()
        {
            ArcanaGame g = AtVote(51, GridFlowTests.OldPossessed());
            int poss = g.Run.Possessed;
            Assert.DoesNotContain(g.ViewFor(poss).grid.coups, c => c.id == ArcanaGame.CoupDoor);
            Assert.False(g.ViewFor((poss + 1) % 4).doorMoveLeft);
            MapCase door = g.Grid.Door;
            Assert.False(g.Apply(FlowIntent.Of(poss, IntentKind.Coup, ArcanaGame.CoupDoor, -1)));
            Assert.Same(door, g.Grid.Door);
            Assert.False(g.Run.DoorMoveUsed);
        }

        [Fact]
        public void Le_Murmure_souffle_de_deplacer_la_Porte_quand_la_table_en_est_tout_pres()
        {
            ArcanaGame g = AtVote();
            int poss = g.Run.Possessed, loyal = (poss + 1) % 4;
            DoorAt(g.Grid, 2);
            SecretV s = g.ViewFor(poss).secret;
            Assert.Equal(ArcanaGame.DoorMoveId, s.whisperEye);
            Assert.Contains("Porte", s.whisper);
            Assert.True(s.eyeReady);
            Assert.Equal("", g.ViewFor(loyal).secret.whisper);
            // loin de la Porte, il ne le souffle pas (le pouvoir ne sert qu'une fois)
            DoorAt(g.Grid, 4);
            Assert.NotEqual(ArcanaGame.DoorMoveId, g.ViewFor(poss).secret.whisperEye);
        }

        [Fact]
        public void Le_robot_possede_deplace_la_Porte_quand_la_table_en_est_tout_pres()
        {
            ArcanaGame g = AtVote();
            int poss = g.Run.Possessed;
            DoorAt(g.Grid, 4);
            Assert.True(g.Apply(FlowBot.PlantLie(g.ViewFor(poss))));   // sa fausse piste d'abord : elle passe avant les coups
            var rng = new Rng(3);
            for (int i = 0; i < 20; i++)
            {
                FlowIntent far = FlowBot.Act(g.ViewFor(poss), rng);
                Assert.False(far != null && far.Kind == IntentKind.Coup && far.a == ArcanaGame.CoupDoor, "Le robot déplace la Porte alors que la table en est loin.");
            }
            DoorAt(g.Grid, 1);
            FlowIntent it = FlowBot.Act(g.ViewFor(poss), rng);
            Assert.NotNull(it);
            Assert.Equal(IntentKind.Coup, it.Kind);
            Assert.Equal(ArcanaGame.CoupDoor, it.a);
            Assert.True(g.Apply(it));
        }

        /// Trouvé par le Sim le 21 décembre : sur un étage presque tout visité, le pouvoir était proposé, puis refusé au clic, et la partie de robots se figeait.
        [Fact]
        public void Sans_place_ou_partir_la_Porte_ne_se_propose_plus()
        {
            ArcanaGame g = AtVote();
            int poss = g.Run.Possessed;
            GridCoupV Door() => g.ViewFor(poss).grid.coups.First(c => c.id == ArcanaGame.CoupDoor);
            Assert.True(Door().can);
            foreach (MapCase c in g.Grid.Cases) if (c != g.Grid.Door) c.Done = true;
            Assert.False(g.Grid.CanFleeDoor);
            Assert.False(Door().can);
            Assert.False(g.Apply(FlowIntent.Of(poss, IntentKind.Coup, ArcanaGame.CoupDoor, -1)));
        }

        [Fact]
        public void Les_faits_de_la_Longue_Vue_tombent_quand_la_Porte_bouge()
        {
            ArcanaGame g = AtVote();
            int poss = g.Run.Possessed;
            var facts = (List<string>)typeof(ArcanaGame).GetField("_gFacts", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(g);
            facts.Add("La Porte est plus au nord que cette case.");
            Assert.Single(g.ViewFor(poss).grid.facts);
            Assert.True(g.Apply(FlowIntent.Of(poss, IntentKind.Coup, ArcanaGame.CoupDoor, -1)));
            Assert.Empty(g.ViewFor(poss).grid.facts);
        }
    }
}
