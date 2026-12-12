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
        public void Le_Chariot_coûte_moins_quand_un_allié_a_attaqué_et_la_main_dit_pourquoi()
        {
            ArcanaCombat k = Fight(ArcanaContent.Crapaud, ArcanaContent.Rat);
            HeroUnit h = k.Hero(0);
            h.Hand.Add(new CardInst { Def = Cat.Cards["chariot"] });
            h.Energy = 1;
            k.Hero(1).AttackedThisTurn = true;
            CardView ch = InHand(k, 0, "chariot");
            Assert.Equal(3, ch.PrintedCost);
            Assert.Equal(2, ch.Cost);
            Assert.Contains("allié a déjà attaqué", ch.CostWhy);
            // Il coûte encore 2 : il ne se joue pas avec 1 énergie.
            Assert.False(ch.Playable);
            Assert.False(k.CanPlay(0, h.Hand.Count - 1));
            // Sans allié qui a attaqué, il revient à 3, sans explication à donner.
            k.Hero(1).AttackedThisTurn = false;
            ch = InHand(k, 0, "chariot");
            Assert.Equal(3, ch.Cost);
            Assert.Equal("", ch.CostWhy);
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
