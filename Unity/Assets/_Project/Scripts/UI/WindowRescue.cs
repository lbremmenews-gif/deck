using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_STANDALONE_WIN
using System.Runtime.InteropServices;
#endif

namespace Deck.UI
{
    /// <summary>
    /// La fenêtre du jeu revient toujours sur un écran. Windows garde la dernière place de la fenêtre (registre, « Screenmanager
    /// Window Position ») : après des essais lancés hors de l'écran, ou un second écran débranché, le jeu s'ouvrait là où personne
    /// ne le voit (13 décembre : x = −3993 sur le PC de Loïc). Au lancement, en mode fenêtré, si moins d'un bon morceau de la fenêtre
    /// est visible, elle est recentrée sur l'écran le plus proche. Rien pendant les essais (« -deck-… »), qui la posent hors de l'écran exprès.
    /// Bêta 8 (20 décembre) : chez les testeurs, le jeu s'ouvrait sur l'écran secondaire. Au premier lancement, Unity laisse Windows
    /// choisir l'écran, puis garde celui-là d'une fois sur l'autre. Maintenant, à chaque lancement et dans tous les modes, si la fenêtre
    /// n'est pas sur l'écran principal de Windows, elle y est envoyée (plein écran : tout l'écran ; fenêtre : centrée), puis on vérifie
    /// qu'elle y est bien. L'écran principal est demandé à Windows lui-même, car l'ordre de Screen.GetDisplayLayout ne le dit pas.
    /// Seule exception : « -monitor N » sur la ligne de commande, qui choisit l'écran exprès.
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
            yield return ToPrimaryDisplay();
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

        /// <summary>Ce qui s'est passé pour l'écran principal, ajouté au journal.</summary>
        public static string PrimaryReport = "";

        /// <summary>Envoie la fenêtre sur l'écran principal de Windows si elle n'y est pas, et vérifie qu'elle y est arrivée.</summary>
        private IEnumerator ToPrimaryDisplay()
        {
            foreach (string a in Environment.GetCommandLineArgs())
                if (string.Equals(a, "-monitor", StringComparison.OrdinalIgnoreCase)) { Primary("« -monitor » demandé : écran laissé tel quel"); yield break; }
#if UNITY_STANDALONE_WIN
            IntPtr wnd = Win.UnityWindow();
            if (wnd == IntPtr.Zero) { Primary("fenêtre du jeu introuvable"); yield break; }
            IntPtr prim = Win.MonitorFromPoint(new Win.POINT { x = 0, y = 0 }, Win.MONITOR_DEFAULTTOPRIMARY);
            if (prim == IntPtr.Zero) { Primary("écran principal inconnu"); yield break; }
            if (Win.MonitorFromWindow(wnd, Win.MONITOR_DEFAULTTONEAREST) == prim) { Primary("déjà sur l'écran principal"); yield break; }
            var mi = new Win.MONITORINFO { cbSize = Marshal.SizeOf(typeof(Win.MONITORINFO)) };
            if (!Win.GetMonitorInfo(prim, ref mi)) { Primary("taille de l'écran principal inconnue"); yield break; }
            int pw = mi.rcMonitor.r - mi.rcMonitor.l, ph = mi.rcMonitor.b - mi.rcMonitor.t;
            // l'écran principal commence en (0, 0) : sa zone de travail est la même vue de lui ou du bureau entier
            var work = new RectInt(mi.rcWork.l, mi.rcWork.t, mi.rcWork.r - mi.rcWork.l, mi.rcWork.b - mi.rcWork.t);

            var all = new List<DisplayInfo>();
            Screen.GetDisplayLayout(all);
            DisplayInfo cur = Screen.mainWindowDisplayInfo;
            // d'abord les écrans de la bonne taille (et de la bonne zone de travail), l'écran actuel en dernier ; les autres en secours
            var order = new List<DisplayInfo>();
            for (int pass = 0; pass < 5; pass++)
                foreach (DisplayInfo d in all)
                {
                    bool size = d.width == pw && d.height == ph;
                    bool area = size && d.workArea.width == work.width && d.workArea.height == work.height;
                    bool here = SameDisplay(d, cur);
                    int rank = area && !here ? 0 : size && !here ? 1 : area || size ? 2 : !here ? 3 : 4;
                    if (rank == pass) order.Add(d);
                }
            string tried = "";
            foreach (DisplayInfo d in order)
            {
                int w = Screen.width, h = Screen.height;
                Vector2Int to = Screen.fullScreenMode == FullScreenMode.Windowed
                    ? new Vector2Int(work.x + Mathf.Max(0, (work.width - w) / 2), work.y + Mathf.Max(0, (work.height - h) / 2))
                    : Vector2Int.zero;
                AsyncOperation op = Screen.MoveMainWindowTo(d, to);
                while (op != null && !op.isDone) yield return null;
                yield return null;
                yield return null;
                tried += (tried.Length > 0 ? ", " : "") + "« " + d.name + " »";
                if (Win.MonitorFromWindow(wnd, Win.MONITOR_DEFAULTTONEAREST) == prim)
                { Primary("fenêtre sur l'écran secondaire « " + cur.name + " » : envoyée sur l'écran principal « " + d.name + " » (" + pw + " × " + ph + ")"); yield break; }
            }
            Primary("fenêtre pas sur l'écran principal, essais sans succès : " + (tried.Length > 0 ? tried : "aucun écran connu"));
#else
            Primary("pas sous Windows : écran laissé tel quel");
            yield break;
#endif
        }

        private static bool SameDisplay(DisplayInfo a, DisplayInfo b)
            => a.name == b.name && a.width == b.width && a.height == b.height && a.workArea.Equals(b.workArea);

        private static void Primary(string what)
        {
            PrimaryReport = what;
            Debug.Log("[ECRAN] " + what);
        }

#if UNITY_STANDALONE_WIN
        /// <summary>Le peu de Windows qu'il faut pour savoir quel écran est le principal et où est la fenêtre du jeu (rien n'est déplacé par ici).</summary>
        private static class Win
        {
            public const uint MONITOR_DEFAULTTOPRIMARY = 1, MONITOR_DEFAULTTONEAREST = 2;
            [StructLayout(LayoutKind.Sequential)] public struct POINT { public int x, y; }
            [StructLayout(LayoutKind.Sequential)] public struct RECT { public int l, t, r, b; }
            [StructLayout(LayoutKind.Sequential)] public struct MONITORINFO { public int cbSize; public RECT rcMonitor; public RECT rcWork; public uint dwFlags; }
            [DllImport("user32.dll")] public static extern IntPtr MonitorFromPoint(POINT pt, uint flags);
            [DllImport("user32.dll")] public static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
            [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO mi);
            [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);
            [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);

            /// <summary>La fenêtre Unity de ce processus (classe « UnityWndClass »).</summary>
            public static IntPtr UnityWindow()
            {
                uint me = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
                IntPtr h = IntPtr.Zero;
                for (int i = 0; i < 256; i++)
                {
                    h = FindWindowEx(IntPtr.Zero, h, "UnityWndClass", null);
                    if (h == IntPtr.Zero) return IntPtr.Zero;
                    GetWindowThreadProcessId(h, out uint pid);
                    if (pid == me) return h;
                }
                return IntPtr.Zero;
            }
        }
#endif

        private void Done(string what)
        {
            Report = what;
            Debug.Log("[FENETRE] " + what);
            Destroy(gameObject);
        }
    }
}
