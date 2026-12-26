using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Les comptes rendus des événements, relus un par un le 26 décembre : ils ne disent ni plus que la règle (le camp du possédé), ni autre chose.
    public class ComptesRendusTests
    {
        private static readonly ArcanaCatalog Cat = ArcanaContent.Build();

        private static ArcanaGame Open(string id, ulong seed = 5)
        {
            ArcanaGame g = GridFlowTests.NewGame(seed);
            foreach (HeroLoadout l in g.Run.Party) l.Hp = 40;
            g.ForceEvent(id);
            Assert.Equal(FlowPhase.Event, g.Phase);
            Assert.Equal(id, g.ViewFor(0).evt.id);
            return g;
        }

        private static NoticeV Vote(ArcanaGame g, params int[] picks)
        {
            for (int i = 0; i < 4; i++) Assert.True(g.Apply(FlowIntent.Of(i, IntentKind.VoteEvent, picks[i])));
            return g.ViewFor(0).notice;
        }

        [Fact]
        public void A_egalite_rien_ne_dit_de_quel_cote_est_le_possede()
        {
            List<VoteEvent> tilted = Cat.Events.Values.Where(e => e.PossessedBreaksTies).ToList();
            Assert.Equal(6, tilted.Count);
            foreach (VoteEvent ev in tilted)
                for (int host = 0; host < 4; host++)
                {
                    var run = new ArcanaRun(ArcanaContent.Build(), new Rng(9)) { Possessed = host };
                    foreach (string c in new[] { "rat", "crapaud", "hibou", "serpent" }) run.AddPlayer(c);
                    VoteSession v = run.OpenVote(run.Catalog.Events[ev.Id]);
                    for (int i = 0; i < 4; i++) v.Cast(i, i / 2);
                    VoteResult r = v.Resolve(new Rng(3));
                    Assert.True(r.Tie);
                    Assert.Equal(host / 2, r.Winner);   // son côté l'emporte
                    Assert.Contains(r.Events, e => e.Text == "Égalité. Le sort décide.");
                    Assert.DoesNotContain(r.Events, e => e.Text.ToLowerInvariant().Contains("possédé") || e.Text.Contains("Balance"));
                }
        }

        [Fact]
        public void Le_Chef_tranche_toujours_un_vote_a_patte_levee()
        {
            // la règle est dite à toute la table : si l'égalité allait contre le Chef, on saurait que le possédé est de l'autre côté
            var v = new VoteSession(VoteMode.Public, 2, new[] { 0, 1, 2, 3 }, 3) { PossessedBreaksTies = true, TieBreaker = 0 };
            for (int i = 0; i < 4; i++) v.Cast(i, i / 2);
            VoteResult r = v.Resolve(new Rng(1));
            Assert.Equal(0, r.Winner);
            Assert.Contains(r.Events, e => e.Text == "Égalité. Le Chef tranche.");
        }

        [Theory]
        [InlineData("ile")]
        [InlineData("offrande")]
        [InlineData("finlande")]
        [InlineData("photomaton")]
        public void Chacun_pour_soi_a_deux_contre_deux_personne_ne_tranche(string id)
        {
            NoticeV n = Vote(Open(id), 0, 1, 0, 1);
            Assert.Equal(Cat.Events[id].Name, n.title);
            Assert.DoesNotContain(n.lines.Concat(n.rest), s => s.StartsWith("Égalité"));
            Assert.Equal(-1, n.winner);
            // tous du même côté : ce choix-là s'allume
            Assert.Equal(0, Vote(Open(id), 0, 0, 0, 0).winner);
        }

        [Fact]
        public void A_deux_contre_deux_le_Triangle_dit_qui_tranche()
        {
            NoticeV n = Vote(Open("triangle"), 0, 1, 0, 1);
            Assert.StartsWith("Égalité. ", n.rest[0]);
            Assert.InRange(n.winner, 0, 1);
            Assert.StartsWith("La table choisit « ", Vote(Open("triangle"), 1, 1, 1, 0).rest[0]);
        }

        [Fact]
        public void La_regle_dit_le_bon_nombre_pour_la_table()
        {
            foreach (string id in new[] { "pyramides", "cercle" })
            {
                VoteEvent ev = Cat.Events[id];
                Assert.Contains(" 3 ", ev.RulesFor(4));
                Assert.Contains(" 2 ", ev.RulesFor(3));
                Assert.DoesNotContain("{", ev.RulesFor(4));
            }
            Assert.Equal(Cat.Events["pyramides"].RulesFor(4), Open("pyramides").ViewFor(1).evt.rules);
        }

        [Fact]
        public void La_Laverie_retire_une_carte_de_base_et_en_ameliore_une_pour_chacun_et_le_montre()
        {
            int clean = 0;
            for (ulong seed = 5; seed < 40 && clean < 3; seed++)
            {
                ArcanaGame g = Open("laverie", seed);
                if (g.Run.Party.Any(p => p.Deck.Any(c => c.Up))) continue;
                int[] cards = g.Run.Party.Select(p => p.Deck.Count).ToArray();
                if (!Vote(g, 1, 1, 1, 1).rest.Any(s => s.StartsWith("Le linge sort propre"))) continue;   // la machine a mal tourné : une autre règle
                clean++;
                List<NoticeV> shown = g.ViewFor(2).upgrades.Where(n => n.title == Cat.Events["laverie"].Name).ToList();
                Assert.NotEmpty(shown);
                Assert.All(shown, n => Assert.Equal("Voici les cartes retirées et améliorées.", n.sub));
                for (int i = 0; i < 4; i++)
                {
                    Assert.Equal(cards[i] - 1, g.Run.Party[i].Deck.Count);
                    Assert.Equal(1, g.Run.Party[i].Deck.Count(c => c.Up));
                    Assert.Single(shown.SelectMany(n => n.changes), c => c.player == i && c.gone);
                    Assert.Single(shown.SelectMany(n => n.changes), c => c.player == i && !c.gone);
                }
            }
            Assert.Equal(3, clean);
        }

        [Fact]
        public void Le_Guichet_montre_le_compte_au_dessus_de_chaque_heros()
        {
            NoticeV n = Vote(Open("guichet"), 1, 2, 1, -1);
            Assert.Equal("Dénonciations reçues", n.sub);
            Assert.Equal(new[] { 0, 2, 1, 0 }, n.tally);
            Assert.Equal(1, n.focus);
            Assert.Contains(n.gifts, x => x.player == 1 && x.id == "stigmate");
            Assert.Contains(n.rest, s => s.EndsWith(" a été dénoncé 2 fois."));
            // personne deux fois : aucune carte ne se soulève
            n = Vote(Open("guichet"), 1, 2, 3, 0);
            Assert.Equal(-1, n.focus);
            Assert.Empty(n.gifts);
            Assert.Equal("Personne n'a été dénoncé deux fois.", n.rest[0]);
        }

        [Fact]
        public void La_Cene_montre_les_pains_recus_et_jamais_qui_les_a_tendus()
        {
            NoticeV n = Vote(Open("cene"), 1, 0, 0, 0);
            Assert.Equal("Pains reçus", n.sub);
            Assert.Equal(new[] { 3, 1, 0, 0 }, n.tally);
            Assert.Empty(n.votes);
            Assert.Equal("Tous les pains étaient bons.", n.rest[0]);
        }
    }
}
