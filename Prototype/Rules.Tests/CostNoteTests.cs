using System.Linq;
using Deck.Rules;
using Deck.Rules.Arcana;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Retour des bêta-testeurs du 9 déc. : « des prix en énergie des cartes parfois ne sont pas fixes, ce n'est pas expliqué ».
    /// La main dit le coût écrit sur la carte et, quand il change, pourquoi.
    public class CostNoteTests
    {
        private static readonly ArcanaCatalog Cat = ArcanaContent.Build();

        private static ArcanaCombat Fight(params string[] classes)
        {
            var k = new ArcanaCombat(Cat, new Rng(42));
            foreach (string c in classes) k.AddHero(HeroLoadout.Starter(Cat, c));
            k.Start("marge");
            foreach (FoeUnit f in k.Foes) { f.Hp = f.MaxHp = 500; f.Armor = 0; }
            return k;
        }

        private static CardView InHand(ArcanaCombat k, int hero, string id) => k.ViewFor(hero).Heroes.First(v => v.Id == hero).Hand.Last(c => c.Id == id);

        [Fact]
        public void La_Maitrise_baisse_le_coût_d_une_carte_et_la_main_dit_pourquoi()
        {
            ArcanaCombat k = Fight(ArcanaContent.Rat, ArcanaContent.Crapaud);
            HeroUnit h = k.Hero(0);
            h.MasteryStyle = "enchainement"; h.Mastery = 2; h.MasteryUsed = false;
            h.Hand.Add(new CardInst { Def = Cat.Cards["mille_tours"] });
            h.Hand.Add(new CardInst { Def = Cat.Cards["le_mat"] });
            h.Energy = 1;
            CardView mat = InHand(k, 0, "le_mat");
            Assert.Equal(3, mat.PrintedCost);
            Assert.Equal(2, mat.Cost);
            Assert.Contains("Maîtrise", mat.CostWhy);
            // Le Mat coûte encore 2 : il ne se joue pas avec 1 énergie.
            Assert.False(mat.Playable);
            Assert.False(k.CanPlay(0, h.Hand.Count - 1));
            // Mille Tours prend la remise ; Le Mat revient à 3, sans explication à donner.
            Assert.True(k.Play(0, h.Hand.Count - 2));
            mat = InHand(k, 0, "le_mat");
            Assert.Equal(3, mat.Cost);
            Assert.Equal("", mat.CostWhy);
        }

        [Fact]
        public void Une_carte_au_coût_écrit_n_a_rien_à_expliquer()
        {
            ArcanaCombat k = Fight(ArcanaContent.Rat, ArcanaContent.Crapaud);
            foreach (CardView c in k.ViewFor(0).Heroes.First(v => v.Id == 0).Hand)
            {
                Assert.Equal(c.PrintedCost, c.Cost);
                Assert.Equal("", c.CostWhy);
            }
        }
    }
}
