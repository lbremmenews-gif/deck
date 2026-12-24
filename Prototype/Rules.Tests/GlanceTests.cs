using Deck.Rules.Arcana;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Les chiffres posés sur les cartes de la main (ArcanaGlance.cs).
    public class GlanceTests
    {
        [Theory]
        [InlineData("7 dégâts.", "7", "")]
        [InlineData("5 Armure. 5 dégâts.", "5", "5")]
        [InlineData("2 Entailles, puis 2 dégâts, 2 fois.", "2×2", "")]
        [InlineData("8 dégâts à tous les héros, deux fois.", "8×2", "")]
        [InlineData("4 dégâts, +3 par Aveu sur la cible.", "4+", "")]
        [InlineData("Veille. 6 dégâts, +3 par tour passé dans ta main.", "6", "")]
        [InlineData("TOUS les héros gagnent 8 Armure. Efface toutes les Marques des anges.", "", "8")]
        [InlineData("Chaque carte que tu joues fait 3 dégâts à un ange au hasard.", "", "")]
        [InlineData("Mue toute ta main : 7 dégâts par carte Muée. Mue.", "", "")]
        [InlineData("Coûte X. Inflige 8 dégâts X fois.", "", "")]
        [InlineData("Coûte X. Inflige X fois 5 dégâts et 2 Brûlures à TOUS les anges.", "", "")]
        [InlineData("14 Armure. Jusqu'à son prochain tour, chaque Attaque qui le touche rend 3 dégâts.", "", "14")]
        [InlineData("Un héros devient la Proie : chaque coup lui fait +3 dégâts.", "", "")]
        [InlineData("Dégâts égaux à ton Armure, à TOUS les anges.", "", "")]
        [InlineData("", "", "")]
        public void Read(string text, string damage, string armor)
        {
            Assert.Equal(damage, ArcanaGlance.Damage(text));
            Assert.Equal(armor, ArcanaGlance.Armor(text));
        }

        [Fact]
        public void TotalCompares()
        {
            Assert.Equal(14, ArcanaGlance.Total("7×2"));
            Assert.Equal(4, ArcanaGlance.Total("4+"));
            Assert.Equal(0, ArcanaGlance.Total(""));
        }
    }
}
