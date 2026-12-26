using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// « La Boîte de Schrödinger » (Loïc, 26 décembre) : toutes les cartes deviennent des chats jusqu'à la fin de l'étage, elles font la même chose
    /// qu'avant, et le premier héros qui tombe retombe sur ses pattes.
    [Collection("Robots de la carte")]
    public class ChatsTests
    {
        private static ArcanaGame NewGame(ulong seed, bool cats = true, List<string> recent = null)
        {
            FlowOptions o = FlowOptions.GrandMap(); o.Cats = cats; o.Prison = false; o.AutoRelics = true;
            if (recent != null) o.RecentEvents = recent;
            return GridFlowTests.NewGame(seed, o);
        }

        private static bool Box(ArcanaGame g) => g.Phase == FlowPhase.Place && g.ViewFor(0).grid.placeId == ArcanaGame.CatsPlace;

        /// Une partie arrêtée devant la boîte.
        private static ArcanaGame AtBox(ulong seed, Func<ArcanaGame, bool> also = null)
        {
            for (ulong k = 0; k < 80; k++)
            {
                ArcanaGame g = NewGame(seed * 100 + k);
                if (GridFlowTests.Play(g, seed, Box) && (also == null || also(g))) return g;
            }
            throw new InvalidOperationException("aucune boîte");
        }

        private static void VoteAll(ArcanaGame g, int a) { for (int s = 0; s < 4; s++) Assert.True(g.Apply(FlowIntent.Of(s, IntentKind.PlaceVote, a))); }
        private static void AckAll(ArcanaGame g) { for (int s = 0; s < 4; s++) Assert.True(g.Apply(FlowIntent.Of(s, IntentKind.MapAck))); }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        public void Ouvrir_ou_pas_les_chats_sortent_et_aucune_carte_ne_change_d_effet(int vote)
        {
            ArcanaGame g = AtBox(1);
            GridV v = g.ViewFor(0).grid;
            Assert.Equal(ArcanaGame.CatsName, v.title);
            Assert.Equal(2, v.options.Count);
            Assert.True(v.text.Length <= TextesCourtsTests.MaxStory, v.text.Length + " caractères");
            Assert.False(g.ViewFor(0).cats);
            string Deck(int s) => string.Join("|", g.ViewFor(s).deck.Select(c => c.id + c.name + c.cost + c.text));
            string[] before = Enumerable.Range(0, 4).Select(Deck).ToArray();
            VoteAll(g, vote);
            Assert.Equal(FlowPhase.MapInfo, g.Phase);
            Assert.Equal(ArcanaGame.CatsOutName, g.ViewFor(0).grid.title);
            for (int s = 0; s < 4; s++)
            {
                FlowView w = g.ViewFor(s);
                Assert.True(w.cats); Assert.True(w.catLife); Assert.Equal("", w.catCard);
                Assert.Equal(before[s], Deck(s));
            }
            AckAll(g);
            Assert.NotEqual(FlowPhase.MapInfo, g.Phase);
        }

        [Fact]
        public void Les_chats_s_en_vont_a_l_etage_suivant_et_un_seul_reste_chez_chacun()
        {
            int climbed = 0;
            for (ulong k = 0; k < 20 && climbed < 2; k++)
            {
                ArcanaGame g = AtBox(20 + k, x => x.Grid.Floor < 2);
                foreach (HeroLoadout l in g.Run.Party) { l.MaxHp = 900; l.Hp = 900; }
                int floor = g.Grid.Floor;
                VoteAll(g, 0);
                GridFlowTests.Play(g, k, x => x.Grid.Floor > floor);
                if (g.Phase == FlowPhase.Over) continue;
                for (int s = 0; s < 4; s++)
                {
                    FlowView w = g.ViewFor(s);
                    Assert.False(w.cats); Assert.False(w.catLife);
                    Assert.Contains(w.deck, c => c.id == w.catCard);
                }
                climbed++;
            }
            Assert.Equal(2, climbed);
        }

        /// Au dernier étage, ils restent jusqu'au bout : la main de Melchisedec aussi est pleine de chats.
        [Fact]
        public void Au_dernier_etage_ils_restent_pour_Melchisedec()
        {
            for (ulong k = 0; k < 30; k++)
            {
                ArcanaGame g = AtBox(60 + k, x => x.Grid.Floor == 2);
                foreach (HeroLoadout l in g.Run.Party) { l.MaxHp = 900; l.Hp = 900; }
                VoteAll(g, 1);
                if (!GridFlowTests.Play(g, k, x => x.Final && x.Phase == FlowPhase.Combat)) continue;
                for (int s = 0; s < 4; s++) Assert.True(g.ViewFor(s).cats);
                return;
            }
            Assert.Fail("aucun combat final avec des chats");
        }

        private static ArcanaCombat Fight(CatLuck cats, out ArcanaCatalog cat)
        {
            cat = ArcanaContent.Build();
            var k = new ArcanaCombat(cat, new Rng(3)) { Cats = cats };
            foreach (string c in new[] { ArcanaContent.Crapaud, ArcanaContent.Rat, ArcanaContent.Hibou, ArcanaContent.Serpent }) k.AddHero(HeroLoadout.Starter(cat, c));
            k.Start(cat.Encounters.Values.First(e => !e.Boss && !e.Elite).Id);
            return k;
        }

        [Fact]
        public void Le_premier_heros_qui_tombe_retombe_sur_ses_pattes_une_seule_fois()
        {
            var luck = new CatLuck { On = true, Life = true };
            ArcanaCombat k = Fight(luck, out _);
            HeroUnit a = k.Heroes[0], b = k.Heroes[1];
            FoeUnit f = k.Foes.First(x => x.Alive);
            a.Armor = 0; b.Armor = 0; a.Burn = 5; a.Gage = 30;
            k.FoeStrikes(f, a, 9999);
            Assert.True(a.Alive);
            Assert.Equal(ArcanaCombat.CatLifeHp, a.Hp);
            Assert.False(luck.Life);
            Assert.Equal(0, a.Gage); Assert.Equal(0, a.Burn);
            Assert.DoesNotContain(a.Id, k.EverDowned);
            // les anges suivants frappent aussi : plus rien ne l'atteint avant le prochain tour, et l'écran le dit
            k.FoeStrikes(f, a, 9999);
            Assert.Equal(ArcanaCombat.CatLifeHp, a.Hp);
            Assert.Equal(0, k.IncomingFor(a));
            Assert.Contains(k.StatusesOf(a), s => s.Id == "neuf_vies");
            // le deuxième héros, lui, tombe pour de bon
            k.FoeStrikes(f, b, 9999);
            Assert.False(b.Alive);
            // et au tour d'après, un chat n'a plus de vie d'avance
            k.Round++;
            a.Armor = 0;
            k.FoeStrikes(f, a, 9999);
            Assert.False(a.Alive);
        }

        [Fact]
        public void Sans_les_chats_un_heros_qui_tombe_reste_a_terre()
        {
            foreach (CatLuck luck in new[] { null, new CatLuck() })
            {
                ArcanaCombat k = Fight(luck, out _);
                k.Heroes[0].Armor = 0;
                k.FoeStrikes(k.Foes.First(x => x.Alive), k.Heroes[0], 9999);
                Assert.False(k.Heroes[0].Alive);
            }
        }

        [Fact]
        public void L_option_coupe_l_evenement_et_ne_change_rien_d_autre()
        {
            Assert.True(FlowOptions.GrandMap().Cats);
            Assert.False(FlowOptions.Full().Cats);
            for (ulong seed = 40; seed < 44; seed++)
            {
                ArcanaGame g = NewGame(seed, false);
                GridFlowTests.Play(g, seed);
                Assert.Equal(0, g.CatsSeen);
            }
        }

        [Fact]
        public void Elle_sort_une_fois_au_plus_en_debut_d_etage_et_pas_deux_parties_de_suite()
        {
            int seen = 0;
            for (ulong seed = 60; seed < 76; seed++)
            {
                ArcanaGame g = NewGame(seed);
                GridFlowTests.Play(g, seed, null, x => { if (Box(x)) Assert.InRange(x.Grid.Steps, 0, ArcanaGame.CatsSteps); });
                Assert.InRange(g.CatsSeen, 0, 1);
                Assert.Equal(g.CatsSeen == 1, g.EventsShown.Contains(ArcanaGame.CatsMemory));
                seen += g.CatsSeen;
                if (g.CatsSeen == 0) continue;
                ArcanaGame next = NewGame(seed, true, ArcanaGame.Remember(new List<string>(), g.EventsShown));
                GridFlowTests.Play(next, seed);
                Assert.Equal(0, next.CatsSeen);
            }
            Assert.InRange(seen, 3, 13);
        }
    }
}
