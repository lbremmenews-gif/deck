using System.Linq;
using Deck.Authority;
using Deck.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;

namespace Deck.Tests
{
    /// <summary>
    /// Test de fuite des écrans de la partie complète : chez un loyal, aucun objet ni texte de l'onglet sombre, des pouvoirs
    /// ou du bulletin en plus, à aucun moment de la partie, même après avoir affiché le possédé sur la même machine.
    /// Et la partie se laisse afficher de bout en bout, à chaque étape, sans erreur.
    /// </summary>
    public class FlowScreenTests
    {
        private static bool HasSecret(GameObject root) => FindSecret(root) != null;

        private static string FindSecret(GameObject root)
        {
            // « onglet sombre » et non « sombre » tout court : un Chef loyal lit à bon droit « cases sombres : toi seul les vois »
            // sur la carte de l'étage (les cases que la boule lui montre), ce n'est pas un secret du possédé.
            // Des mots précis, pour ne guetter que les secrets du possédé : « pouvoirs maudits » (la règle du Serpent dit « les pouvoirs
            // ne reviennent pas »), « face cachée : » avec ses deux points (le bouton et les lignes privées de Melchisédech ; les cases
            // de la carte, les billets des dépositions et le coup posé par le possédé sont dits « face cachée » à toute la table).
            string[] words = { "onglet sombre", "pouvoirs maudits", "bulletin en plus", "bonus de melchis", "face cachée :" };
            Transform tr = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => words.Any(w => t.name.ToLowerInvariant().Contains(w)));
            if (tr != null) return "objet « " + tr.name + " »";
            TMP_Text tx = root.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t => words.Any(w => (t.text ?? "").ToLowerInvariant().Contains(w)));
            return tx != null ? "texte « " + tx.text + " »" : null;
        }

        [Test]
        public void LoyalScreensNeverShowTheDarkTab()
        {
            for (int possessed = 0; possessed < 4; possessed++)
            {
                var auth = ArcanaAuthority.NewGame((ulong)(31 + possessed), ArcanaAuthority.ClassIds, null, false, possessed);
                auth.Start();
                var go = new GameObject("Test écran", typeof(RectTransform));
                try
                {
                    var screen = go.AddComponent<CombatScreen>();
                    screen.Build((RectTransform)go.transform, null, null);
                    int checks = 0;
                    for (int step = 0; step < 4000 && !auth.Over; step++)
                    {
                        if (step % 7 == 0)
                            foreach (int p in auth.Players)
                            {
                                PlayerView v = auth.ViewFor(p);
                                screen.Render(v, null, new GreyboxUI.SeatBarInfo(), null, false);
                                if (!v.flow.possessed)
                                {
                                    string leak = FindSecret(go);
                                    Assert.IsNull(leak, $"possédé {possessed}, loyal {p}, phase {v.phase}, étape {step}");
                                    checks++;
                                }
                            }
                        bool acted = false;
                        foreach (int p in auth.Players) { AuthorityUpdate u = auth.BotStep(p); if (u != null && u.Ok) acted = true; }
                        if (!acted) auth.AutoBoss();
                    }
                    Assert.IsTrue(auth.Over, "la partie n'est pas allée au bout");
                    foreach (int p in auth.Players) screen.Render(auth.ViewFor(p), null, new GreyboxUI.SeatBarInfo(), null, false);
                    Assert.Greater(checks, 20);
                }
                finally { Object.DestroyImmediate(go); }
            }
        }

        [Test]
        public void PossessedSeesTheDarkTab()
        {
            var auth = ArcanaAuthority.NewGame(5, ArcanaAuthority.ClassIds, null, true, 2);
            auth.Start();
            var go = new GameObject("Test écran", typeof(RectTransform));
            try
            {
                var screen = go.AddComponent<CombatScreen>();
                screen.Build((RectTransform)go.transform, null, null);
                PlayerView v = auth.ViewFor(2);
                Assert.IsTrue(v.flow.secret.active);
                screen.Render(v, null, new GreyboxUI.SeatBarInfo(), null, false);
                Assert.IsTrue(go.GetComponentsInChildren<Transform>(true).Any(t => t.name == "Onglet sombre"));
                screen.Render(auth.ViewFor(0), null, new GreyboxUI.SeatBarInfo(), null, false);
                Assert.IsFalse(HasSecret(go));
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
