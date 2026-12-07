using System.Linq;
using Deck.Authority;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Deck.UI.Editor
{
    /// <summary>
    /// Captures de l'écran de combat hors Play (rendu caméra uniquement), pour comparer à la maquette :
    /// -executeMethod Deck.UI.Editor.CombatScreenCapture.Capture   (sans -nographics)
    /// Les captures « unity_* » de vérification en Play sont faites par le build (argument -deck-shots).
    /// </summary>
    public static class CombatScreenCapture
    {
        private const string Dir = "../ArtDirection/ecran-combat/editeur/";

        public static void Capture()
        {
            EditorSceneManager.OpenScene(GreyboxSceneBuilder.ScenePath, OpenSceneMode.Single);
            var controller = Object.FindFirstObjectByType<LocalGameController>();
            controller.seed = 7;
            controller.Init();
            GameAuthority auth = controller.Authority;
            int traitor = auth.Players.First(p => auth.Game.IsTraitor(p));
            int loyal = auth.Players.First(p => p != traitor);
            foreach (int p in auth.Players) controller.Ui.MarkRevealSeen(p);
            CombatScreen screen = controller.Ui.Combat;
            if (screen == null) { Debug.LogError("Pas d'écran de combat (pièces d'interface manquantes)."); return; }

            controller.SelectSeat(loyal);
            screen.AdvanceClock(3f);
            GreyboxSceneBuilder.Render(controller.uiCamera, Dir + "loyal.png");

            controller.SelectSeat(traitor);
            screen.AdvanceClock(3f);
            GreyboxSceneBuilder.Render(controller.uiCamera, Dir + "traitre.png");

            controller.SelectSeat(loyal);
            screen.AdvanceClock(3f);
            int aim = screen.FirstTargetedCard();
            PlayerView v = auth.ViewFor(loyal);
            if (aim >= 0 && v.monsters.Count > 0)
            {
                screen.DebugAim(aim, screen.UnitCenter(v.monsters[0].id) + new Vector2(10, 30));
                screen.AdvanceClock(1f);
            }
            else { screen.DebugHover(Mathf.Max(0, v.hand.Count / 2)); screen.AdvanceClock(1f); }
            GreyboxSceneBuilder.Render(controller.uiCamera, Dir + "visee.png");
            screen.DebugClear();

            if (controller.AdvanceUntil(loyal, x => x.phase == "Reward" && x.rewardPending))
            {
                screen.AdvanceClock(3f);
                screen.SimulatedPointer = new Vector2(960, 560);
                screen.AdvanceClock(1f);
                GreyboxSceneBuilder.Render(controller.uiCamera, Dir + "butin.png");
                screen.SimulatedPointer = null;
            }
            else Debug.LogWarning("Butin non atteint.");
            if (controller.AdvanceUntil(loyal, x => (x.phase == "PathChoice" && x.pathPending) || (x.phase == "Event" && x.eventPending)))
            {
                screen.AdvanceClock(3f);
                GreyboxSceneBuilder.Render(controller.uiCamera, Dir + "carte.png");
            }
            else Debug.LogWarning("Carte non atteinte.");
        }
    }
}
