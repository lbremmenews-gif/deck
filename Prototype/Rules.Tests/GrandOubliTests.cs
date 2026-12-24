using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// « Le Grand Oubli » (demande de Loïc du 12 décembre : « dans le shop de Salem, permets de réduire son deck à 20 cartes en échange
    /// d'une somme d'argent ») : au bazar du Carole Hotel, on ne garde que 20 cartes de son deck, choisies par soi, contre des pièces.
    public class GrandOubliTests
    {
        /// Une partie sur la grande carte, le Carole Hotel ouvert, chacun avec 300 pièces.
        private static ArcanaGame Hotel(ulong seed = 5)
        {
            ArcanaGame g = GridFlowTests.NewGame(seed);
            g.ForceHotel();
            Assert.Equal(FlowPhase.Hotel, g.Phase);
            foreach (HeroLoadout l in g.Run.Party) l.Gold = 300;
            g.Drain();
            return g;
        }

        /// Fait grossir le deck de ce joueur jusqu'à « total » cartes, avec des cartes de sa classe (une sur trois améliorée).
        private static void Grow(ArcanaGame g, int seat, int total)
        {
            HeroLoadout l = g.Run.Party[seat];
            List<ArcanaCard> pool = g.Cat.Cards.Values.Where(c => c.ClassId == l.ClassId && !c.Louche && c.Kind != CardKind.Malediction
                && (c.Rarity == Rarity.Commune || c.Rarity == Rarity.PeuCommune || c.Rarity == Rarity.Rare)).OrderBy(c => c.Id).ToList();
            Assert.NotEmpty(pool);
            for (int i = 0; l.Deck.Count < total; i++) l.Deck.Add(new CardInst { Def = pool[i % pool.Count], Up = i % 3 == 0 });
        }

        private static ShopItemV Item(ArcanaGame g, int seat) => g.ViewFor(seat).hotel.shop.Single(x => x.kind == "grand_oubli");

        private static bool Buy(ArcanaGame g, int seat, int[] keep) => g.Apply(FlowIntent.Keep(seat, Item(g, seat).index, keep));

        private static int Loyal(ArcanaGame g) => Enumerable.Range(0, 4).First(i => i != g.Run.Possessed);

        [Fact]
        public void Le_Grand_Oubli_est_au_bazar_de_chacun_avec_son_prix()
        {
            ArcanaGame g = Hotel();
            for (int i = 0; i < 4; i++)
            {
                ShopItemV s = Item(g, i);
                Assert.Equal("grand_oubli", s.id);
                Assert.Equal("Le Grand Oubli", s.name);
                Assert.Equal(g.Cat.Balance.TrimPrice, s.price);
                Assert.Equal(20, s.keep);
                Assert.Contains("20 cartes", s.text);
                Assert.False(s.sold);
                Assert.False(s.needsCard);
            }
        }

        [Fact]
        public void Un_deck_de_vingt_cartes_ou_moins_n_a_rien_a_oublier()
        {
            ArcanaGame g = Hotel();
            const int seat = 0;
            HeroLoadout l = g.Run.Party[seat];
            Assert.True(l.Deck.Count <= 20);
            ShopItemV s = Item(g, seat);
            Assert.True(s.full);
            Assert.Empty(s.keepHint);
            Assert.False(Buy(g, seat, Enumerable.Range(0, l.Deck.Count).ToArray()));
            Grow(g, seat, 20);
            Assert.True(Item(g, seat).full);
            Assert.False(Buy(g, seat, Enumerable.Range(0, 20).ToArray()));
            Assert.Equal(300, l.Gold);
            Assert.Equal(20, l.Deck.Count);
            Grow(g, seat, 21);
            Assert.False(Item(g, seat).full);
            Assert.Equal(20, Item(g, seat).keepHint.Count);
        }

        [Fact]
        public void On_garde_les_vingt_cartes_choisies_dans_l_ordre_du_deck_et_on_paie_une_seule_fois()
        {
            ArcanaGame g = Hotel();
            const int seat = 1;
            HeroLoadout l = g.Run.Party[seat];
            Grow(g, seat, 34);
            Assert.False(Item(g, seat).full);
            // vingt places données dans le désordre
            int[] keep = Enumerable.Range(0, 34).Where(i => i % 3 != 1).Take(20).Reverse().ToArray();
            List<CardInst> expected = keep.OrderBy(i => i).Select(i => l.Deck[i]).ToList();
            Assert.True(Buy(g, seat, keep));
            Assert.Equal(expected, l.Deck);
            Assert.Equal(300 - g.Cat.Balance.TrimPrice, l.Gold);
            Assert.True(Item(g, seat).sold);
            // la ligne du journal, pour lui seul
            FlowEvent e = g.Drain().Single(x => x.kind == "grand_oubli");
            Assert.Equal(1, e.vis);
            Assert.Equal(seat, e.forPlayer);
            Assert.Equal(seat, e.actor);
            Assert.Equal(14, e.amount);
            Assert.Contains("14 cartes", e.text);
            Assert.Contains("Il t'en reste 20", e.text);
            // une fois par passage, même si le deck regrossit avant de partir
            Grow(g, seat, 25);
            Assert.False(Buy(g, seat, Enumerable.Range(0, 20).ToArray()));
            Assert.Equal(25, l.Deck.Count);
            // les autres n'ont rien perdu
            Assert.False(Item(g, 0).sold);
        }

        [Fact]
        public void Une_liste_qui_ne_va_pas_ne_change_rien()
        {
            ArcanaGame g = Hotel();
            const int seat = 2;
            HeroLoadout l = g.Run.Party[seat];
            Grow(g, seat, 30);
            List<CardInst> before = l.Deck.ToList();
            int[][] bad =
            {
                null,
                new int[0],
                Enumerable.Range(0, 19).ToArray(),                        // une de moins
                Enumerable.Range(0, 21).ToArray(),                        // une de trop
                Enumerable.Range(0, 19).Concat(new[] { 3 }).ToArray(),    // deux fois la même
                Enumerable.Range(0, 19).Concat(new[] { 30 }).ToArray(),   // hors du deck
                Enumerable.Range(1, 19).Concat(new[] { -1 }).ToArray(),
            };
            foreach (int[] k in bad) Assert.False(Buy(g, seat, k));
            Assert.Equal(before, l.Deck);
            Assert.Equal(300, l.Gold);
            Assert.False(Item(g, seat).sold);
        }

        [Fact]
        public void Sans_assez_de_pieces_Salem_ne_prend_rien()
        {
            ArcanaGame g = Hotel();
            const int seat = 3;
            HeroLoadout l = g.Run.Party[seat];
            Grow(g, seat, 30);
            l.Gold = g.Cat.Balance.TrimPrice - 1;
            Assert.False(Buy(g, seat, Enumerable.Range(0, 20).ToArray()));
            Assert.Equal(30, l.Deck.Count);
            l.Gold = g.Cat.Balance.TrimPrice;
            Assert.True(Buy(g, seat, Enumerable.Range(0, 20).ToArray()));
            Assert.Equal(0, l.Gold);
            Assert.Equal(20, l.Deck.Count);
        }

        [Fact]
        public void Le_jeu_coche_vingt_cartes_sans_Malediction_ni_carte_louche_chez_un_loyal()
        {
            ArcanaGame g = Hotel();
            int seat = Loyal(g);
            HeroLoadout l = g.Run.Party[seat];
            Grow(g, seat, 34);
            l.Deck.Add(new CardInst { Def = g.Cat.Cards["stigmate"] });
            l.Deck.Insert(3, new CardInst { Def = g.Cat.Cards["stigmate"] });
            ArcanaCard louche = g.Cat.Cards.Values.First(c => c.Louche && c.Kind != CardKind.Malediction);
            l.Deck.Add(new CardInst { Def = louche, Up = true });
            List<int> hint = Item(g, seat).keepHint;
            Assert.Equal(20, hint.Count);
            Assert.Equal(20, hint.Distinct().Count());
            Assert.Equal(hint.OrderBy(i => i).ToList(), hint);
            Assert.All(hint, i => Assert.InRange(i, 0, l.Deck.Count - 1));
            Assert.DoesNotContain(hint, i => l.Deck[i].Def.Kind == CardKind.Malediction);
            Assert.DoesNotContain(hint, i => l.Deck[i].Def.Louche);
            Assert.True(hint.Count(i => l.Deck[i].Def.Kind == CardKind.Attaque) >= ArcanaRun.TrimMinAttacks);
            Assert.True(hint.Count(i => l.Deck[i].Def.Kind == CardKind.Parade) >= ArcanaRun.TrimMinGuards);
            // une carte gagnée passe avant une carte de départ non améliorée
            int depart = hint.Count(i => l.Deck[i].Def.Rarity == Rarity.Depart && !l.Deck[i].Up);
            int gained = Enumerable.Range(0, l.Deck.Count).Count(i => !hint.Contains(i) && l.Deck[i].Def.Rarity != Rarity.Depart
                && l.Deck[i].Def.Kind != CardKind.Malediction && !l.Deck[i].Def.Louche);
            Assert.True(depart == 0 || gained == 0 || hint.Count(i => l.Deck[i].Def.Kind == CardKind.Parade) <= ArcanaRun.TrimMinGuards
                || hint.Count(i => l.Deck[i].Def.Kind == CardKind.Attaque) <= ArcanaRun.TrimMinAttacks,
                "Le jeu garde " + depart + " cartes de départ et laisse " + gained + " cartes gagnées.");
            // la proposition s'achète telle quelle
            Assert.True(Buy(g, seat, hint.ToArray()));
            Assert.Equal(20, l.Deck.Count);
            Assert.DoesNotContain(l.Deck, c => c.Def.Kind == CardKind.Malediction);
        }

        [Fact]
        public void La_proposition_garde_de_quoi_se_proteger_meme_quand_les_attaques_sont_meilleures()
        {
            ArcanaGame g = Hotel();
            int seat = Loyal(g);
            HeroLoadout l = g.Run.Party[seat];
            List<ArcanaCard> attacks = g.Cat.Cards.Values.Where(c => c.ClassId == l.ClassId && c.Kind == CardKind.Attaque && !c.Louche
                && (c.Rarity == Rarity.Rare || c.Rarity == Rarity.Legendaire)).OrderBy(c => c.Id).ToList();
            Assert.NotEmpty(attacks);
            for (int i = 0; i < 25; i++) l.Deck.Add(new CardInst { Def = attacks[i % attacks.Count], Up = true });
            Assert.True(l.Deck.Count(c => c.Def.Kind == CardKind.Parade) >= ArcanaRun.TrimMinGuards);
            List<int> hint = Item(g, seat).keepHint;
            Assert.Equal(20, hint.Count);
            Assert.Equal(ArcanaRun.TrimMinGuards, hint.Count(i => l.Deck[i].Def.Kind == CardKind.Parade));
        }

        [Fact]
        public void Un_robot_l_achete_quand_son_deck_a_trop_grossi_et_garde_ce_que_le_jeu_coche()
        {
            ArcanaGame g = Hotel();
            const int seat = 0;
            HeroLoadout l = g.Run.Party[seat];
            Grow(g, seat, FlowBot.TrimAt + 4);
            var rng = new Rng(11);
            List<CardInst> expected = null;
            for (int step = 0; step < 40 && expected == null; step++)
            {
                FlowIntent it = FlowBot.Act(g.ViewFor(seat), rng);
                Assert.NotNull(it);
                Assert.NotEqual(IntentKind.HotelReady, it.Kind);
                if (it.Kind == IntentKind.Buy && it.a == Item(g, seat).index)
                {
                    Assert.Equal(Item(g, seat).keepHint, it.pts);
                    expected = it.pts.Select(i => l.Deck[i]).ToList();
                }
                Assert.True(g.Apply(it));
            }
            Assert.NotNull(expected);
            Assert.Equal(expected, l.Deck);
        }

        [Fact]
        public void Un_robot_dont_le_deck_est_encore_mince_ne_l_achete_pas()
        {
            ArcanaGame g = Hotel();
            const int seat = 0;
            Grow(g, seat, FlowBot.TrimAt - 1);
            var rng = new Rng(12);
            for (int step = 0; step < 40; step++)
            {
                // il peut acheter des cartes au bazar : dès que son deck n'est plus mince, la question ne se pose plus
                if (g.Run.Party[seat].Deck.Count >= FlowBot.TrimAt) { Assert.True(step > 0); break; }
                FlowIntent it = FlowBot.Act(g.ViewFor(seat), rng);
                if (it == null || it.Kind == IntentKind.HotelReady) break;
                Assert.False(it.Kind == IntentKind.Buy && it.a == Item(g, seat).index, "Le robot a pris le Grand Oubli avec un deck mince.");
                Assert.True(g.Apply(it));
            }
            Assert.False(Item(g, seat).sold);
        }
    }
}
