using System.Collections.Generic;
using System.Linq;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Un tribunal à chaque fin d'étage (demande de Loïc du 14 décembre 2026) : juste après la Porte gagnée, avant de monter ;
    /// pas après la dernière Porte (derrière, c'est Melchisédech). Il remplace le tribunal unique et le Jugement.
    [Collection("Robots de la carte")]
    public class TribunalEtageTests
    {
        private static readonly string[] Classes = { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent };

        private static ArcanaGame Weak(ulong seed, FlowOptions opt)
        {
            ArcanaCatalog cat = ArcanaContent.Build();
            cat.Balance.FoeHpPercent = 25;   // des anges en papier : les robots vont au bout, on regarde le déroulé
            var g = new ArcanaGame(cat, seed, opt);
            for (int i = 0; i < 4; i++) g.AddPlayer(Classes[i], "J" + (i + 1));
            g.Start();
            g.AutoBags();
            g.Run.BackroomsDue = false;
            return g;
        }

        [Fact]
        public void Un_tribunal_a_la_fin_de_chaque_etage_sauf_le_dernier()
        {
            int full = 0;
            for (ulong seed = 1; seed <= 8; seed++)
            {
                ArcanaGame g = Weak(seed, FlowOptions.GrandMap());
                var floors = new List<int>(); bool was = false, judged = false, shown = false;
                GridFlowTests.Play(g, seed, null, x =>
                {
                    bool now = x.Phase == FlowPhase.Tribunal;
                    if (now && !was)
                    {
                        floors.Add(x.Grid.Floor);
                        shown |= x.ViewFor(0).grid.tribunalEveryFloor;
                    }
                    was = now;
                    judged |= x.Phase == FlowPhase.Event && x.ViewFor(0).evt.id == ArcanaGame.JudgementId;
                });
                Assert.False(judged, "Le Jugement est sorti alors que le tribunal juge à chaque fin d'étage (graine " + seed + ")");
                Assert.Equal(floors.Count, floors.Distinct().Count());
                Assert.DoesNotContain(g.Grid.K.Floors - 1, floors);
                Assert.Equal(g.EndTribunals, floors.Count);
                if (floors.Count > 0) Assert.True(shown);
                if (g.Grid.Floor == g.Grid.K.Floors - 1 && g.Run.Possessed >= 0)
                {
                    full++;
                    Assert.Equal(Enumerable.Range(0, g.Grid.K.Floors - 1), floors.OrderBy(f => f));
                }
            }
            Assert.True(full > 0, "Aucune partie de robots n'est arrivée au dernier étage");
        }

        [Fact]
        public void Sans_le_reglage_le_tribunal_reste_unique()
        {
            for (ulong seed = 1; seed <= 4; seed++)
            {
                FlowOptions o = FlowOptions.GrandMap(); o.Map.TribunalEveryFloor = false;
                ArcanaGame g = Weak(seed, o);
                var floors = new List<int>(); bool was = false;
                GridFlowTests.Play(g, seed, null, x =>
                {
                    bool now = x.Phase == FlowPhase.Tribunal;
                    if (now && !was) floors.Add(x.Grid.Floor);
                    was = now;
                });
                Assert.True(floors.Count <= 1);
                if (floors.Count == 1) Assert.Equal(g.Grid.K.TribunalFloor, floors[0]);
                Assert.Equal(0, g.EndTribunals);
            }
        }
    }
}
