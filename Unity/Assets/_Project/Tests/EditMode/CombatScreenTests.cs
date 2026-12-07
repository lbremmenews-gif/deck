using System.Linq;
using Deck.Authority;
using Deck.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;

namespace Deck.Tests
{
    /// <summary>
    /// L'écran de combat ne trahit pas le traître : chez un loyal, aucun objet ni texte « Pouvoirs maudits » n'existe,
    /// même après avoir affiché le siège du traître sur la même machine (mode test local).
    /// </summary>
    public class CombatScreenTests
    {
        private static bool HasPowersTab(GameObject root)
        {
            if (root.GetComponentsInChildren<Transform>(true).Any(t => t.name.ToLowerInvariant().Contains("pouvoirs"))) return true;
            return root.GetComponentsInChildren<TMP_Text>(true).Any(t => (t.text ?? "").ToUpperInvariant().Contains("POUVOIRS"));
        }

        [Test]
        public void LoyalScreenHasNoCursedPowersTab()
        {
            for (int players = 2; players <= 4; players++)
            {
                var classes = GameAuthority.ClassIds.Take(players).ToList();
                for (int traitor = 0; traitor < players; traitor++)
                {
                    var auth = GameAuthority.NewPrototype(5, classes, traitor);
                    auth.Start();
                    var go = new GameObject("Test écran", typeof(RectTransform));
                    try
                    {
                        var screen = go.AddComponent<CombatScreen>();
                        screen.Build((RectTransform)go.transform, null, null);
                        foreach (int p in auth.Players.Concat(auth.Players))
                        {
                            PlayerView v = auth.ViewFor(p);
                            Assert.AreEqual("Combat", v.phase);
                            screen.Render(v, null, new GreyboxUI.SeatBarInfo(), null, false);
                            Assert.AreEqual(p == traitor, HasPowersTab(go), $"joueurs {players}, traître {traitor}, siège {p}");
                        }
                    }
                    finally { Object.DestroyImmediate(go); }
                }
            }
        }
    }
}
