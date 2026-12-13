using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Deck.UI
{
    /// <summary>
    /// La fenêtre du jeu revient toujours sur un écran. Windows garde la dernière place de la fenêtre (registre, « Screenmanager
    /// Window Position ») : après des essais lancés hors de l'écran, ou un second écran débranché, le jeu s'ouvrait là où personne
    /// ne le voit (13 décembre : x = −3993 sur le PC de Loïc). Au lancement, en mode fenêtré, si moins d'un bon morceau de la fenêtre
    /// est visible, elle est recentrée sur l'écran le plus proche. Rien pendant les essais (« -deck-… »), qui la posent hors de l'écran exprès.
    /// </summary>
    public sealed class WindowRescue : MonoBehaviour
    {
        /// <summary>Ce qui doit rester visible de la fenêtre, en pixels, pour qu'on la laisse où elle est.</summary>
        private const int MinVisibleW = 320, MinVisibleH = 200;

        /// <summary>Pour le journal : la place trouvée au lancement et ce qui a été fait.</summary>
        public static string Report = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Application.isEditor || Application.isBatchMode) return;
            if (Application.platform != RuntimePlatform.WindowsPlayer && Application.platform != RuntimePlatform.LinuxPlayer && Application.platform != RuntimePlatform.OSXPlayer) return;
            foreach (string a in System.Environment.GetCommandLineArgs())
                if (a != null && a.StartsWith("-deck-", System.StringComparison.Ordinal)) return;
            var go = new GameObject("Fenêtre ramenée sur l'écran");
            DontDestroyOnLoad(go);
            go.AddComponent<WindowRescue>();
        }

        private IEnumerator Start()
        {
            // la fenêtre a sa taille et sa place une image après le lancement
            yield return null;
            yield return null;
            if (Screen.fullScreenMode != FullScreenMode.Windowed) { Done("plein écran, rien à faire"); yield break; }
            DisplayInfo d = Screen.mainWindowDisplayInfo;
            if (d.width <= 0 || d.height <= 0)
            {
                var all = new List<DisplayInfo>();
                Screen.GetDisplayLayout(all);
                if (all.Count == 0) { Done("aucun écran connu"); yield break; }
                d = all[0];
            }
            Vector2Int p = Screen.mainWindowPosition; // coin haut gauche, par rapport au coin haut gauche de cet écran
            int w = Screen.width, h = Screen.height;
            int visW = Mathf.Min(p.x + w, d.width) - Mathf.Max(p.x, 0);
            int visH = Mathf.Min(p.y + h, d.height) - Mathf.Max(p.y, 0);
            if (visW >= Mathf.Min(MinVisibleW, w) && visH >= Mathf.Min(MinVisibleH, h) && p.y >= -8) { Done("fenêtre visible en " + p + " sur « " + d.name + " »"); yield break; }
            RectInt area = d.workArea.width > 0 ? d.workArea : new RectInt(0, 0, d.width, d.height);
            var to = new Vector2Int(area.x + Mathf.Max(0, (area.width - w) / 2), area.y + Mathf.Max(0, (area.height - h) / 2));
            AsyncOperation op = Screen.MoveMainWindowTo(d, to);
            while (op != null && !op.isDone) yield return null;
            Done("fenêtre hors de l'écran en " + p + " (" + w + " × " + h + ") : ramenée en " + to + " sur « " + d.name + " »");
        }

        private void Done(string what)
        {
            Report = what;
            Debug.Log("[FENETRE] " + what);
            Destroy(gameObject);
        }
    }
}
