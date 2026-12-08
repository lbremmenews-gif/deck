using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Les familiers du Serpent : une créature invoquée par une carte, qui mord à la fin de son tour et prend les coups à sa place.
    public class ArcanaFamiliarTests
    {
        private static readonly ArcanaCatalog Cat = ArcanaContent.Build();

        private static ArcanaCombat Fight(params string[] classes)
        {
            var k = new ArcanaCombat(Cat, new Rng(42));
            foreach (string c in classes) k.AddHero(HeroLoadout.Starter(Cat, c));
            k.Start("marge");
            foreach (FoeUnit f in k.Foes) f.Hp = f.MaxHp = 400;
            return k;
        }

        private static int Give(ArcanaCombat k, int hero, string cardId)
        {
            HeroUnit h = k.Hero(hero);
            h.Energy = 9;
            h.Hand.Add(new CardInst { Def = Cat.Cards[cardId] });
            return h.Hand.Count - 1;
        }

        private static int Bites(ArcanaCombat k) => k.Log.Count(e => e.Vfx == "familier_mord");

        [Fact]
        public void L_Oeuf_se_gagne_dans_les_paquets_et_chaque_carte_de_familier_a_sa_scene()
        {
            Assert.DoesNotContain("oeuf", Cat.Classes[ArcanaContent.Serpent].Starter);
            Assert.Contains("oeuf", Cat.Classes[ArcanaContent.Serpent].Loot);
            Assert.Contains("oeuf", Cat.Styles["familier"].Pack);
            Assert.Equal(10, Cat.Classes[ArcanaContent.Serpent].Starter.Count);
            string[] ids = { "oeuf", "au_pied", "becquee", "nid", "hydre", "restes", "donner_de_soi", "basilic", "ravaler", "nichee", "charmeur" };
            foreach (string id in ids)
            {
                Assert.True(Cat.Cards.ContainsKey(id), id);
                Assert.Equal(ArcanaContent.Serpent, Cat.Cards[id].ClassId);
                Assert.False(string.IsNullOrEmpty(Cat.Cards[id].Scene), id);
            }
            Assert.Equal(3, Cat.Familiars.Count);
            Assert.All(Cat.Familiars.Values, f => Assert.False(string.IsNullOrEmpty(f.Scene)));
        }

        [Fact]
        public void L_Oeuf_invoque_une_Couleuvre_que_toute_la_table_voit_et_qui_mord_a_la_fin_du_tour()
        {
            ArcanaCombat k = Fight(ArcanaContent.Serpent, ArcanaContent.Crapaud);
            Assert.True(k.Play(0, Give(k, 0, "oeuf")));
            Assert.NotNull(k.Hero(0).Familiar);
            FamiliarView v = k.ViewFor(1).Heroes[0].Familiar;
            Assert.Equal("couleuvre", v.Id);
            Assert.Equal(8, v.Hp);
            Assert.Equal(3, v.Bite);
            Assert.Null(k.ViewFor(0).Heroes[1].Familiar);
            // La morsure elle-même : 3 dégâts et 1 Brûlure sur l'ange le plus blessé.
            FoeUnit f = k.Foes[1];
            f.Hp = 200;
            int burn = f.Marks[(int)Suit.Baton];
            k.FamiliarBite(k.Hero(0), null, 1);
            Assert.Equal(197, f.Hp);
            Assert.Equal(burn + 1, f.Marks[(int)Suit.Baton]);
            // Et elle part toute seule quand la table a fini son tour.
            int bites = Bites(k);
            k.EndTurn(0); k.EndTurn(1);
            Assert.Equal(bites + 1, Bites(k));
        }

        [Fact]
        public void Le_familier_prend_les_coups_a_la_place_du_Serpent_puis_tombe()
        {
            ArcanaCombat k = Fight(ArcanaContent.Serpent, ArcanaContent.Crapaud);
            HeroUnit s = k.Hero(0);
            k.Summon(s, "couleuvre");
            int hp = s.Hp;
            k.FoeStrikes(k.Foes[0], s, 5);
            Assert.Equal(hp, s.Hp);
            Assert.Equal(3, s.Familiar.Hp);
            // L'Armure passe avant lui.
            s.Armor = 4;
            k.FoeStrikes(k.Foes[0], s, 5);
            Assert.Equal(2, s.Familiar.Hp);
            // Le coup suivant achève la Couleuvre, et le reste passe.
            k.FoeStrikes(k.Foes[0], s, 5);
            Assert.Null(s.Familiar);
            Assert.Equal(hp - 3, s.Hp);
        }

        [Fact]
        public void Nourrir_fait_grandir_le_familier_et_un_nouveau_garde_ce_qu_il_a_appris()
        {
            ArcanaCombat k = Fight(ArcanaContent.Serpent, ArcanaContent.Crapaud);
            HeroUnit s = k.Hero(0);
            // Sans familier, La Becquée en invoque un.
            k.Play(0, Give(k, 0, "becquee"));
            Assert.Equal(3, s.Familiar.Bite);
            k.Play(0, Give(k, 0, "becquee"));
            Assert.Equal(5, s.Familiar.Bite);
            Assert.Equal(14, s.Familiar.Hp);
            k.Play(0, Give(k, 0, "hydre"));
            Assert.Equal("hydre", s.Familiar.Def.Id);
            // 3 de l'Hydre, 2 appris à la Becquée, 1 pour le remplacement.
            Assert.Equal(6, s.Familiar.Bite);
            int hp = k.Foes.Sum(x => x.Hp), n = k.AliveFoes.Count();
            k.FamiliarBite(s, null, 1);
            Assert.Equal(hp - 6 * n, k.Foes.Sum(x => x.Hp));
        }

        [Fact]
        public void Au_Pied_mord_la_cible_deux_fois_et_Ravaler_rend_ses_PV()
        {
            ArcanaCombat k = Fight(ArcanaContent.Serpent, ArcanaContent.Crapaud);
            HeroUnit s = k.Hero(0);
            FoeUnit f = k.Foes[k.Foes.Count - 1];
            k.Summon(s, "basilic");
            int hp = f.Hp;
            k.Play(0, Give(k, 0, "au_pied"), f.Id);
            Assert.Equal(hp - 14, f.Hp);
            Assert.True(f.Weak > 0);
            s.Hp = 20;
            k.Play(0, Give(k, 0, "ravaler"));
            Assert.Null(s.Familiar);
            Assert.Equal(38, s.Hp);
        }

        [Fact]
        public void Les_Restes_Le_Charmeur_et_La_Nichee()
        {
            ArcanaCombat k = Fight(ArcanaContent.Serpent, ArcanaContent.Crapaud);
            HeroUnit s = k.Hero(0);
            k.Play(0, Give(k, 0, "restes"));
            k.Play(0, Give(k, 0, "charmeur"));
            k.Play(0, Give(k, 0, "nichee"));
            k.Play(0, Give(k, 0, "nid"));
            Assert.Equal(3, s.Familiar.Bite);
            // Une carte Muée nourrit le familier.
            k.Play(0, Give(k, 0, "mue"));
            Assert.True(s.Familiar.Bite > 3);
            int bites = Bites(k);
            k.EndTurn(0); k.EndTurn(1);
            Assert.Equal(bites + 2, Bites(k));
            // Le familier tombe ; La Nichée en ramène un au début du tour suivant.
            s.Familiar = null;
            k.EndTurn(0); k.EndTurn(1);
            Assert.NotNull(s.Familiar);
        }

        [Fact]
        public void La_morsure_du_familier_marque_pour_l_Assaut_general()
        {
            ArcanaCombat k = Fight(ArcanaContent.Serpent, ArcanaContent.Crapaud);
            FoeUnit f = k.Foes[0];
            f.Hp = 100;
            k.Summon(k.Hero(0), "couleuvre");
            k.Play(1, Give(k, 1, "langue_collante"), f.Id);
            Assert.Equal(0, k.GrandArcanes);
            k.FamiliarBite(k.Hero(0), null, 1);
            Assert.Equal(1, k.GrandArcanes);
        }
    }
}
