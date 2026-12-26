using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;
using Xunit.Abstractions;

namespace Deck.Rules.Tests
{
    /// Loïc, 22 décembre : « quand on a des améliorations de cartes, que ce soit des événements ou la nuée, il faut que ça montre absolument
    /// les cartes qui ont été améliorées ». L'essai regarde les jeux lui-même, à côté de la partie : une carte qui s'améliore doit apparaître
    /// chez son propriétaire, dans un message « cartes améliorées ».
    public class AmeliorationsMontreesTests
    {
        private readonly ITestOutputHelper _out;
        public AmeliorationsMontreesTests(ITestOutputHelper o) { _out = o; }

        /// Suit les jeux des quatre joueurs et compare avec ce que chacun voit.
        private sealed class Witness
        {
            private readonly ArcanaGame _g;
            private readonly HashSet<CardInst> _plain = new HashSet<CardInst>();
            private readonly List<KeyValuePair<int, string>> _due = new List<KeyValuePair<int, string>>();
            private readonly HashSet<string> _counted = new HashSet<string>();
            private readonly List<KeyValuePair<int, string>> _shown = new List<KeyValuePair<int, string>>();
            public readonly Dictionary<string, int> Titles = new Dictionary<string, int>();
            public int Ups;

            public Witness(ArcanaGame g) { _g = g; Look(); }

            public void Look()
            {
                for (int i = 0; i < 4; i++)
                    foreach (CardInst c in _g.Run.Party[i].Deck)
                        if (!c.Up) _plain.Add(c);
                        else if (_plain.Remove(c)) { _due.Add(new KeyValuePair<int, string>(i, c.Def.Id)); Ups++; }
                if (_g.Phase == FlowPhase.Combat || _g.Phase == FlowPhase.Hotel || _g.Phase == FlowPhase.Bag || _g.Phase == FlowPhase.Event || _g.Phase == FlowPhase.Over) return;
                for (int i = 0; i < 4; i++)
                {
                    FlowView v = _g.ViewFor(i);
                    foreach (NoticeV n in v.upgrades) Read(n, "message", i);
                }
                foreach (KeyValuePair<int, string> d in _due)
                    Assert.True(_shown.Remove(d), _g.Run.Party[d.Key].Name + " : « " + d.Value + " » s'est améliorée sans que l'écran la montre (" + _g.Phase + ", dernier avis : « " + _g.ViewFor(d.Key).notice.title + " »)");
                _due.Clear();
            }

            private void Read(NoticeV n, string where, int seat)
            {
                if (n.changes.Count == 0 || !_counted.Add(where + n.id + "|" + seat)) return;
                Titles[n.title] = Titles.TryGetValue(n.title, out int k) ? k + 1 : 1;
                Assert.False(string.IsNullOrEmpty(n.title));
                Assert.False(string.IsNullOrEmpty(n.sub));
                Assert.InRange(n.changes.Count, 1, 8);
                foreach (DeckChangeV c in n.changes)
                {
                    if (c.gone || c.card.id.Length == 0) continue;
                    if (c.gained) { Assert.False(string.IsNullOrEmpty(c.card.name)); continue; }
                    Assert.False(string.IsNullOrEmpty(c.card.upGain), n.title + " : " + c.card.name + " s'améliore sans dire ce qu'elle gagne");
                    if (c.player == seat) _shown.Add(new KeyValuePair<int, string>(seat, c.card.id));
                }
            }
        }

        private static ArcanaGame Table(ulong seed, bool bags = false)
        {
            var g = new ArcanaGame(ArcanaContent.Build(), seed, FlowOptions.GrandMap());
            foreach (string c in new[] { "rat", "crapaud", "hibou", "serpent" }) g.AddPlayer(c);
            g.Start(); if (!bags) g.AutoBags();
            return g;
        }

        private static void Step(ArcanaGame g, int seat, Rng rng)
        {
            if (g.BotStep(seat, rng)) return;
            FlowIntent it = FlowBot.Act(g.ViewFor(seat), rng);
            if (it == null) return;
            bool ok = g.Apply(it);
            if (!ok && g.Phase == FlowPhase.Combat) g.Apply(FlowIntent.Of(seat, it.Kind == IntentKind.BossPlay ? IntentKind.BossCommit : IntentKind.EndTurn));
            if (!ok && g.Phase == FlowPhase.Hotel) g.Apply(FlowIntent.Of(seat, IntentKind.HotelReady));
        }

        [Fact]
        public void Aucune_carte_ne_s_ameliore_sans_etre_montree_pendant_des_parties_entieres()
        {
            var titles = new Dictionary<string, int>(); int ups = 0;
            for (ulong seed = 700; seed < 724; seed++)
            {
                ArcanaGame g = Table(seed, true);
                var rng = new Rng(seed * 7919 + 1);
                var w = new Witness(g);
                int guard = 0;
                while (g.Phase != FlowPhase.Over && guard++ < 60000)
                    for (int seat = 0; seat < 4 && g.Phase != FlowPhase.Over; seat++) { FlowPhase was = g.Phase; Step(g, seat, rng); if (g.Phase != FlowPhase.Combat || was != g.Phase) w.Look(); }
                ups += w.Ups;
                foreach (KeyValuePair<string, int> kv in w.Titles) titles[kv.Key] = titles.TryGetValue(kv.Key, out int k) ? k + kv.Value : kv.Value;
            }
            _out.WriteLine(ups + " améliorations. " + string.Join(", ", titles.OrderByDescending(kv => kv.Value).Select(kv => kv.Key + " " + kv.Value)));
            Assert.True(ups > 100);
            Assert.Contains("Carole Hotel", titles.Keys);
        }

        [Fact]
        public void Chaque_evenement_qui_ameliore_montre_les_cartes()
        {
            var titles = new HashSet<string>();
            foreach (string id in ArcanaContent.Build().Events.Keys)
                for (ulong seed = 1; seed <= 6; seed++)
                {
                    ArcanaGame g = Table(seed * 31);
                    var rng = new Rng(seed * 101);
                    g.ForceEvent(id);
                    if (g.Phase != FlowPhase.Event) continue;
                    var w = new Witness(g);
                    for (int guard = 0; g.Phase == FlowPhase.Event && guard < 200; guard++)
                        for (int seat = 0; seat < 4 && g.Phase == FlowPhase.Event; seat++) { Step(g, seat, rng); w.Look(); }
                    titles.UnionWith(w.Titles.Keys);
                }
            _out.WriteLine(titles.Count + " : " + string.Join(", ", titles));
            foreach (string t in new[] { "La Balance", "Le Trou", "Le Photomaton", "L'Enlèvement" }) Assert.Contains(t, titles);
        }

        /// Le bagage « rodé » améliore trois cartes : seul à le prendre, elles se lisent sur une page ; à deux, deux cartes chacun, puis la troisième.
        [Theory]
        [InlineData(1, new[] { 3 })]
        [InlineData(2, new[] { 4, 2 })]
        public void Les_cartes_d_un_seul_heros_tiennent_sur_une_page(int who, int[] pages)
        {
            for (ulong seed = 1; seed < 4000; seed++)
            {
                ArcanaGame g = Table(seed, true);
                List<BagOfferV>[] offers = Enumerable.Range(0, 4).Select(i => g.ViewFor(i).bag.offers).ToArray();
                if (offers.Count(o => o.Any(b => b.upgrades == 3)) != who) continue;
                for (int i = 0; i < 4; i++) Assert.True(g.Apply(FlowIntent.Of(i, IntentKind.Bag, (offers[i].FirstOrDefault(b => b.upgrades == 3) ?? offers[i].First(b => b.upgrades == 0)).index)));
                List<NoticeV> ups = g.ViewFor(0).upgrades;
                Assert.Equal(pages, ups.Select(n => n.changes.Count(c => !c.gained && !c.gone)).ToArray());
                return;
            }
            Assert.Fail("Aucune partie où " + who + " joueur(s) trouvent le bagage rodé.");
        }

        [Fact]
        public void Un_choix_secret_ne_montre_a_chacun_que_ses_cartes()
        {
            ArcanaGame g = Table(5);
            g.ForceEvent("pigeons");
            int up = Enumerable.Range(0, g.Cat.Events["pigeons"].Options.Count).First(i => g.Cat.Events["pigeons"].Options[i].Label == "Le débrancher");
            int no = up == 0 ? 1 : 0;
            for (int seat = 0; seat < 4; seat++) g.Apply(FlowIntent.Of(seat, IntentKind.VoteEvent, seat < 2 ? up : no, -1, -1));
            Assert.NotEqual(FlowPhase.Event, g.Phase);
            for (int seat = 0; seat < 4; seat++)
            {
                List<NoticeV> ups = g.ViewFor(seat).upgrades.Where(n => n.title == "Les Pigeons").ToList();
                if (seat < 2) Assert.Single(ups); else Assert.Empty(ups);
                Assert.All(ups.SelectMany(n => n.changes), c => Assert.Equal(seat, c.player));
            }
        }
    }
}
