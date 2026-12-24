using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// La grande carte : génération, Chef, Lanterne, annonces, Porte qui bouge.
    public class GrandMapTests
    {
        [Fact]
        public void Carte_Generee_Selon_Les_Regles()
        {
            for (int seed = 1; seed <= 200; seed++)
            {
                var m = new GrandMap(new Rng((ulong)seed));
                Assert.Equal(81, m.Cases.Length);
                Assert.DoesNotContain(m.Cases, c => c.Kind == CaseKind.Hidden);
                Assert.Equal(CaseKind.Depart, m.Pos.Kind);
                Assert.Equal(4, m.Pos.X); Assert.Equal(4, m.Pos.Y);
                Assert.Single(m.Cases, c => c.Kind == CaseKind.Porte);
                Assert.InRange(m.DoorDistance, 5, 7);
                Assert.Equal(4, m.Cases.Count(c => c.Kind == CaseKind.Secret));
                Assert.Equal(3, m.Cases.Count(c => c.Kind == CaseKind.Gardien));
                Assert.Equal(3, m.Cases.Count(c => c.Kind == CaseKind.Hotel));
                Assert.Equal(5, m.Cases.Count(c => c.Kind == CaseKind.Piege));
                Assert.Equal(1, m.Cases.Count(c => c.Kind == CaseKind.Christ));
                Assert.All(m.Cases.Where(c => c.Kind == CaseKind.Combat || c.Kind == CaseKind.Elite || c.Kind == CaseKind.Gardien), c => Assert.False(string.IsNullOrEmpty(c.Encounter)));
            }
        }

        [Fact]
        public void Le_Possede_Voit_La_Porte_Et_Les_Autels_Pas_Les_Autres()
        {
            var m = new GrandMap(new Rng(7));
            Assert.Equal(CaseKind.Porte, m.Shown(m.Door, true));
            Assert.Equal(CaseKind.Hidden, m.Shown(m.Door, false));
            foreach (MapCase t in m.Cases.Where(c => c.Kind == CaseKind.Piege))
            {
                Assert.Equal(CaseKind.Piege, m.Shown(t, true));
                t.Seen = true;
                Assert.Contains(m.Shown(t, false), new[] { CaseKind.Nuee, CaseKind.Event });
                t.Done = true;
                Assert.Equal(CaseKind.Piege, m.Shown(t, false));
            }
        }

        [Fact]
        public void Election_Pas_Soi_Meme_Pas_Le_Sortant()
        {
            var m = new GrandMap(new Rng(3));
            Assert.True(m.NeedsElection);
            Assert.Equal(2, m.Elect(new[] { 2, 2, 2, 2 }));   // le vote du siège 2 pour lui-même ne compte pas : 3 voix
            Assert.False(m.NeedsElection);
            Assert.NotEqual(2, m.Elect(new[] { 2, 2, 2, 2 }));  // sortant : inéligible
        }

        [Fact]
        public void Un_Pas_Change_La_Distance_De_Un_Et_Le_Mandat_Dure_Trois_Pas()
        {
            var m = new GrandMap(new Rng(11)); m.Elect(new[] { 1, 0, 0, 0 });
            for (int i = 0; i < 3; i++)
            {
                int before = m.DoorDistance; m.Move(new[] { 1, 1, 1, 1 });
                Assert.Equal(1, System.Math.Abs(before - m.DoorDistance));
            }
            Assert.Equal(3, m.Steps); Assert.True(m.NeedsElection);
        }

        [Fact]
        public void Egalite_Le_Chef_Tranche()
        {
            var m = new GrandMap(new Rng(5)); m.Elect(new[] { 3, 3, 3, 0 });
            Assert.Equal(3, m.Chief);
            MapCase to = m.Move(new[] { 0, 0, 2, 2 });   // deux en haut, deux en bas : le Chef (siège 3) a voté en bas
            Assert.Equal(5, to.Y);
        }

        [Fact]
        public void Lanterne_Brouillee_Ment_De_Deux_Sauf_Au_Possede()
        {
            var m = new GrandMap(new Rng(9)); m.Fog = true;
            Assert.Equal(m.DoorDistance, m.LanternRead(1, 1)); Assert.True(m.Fog);
            Assert.Equal(2, System.Math.Abs(m.LanternRead(0, 1) - m.DoorDistance)); Assert.False(m.Fog);
        }

        [Fact]
        public void Annonces_Vraies_Gardent_La_Porte_Parmi_Les_Candidates()
        {
            var m = new GrandMap(new Rng(21)); m.Announce(0, m.DoorDistance);
            m.Move(new[] { 0, 0, 0, 0 }); m.Move(new[] { 1, 1, 1, 1 }); m.AnnounceSure();
            Assert.Contains(m.Door, m.Candidates(m.Announces));
            Assert.True(m.Compatible(m.Announces[0], m.Announces[1]));
            var lie = new MapAnnounce { X = m.Pos.X, Y = m.Pos.Y, Val = m.DoorDistance + 6, By = 2 };
            Assert.False(m.Compatible(m.Announces[0], lie));
        }

        [Fact]
        public void La_Porte_Bouge_De_Deux_Cases_Et_Les_Annonces_Tombent()
        {
            int moved = 0;
            for (int seed = 1; seed <= 50; seed++)
            {
                var m = new GrandMap(new Rng((ulong)seed)); m.Announce(0, m.DoorDistance); MapCase old = m.Door;
                if (!m.MoveDoor()) continue;
                moved++;
                Assert.Equal(2, GrandMap.Dist(old, m.Door)); Assert.Equal(CaseKind.Porte, m.Door.Kind); Assert.NotEqual(CaseKind.Porte, old.Kind);
                Assert.True(m.Announces[0].Old); Assert.Single(m.Cases, c => c.Kind == CaseKind.Porte);
            }
            Assert.True(moved > 40);
        }

        [Fact]
        public void Les_Robots_Finissent_Toujours_Par_Trouver_La_Porte()
        {
            for (int seed = 1; seed <= 100; seed++)
            {
                var rng = new Rng((ulong)seed); var m = new GrandMap(rng); int poss = seed % 4, guard = 0;
                while (!m.NightFallen && m.Pos != m.Door && guard++ < 100)
                {
                    double[] s = GrandMapBot.Suspicion(m, 4);
                    if (m.NeedsElection) { int ch = m.Elect(Enumerable.Range(0, 4).Select(i => GrandMapBot.VoteChief(m, i, poss, s, rng)).ToArray()); m.Announce(ch, GrandMapBot.AnnounceValue(m, ch, poss, m.LanternRead(ch, poss), rng)); }
                    m.Move(Enumerable.Range(0, 4).Select(i => GrandMapBot.VoteDir(m, i, poss, s, 0.8, rng)).ToArray()).Done = m.Pos != m.Door;
                }
                Assert.False(m.NightFallen);                     // la Nuit est retirée (Loïc, 10 décembre) : le gardien ne vient plus de lui-même
                Assert.Equal(m.Door, m.Pos);
                Assert.InRange(m.Steps, 5, 40);
            }
        }

        /// Loïc, 12 décembre : « le dernier étage est trop grand, il faut qu'il soit deux fois plus petit » (81 cases, puis 36).
        /// Loïc, 22 décembre : « réduire la map 2 d'une colonne et la 3 d'une ligne supplémentaire » (42 cases au 2e, 30 au dernier).
        /// Loïc, 24 décembre : l'étage 2 « encore un petit peu » plus court (36 cases au 2e).
        [Theory]
        [InlineData(0, 7, 7, 1)]
        [InlineData(1, 6, 6, 4)]
        [InlineData(2, 6, 5, 2)]
        public void Chaque_etage_a_sa_taille_part_du_milieu_et_garde_tous_ses_lieux(int floor, int cols, int rows, int startsCount)
        {
            GrandMapRules rules = FlowOptions.GrandMap().Map, last = rules.ForFloor(floor);
            Assert.Equal(cols, last.N); Assert.Equal(rows, last.H);
            var starts = new HashSet<int>();
            for (int seed = 1; seed <= 400; seed++)
            {
                var m = new GrandMap(new Rng((ulong)seed), last, 1 + floor);
                Assert.Equal(cols * rows, m.Cases.Length);
                // chaque case est à sa place, et rien ne dépasse du bord
                foreach (MapCase c in m.Cases) Assert.Same(c, m.At(c.X, c.Y));
                Assert.Null(m.At(cols, 0)); Assert.Null(m.At(0, rows));
                // le départ : la case du milieu, ou l'une des deux cases du milieu sur un axe pair
                Assert.InRange(m.Pos.X, (cols - 1) / 2, cols / 2); Assert.InRange(m.Pos.Y, (rows - 1) / 2, rows / 2);
                Assert.Equal(CaseKind.Depart, m.Pos.Kind);
                starts.Add(m.Pos.X + m.Pos.Y * cols);
                // la Porte existe, à 2 à 4 pas, et chaque lieu promis est posé
                Assert.NotNull(m.Door); Assert.Equal(CaseKind.Porte, m.Door.Kind);
                Assert.InRange(GrandMap.Dist(m.Pos, m.Door), last.DoorMin, last.DoorMax);
                Assert.Equal(1, m.Cases.Count(c => c.Kind == CaseKind.Porte));
                Lieu(m, CaseKind.Hotel, last.Hotels); Lieu(m, CaseKind.Gardien, last.Gardiens); Lieu(m, CaseKind.Coffre, last.Coffres);
                Lieu(m, CaseKind.Secret, last.Secrets); Lieu(m, CaseKind.Piege, last.Pieges);
                Assert.DoesNotContain(m.Cases, c => c.Kind == CaseKind.Hidden);
                // il reste de quoi se battre avant Melchisédech (7 combats au dernier étage depuis qu'une case sur deux est un mystère, 24 décembre)
                Assert.True(m.Cases.Count(c => c.Kind == CaseKind.Combat || c.Kind == CaseKind.Elite) >= 7);
            }
            Assert.Equal(startsCount, starts.Count);   // toutes les cases du milieu sortent
        }

        /// Un lieu promis est là. La Fête foraine, posée en dernier dans un coin, peut prendre la place d'un seul lieu quand tous les coins sont pris.
        private static void Lieu(GrandMap m, CaseKind kind, int want) => Assert.InRange(m.Cases.Count(c => c.Kind == kind), m.Foire != null ? want - 1 : want, want);
    }
}
