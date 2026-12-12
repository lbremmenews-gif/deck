using System.Linq;
using Deck.Authority;
using Deck.Rules.Flow;
using NUnit.Framework;

namespace Deck.Tests
{
    /// <summary>
    /// La partie complète tourne de bout en bout dans Unity : quatre sièges joués par les robots (BotStep),
    /// partie courte et partie complète, jusqu'à l'écran de fin.
    /// </summary>
    public class FlowGameTests
    {
        internal static ArcanaAuthority PlayToEnd(ulong seed, bool full, int forced = -1)
        {
            var auth = ArcanaAuthority.NewGame(seed, ArcanaAuthority.ClassIds, null, full, forced);
            auth.Start();
            for (int step = 0; step < 60000 && !auth.Over; step++)
            {
                bool acted = false;
                foreach (int p in auth.Players)
                {
                    AuthorityUpdate u = auth.BotStep(p);
                    if (u != null && u.Ok) acted = true;
                }
                if (!acted && !auth.Over) auth.AutoBoss();
            }
            return auth;
        }

        [Test]
        public void ShortGamePlayedByBotsReachesTheEnd()
        {
            for (ulong seed = 1; seed <= 4; seed++)
            {
                ArcanaAuthority auth = PlayToEnd(seed, false);
                Assert.IsTrue(auth.Over, "partie courte, graine " + seed + " : pas finie (phase " + auth.Game.Phase + ")");
                PlayerView v = auth.ViewFor(0);
                Assert.IsTrue(v.over);
                Assert.IsTrue(v.flow.over.winner == "restes" || v.flow.over.winner == "melchisedech", "vainqueur : " + v.flow.over.winner);
                Assert.GreaterOrEqual(v.flow.over.possessedPlayer, 0);
            }
        }

        [Test]
        public void FullGamePlayedByBotsReachesTheEnd()
        {
            for (ulong seed = 11; seed <= 13; seed++)
            {
                ArcanaAuthority auth = PlayToEnd(seed, true);
                Assert.IsTrue(auth.Over, "partie complète, graine " + seed + " : pas finie (phase " + auth.Game.Phase + ")");
            }
        }

        [Test]
        public void LoyalViewCarriesNoSecret()
        {
            for (int possessed = 0; possessed < 4; possessed++)
            {
                var auth = ArcanaAuthority.NewGame(21, ArcanaAuthority.ClassIds, null, true, possessed);
                auth.Start();
                for (int step = 0; step < 400 && !auth.Over; step++)
                {
                    foreach (int p in auth.Players)
                    {
                        PlayerView v = auth.ViewFor(p);
                        if (v.flow.possessed) continue;
                        Assert.IsFalse(v.isTraitor);
                        Assert.IsFalse(v.flow.secret.active, "le loyal " + p + " voit l'onglet sombre");
                        Assert.AreEqual(0, v.flow.secret.shop.Count);
                        Assert.IsFalse(v.flow.evt.canExtra, "le loyal " + p + " a un bulletin en plus");
                        Assert.AreEqual(0, v.flow.combat.voices);
                    }
                    foreach (int p in auth.Players) auth.BotStep(p);
                }
            }
        }
    }
}
