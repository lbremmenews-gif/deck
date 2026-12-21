using System.Linq;
using Deck.Rules.Arcana;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Les codes de triche de la bêta (demande de Loïc du 21 décembre 2026) : tout débloquer d'un clic, sans toucher à ce qui est gagné.
    public class CheatsTests
    {
        [Fact]
        public void Tout_ce_qui_se_debloque_a_sa_triche()
        {
            ArcanaCatalog cat = ArcanaContent.Build();
            foreach (HeroClass h in cat.Classes.Values.Where(h => h.UnlockBy != null)) Assert.Contains(h.Id, Cheats.Keys);
            Assert.Contains(Cheats.PagesKey, Cheats.Keys);
        }

        [Fact]
        public void La_triche_ouvre_toutes_les_pages_et_l_enlever_rend_le_compte_gagne()
        {
            var c = new Cheats();
            Assert.Equal(3, c.Pages(3));
            Assert.True(c.Set(Cheats.PagesKey, true));
            Assert.Equal(ArcanaPages.Count, c.Pages(3));
            Assert.True(c.Set(Cheats.PagesKey, false));
            Assert.Equal(3, c.Pages(3));
        }

        [Fact]
        public void Poser_deux_fois_ou_un_mot_inconnu_ne_change_rien()
        {
            var c = new Cheats();
            Assert.True(c.Set("chien", true));
            Assert.False(c.Set("chien", true));
            Assert.False(c.Set("rat", true));
            Assert.False(c.Set(null, true));
            Assert.Equal("chien", c.Format());
        }

        [Fact]
        public void Le_fichier_se_relit_meme_abime()
        {
            var c = new Cheats();
            foreach (string k in Cheats.Keys) c.Set(k, true);
            Assert.Equal(c.Format(), Cheats.Parse(c.Format()).Format());
            Assert.Equal("poisson,pages", Cheats.Parse(" Pages;\r\n???,poisson,poisson").Format());
            Assert.False(Cheats.Parse(null).Any);
            c.Clear();
            Assert.False(c.Any);
        }
    }
}
