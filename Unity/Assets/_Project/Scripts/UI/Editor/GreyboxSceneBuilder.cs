using System.IO;
using System.Linq;
using Deck.Authority;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Deck.UI.Editor
{
    /// <summary>
    /// Scène greybox du mode test local, et outils en ligne de commande :
    /// -executeMethod Deck.UI.Editor.GreyboxSceneBuilder.ImportTmpEssentials
    /// -executeMethod Deck.UI.Editor.GreyboxSceneBuilder.Build
    /// -executeMethod Deck.UI.Editor.GreyboxSceneBuilder.Capture   (sans -nographics)
    /// </summary>
    public static class GreyboxSceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Greybox.unity";

        public static void ImportTmpEssentials()
        {
            if (AssetDatabase.FindAssets("t:TMP_Settings").Length > 0) { Debug.Log("TMP Essentials déjà présents."); return; }
            TMPro.TMP_PackageResourceImporter.ImportResources(true, false, false);
            AssetDatabase.Refresh();
            Debug.Log("TMP Essentials importés.");
        }

        [MenuItem("Deck/Créer la scène greybox (test local)")]
        public static void Build()
        {
            Directory.CreateDirectory("Assets/_Project/Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera cam = MakeCamera();
            MakeEventSystem();
            var game = new GameObject("Partie locale");
            var controller = game.AddComponent<LocalGameController>();
            controller.uiCamera = cam;
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("Scène greybox créée : " + ScenePath);
        }

        public static Camera MakeCamera()
        {
            var camGo = new GameObject("Caméra");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.11f, 0.10f, 0.12f);
            camGo.transform.position = new Vector3(0, 0, -10);
            camGo.tag = "MainCamera";
            return cam;
        }

        public static void MakeEventSystem()
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }

        /// <summary>Capture 1920x1080 du mode local, siège du traître, en plein combat (graine fixe).</summary>
        public static void Capture()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var controller = Object.FindFirstObjectByType<LocalGameController>();
            controller.seed = 7;
            controller.Init();
            GameAuthority auth = controller.Authority;
            int traitor = auth.Players.First(p => auth.Game.IsTraitor(p));
            // Quelques actions pour remplir le journal : deux sièges jouent une carte, puis on regarde le traître.
            foreach (int p in auth.Players.Where(p => p != traitor).Take(2))
            {
                PlayerView v = auth.ViewFor(p);
                CardView c = v.hand.FirstOrDefault(x => x.playable);
                if (c == null) continue;
                controller.SelectSeat(p);
                controller.Submit(PlayerIntent.Of(p, IntentKind.PlayCard, c.instanceId, c.validTargets.Count > 0 ? c.validTargets[0] : -1));
            }
            controller.SelectSeat(traitor);
            Render(controller.uiCamera, "../ArtDirection/greybox/local_traitre.png");
            int loyal = auth.Players.First(p => p != traitor);
            controller.SelectSeat(loyal);
            Render(controller.uiCamera, "../ArtDirection/greybox/local_loyal.png");
        }

        private static void Render(Camera cam, string relativePath)
        {
            string file = Path.GetFullPath(Path.Combine(Application.dataPath, "..", relativePath));
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            cam.targetTexture = rt;
            cam.aspect = 16f / 9f;
            Canvas.ForceUpdateCanvases();
            foreach (var t in Object.FindObjectsByType<TMPro.TextMeshProUGUI>(FindObjectsSortMode.None)) t.ForceMeshUpdate();
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            File.WriteAllBytes(file, tex.EncodeToPNG());
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Debug.Log("Capture écrite : " + file);
        }
    }
}
