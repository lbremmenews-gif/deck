using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// La Cène (refonte du possédé du 13 décembre : « certains événements doivent tirer parti du traître »). Chacun tend son pain à un
    /// autre en secret ; chaque pain rend des PV ; le possédé peut empoisonner le sien. On sait qui a reçu quoi, jamais qui l'a tendu.
    public class CeneTests
    {
        private static bool Act(ArcanaGame g, int seat, IntentKind k, int a = -1) => g.Apply(FlowIntent.Of(seat, k, a));

        private static ArcanaGame Open(ulong seed = 5)
        {
            ArcanaGame g = GridFlowTests.NewGame(seed);
            foreach (HeroLoadout l in g.Run.Party) l.Hp = 30;
            g.ForceEvent("cene");
            Assert.Equal(FlowPhase.Event, g.Phase);
            Assert.Equal("cene", g.ViewFor(0).evt.id);
            g.Drain();
            return g;
        }

        private static int Loyal(ArcanaGame g, int skip = -1) => Enumerable.Range(0, 4).First(i => i != g.Run.Possessed && i != skip);

        [Fact]
        public void La_Cene_ne_sort_qu_avec_les_trois_yeux_et_a_trois_joueurs_au_moins()
        {
            ArcanaGame eyes = GridFlowTests.NewGame(5);
            Assert.True(eyes.Run.CanOffer(eyes.Run.Catalog.Events["cene"]));
            ArcanaGame old = GridFlowTests.NewGame(5, GridFlowTests.OldPossessed());
            Assert.False(old.Run.CanOffer(old.Run.Catalog.Events["cene"]));
            ArcanaGame two = GridFlowTests.NewGame(5, null, 2);
            Assert.False(two.Run.CanOffer(two.Run.Catalog.Events["cene"]));
        }

        [Fact]
        public void Chacun_tend_son_pain_a_un_autre_et_chaque_pain_rend_6_PV()
        {
            ArcanaGame g = Open();
            int bread = g.Run.Catalog.Balance.CeneBread;
            int x = Loyal(g), y = Loyal(g, x);
            // pas de « rien à déclarer », et on ne se nourrit pas soi-même
            FlowView v = g.ViewFor(x);
            Assert.Equal(5, v.evt.mode);
            Assert.DoesNotContain(v.evt.options, o => o.index < 0);
            Assert.False(v.evt.options.First(o => o.index == x).allowed);
            Assert.False(Act(g, x, IntentKind.VoteEvent, x));
            Assert.False(Act(g, x, IntentKind.VoteEvent, -1));
            // un loyal ne voit pas le bouton du poison, et ne peut pas l'utiliser
            Assert.False(v.evt.canSpoil);
            Assert.False(Act(g, x, IntentKind.Spoil, 1));
            for (int i = 0; i < 4; i++) Assert.True(Act(g, i, IntentKind.VoteEvent, i == x ? y : x));
            Assert.NotEqual(FlowPhase.Event, g.Phase);
            Assert.Equal(30 + 3 * bread, g.Run.Party[x].Hp);
            Assert.Equal(30 + bread, g.Run.Party[y].Hp);
            List<string> said = g.Drain().Where(e => e.text != null).Select(e => e.text).ToList();
            Assert.Contains(said, t => t.Contains("Pains reçus") && t.Contains(g.Run.Party[x].Name + " 3"));
            Assert.Contains(said, t => t.Contains("Tous les pains étaient bons"));
        }

        [Fact]
        public void Le_possede_peut_empoisonner_son_pain_sans_que_la_table_sache_qui()
        {
            ArcanaGame g = Open();
            int bread = g.Run.Catalog.Balance.CeneBread, poison = g.Run.Catalog.Balance.CenePoison;
            int p = g.Run.Possessed, x = Loyal(g), y = Loyal(g, x);
            FlowView pv = g.ViewFor(p);
            Assert.True(pv.evt.canSpoil);
            Assert.Equal("Empoisonner mon pain", pv.evt.spoilLabel);
            Assert.True(Act(g, p, IntentKind.Spoil, 1));
            Assert.True(g.ViewFor(p).evt.spoil);
            Assert.False(g.ViewFor(x).evt.spoil);
            // le possédé empoisonne x ; y nourrit x aussi ; les autres nourrissent y
            for (int i = 0; i < 4; i++) Assert.True(Act(g, i, IntentKind.VoteEvent, i == p || i == y ? x : (i == x ? y : y)));
            Assert.Equal(30 + bread - poison, g.Run.Party[x].Hp);
            Assert.Equal(30 + 2 * bread, g.Run.Party[y].Hp);
            List<string> said = g.Drain().Where(e => e.text != null).Select(e => e.text).ToList();
            string bad = said.First(t => t.Contains("pain empoisonné"));
            Assert.Contains(g.Run.Party[x].Name, bad);
            Assert.DoesNotContain(g.Run.Party[p].Name, bad);
            Assert.Contains(said, t => t.Contains("Pains reçus") && t.Contains(g.Run.Party[x].Name + " 2"));
        }

        [Fact]
        public void Le_possede_peut_se_raviser_avant_que_tout_le_monde_ait_tendu_son_pain()
        {
            ArcanaGame g = Open();
            int bread = g.Run.Catalog.Balance.CeneBread;
            int p = g.Run.Possessed, x = Loyal(g);
            Assert.True(Act(g, p, IntentKind.Spoil, 1));
            Assert.True(Act(g, p, IntentKind.VoteEvent, x));
            Assert.True(Act(g, p, IntentKind.Spoil, 0));
            for (int i = 0; i < 4; i++) if (i != p) Assert.True(Act(g, i, IntentKind.VoteEvent, i == x ? p : x));
            Assert.Equal(30 + 3 * bread, g.Run.Party[x].Hp);
            Assert.DoesNotContain(g.Drain().Where(e => e.text != null), e => e.text.Contains("pain empoisonné"));
        }

        [Fact]
        public void Le_pain_empoisonne_ne_tue_pas()
        {
            ArcanaGame g = Open();
            int p = g.Run.Possessed, x = Loyal(g), y = Loyal(g, x);
            g.Run.Party[x].Hp = 3;
            Assert.True(Act(g, p, IntentKind.Spoil, 1));
            for (int i = 0; i < 4; i++) Assert.True(Act(g, i, IntentKind.VoteEvent, i == p ? x : (i == y ? p : y)));
            Assert.Equal(1, g.Run.Party[x].Hp);
        }
    }
}
