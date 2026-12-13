using System.Linq;
using Deck.Authority;
using Deck.UI;
using NUnit.Framework;

namespace Deck.Tests
{
    /// <summary>
    /// La cinématique de la possession ne trahit rien : ce qu'un loyal reçoit (sa vue et les paramètres
    /// de sa cinématique) est identique quel que soit le traître ; seul le traître voit sa propre carte désignée.
    /// </summary>
    public class PossessionTests
    {
        [Test]
        public void LoyalCinematicSaysNothingAboutTheTraitor()
        {
            for (int players = 2; players <= 4; players++)
            {
                var classes = GameAuthority.ClassIds.Take(players).ToList();
                for (int traitor = 0; traitor < players; traitor++)
                {
                    var auth = GameAuthority.NewPrototype(42, classes, traitor);
                    auth.Start();
                    foreach (int p in auth.Players)
                    {
                        PlayerView v = auth.ViewFor(p);
                        PossessionPlan plan = PossessionPlan.For(v);
                        if (p == traitor)
                        {
                            Assert.IsTrue(v.isTraitor);
                            Assert.AreEqual(1f, plan.Reveal);
                            Assert.AreEqual(PossessionPlan.ClassIndex(v.className), plan.Chosen);
                            Assert.IsTrue(plan.TraitorText);
                        }
                        else
                        {
                            Assert.IsFalse(v.isTraitor);
                            // Mêmes paramètres pour tous les loyaux, quelle que soit la classe du traître.
                            Assert.AreEqual(0f, plan.Reveal, "loyal " + p + " : " + plan);
                            Assert.AreEqual(0, plan.Chosen, "loyal " + p + " : " + plan);
                            Assert.IsFalse(plan.TraitorText);
                            string json = UnityEngine.JsonUtility.ToJson(v);
                            Assert.IsFalse(json.Contains("\"isTraitor\":true"), "la vue d'un loyal annonce un traître");
                        }
                    }
                }
            }
        }

        [Test]
        public void ClassesMapToTheirCardInTheAtlas()
        {
            Assert.AreEqual(0, PossessionPlan.ClassIndex("Bouffon"));
            Assert.AreEqual(1, PossessionPlan.ClassIndex("guerrier"));
            Assert.AreEqual(2, PossessionPlan.ClassIndex("Prêtre"));
            Assert.AreEqual(3, PossessionPlan.ClassIndex("mage"));
        }
    }
}
