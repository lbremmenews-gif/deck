using System.Linq;
using Deck.Rules.Arcana;
using Deck.Rules.Flow;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Le chiffre vert au-dessus des héros, dans le hall du Carole Hotel : les PV que chacun a vraiment regagnés.
    /// (24 décembre : « +21 PV » s'affichait pour toute la table, même pour qui arrivait en pleine forme.)
    public class HotelSoinTests
    {
        [Fact]
        public void L_hotel_dit_les_PV_vraiment_rendus_a_chacun()
        {
            ArcanaGame g = GridFlowTests.NewGame(5);
            for (int i = 0; i < 4; i++) g.Run.Party[i].Hp = g.Run.MaxHpOf(i);
            g.Run.Party[1].Hp -= 3;
            g.Run.Party[2].Hp = 1;
            int[] before = g.Run.Party.Select(l => l.Hp).ToArray();
            g.ForceHotel();
            HotelV h = g.ViewFor(1).hotel;
            Assert.Equal(new[] { 0, 3, g.Run.Party[2].Hp - 1, 0 }, h.healed);
            Assert.True(h.healed[2] > 3);
            Assert.Equal(3, h.healAmount);
            for (int i = 0; i < 4; i++) Assert.Equal(g.Run.Party[i].Hp - before[i], h.healed[i]);
        }
    }
}
