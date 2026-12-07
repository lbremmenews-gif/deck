using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Deck.Vfx.Editor
{
    /// <summary>
    /// Outils en ligne de commande pour la scène de démo des effets :
    /// -executeMethod Deck.Vfx.Editor.VfxCapture.AddDemoToBuildSettings
    /// -executeMethod Deck.Vfx.Editor.VfxCapture.Capture   (sans -nographics : il faut le GPU)
    /// Les captures 1920x1080 vont dans ../ArtDirection/vfx/unity_N.png (à côté du dossier Unity).
    /// </summary>
    public static class VfxCapture
    {
        private const string ScenePath = "Assets/_Project/Scenes/VfxDemo.unity";
        private static readonly float[] Times = { 1.3f, 2.2f, 3.0f };

        [MenuItem("Deck/Ajouter la démo des effets aux Build Settings")]
        public static void AddDemoToBuildSettings()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Debug.Log("VfxDemo placée en premier dans les Build Settings.");
        }

        [MenuItem("Deck/Capturer la démo des effets")]
        public static void Capture()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Camera cam = Camera.main;
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../ArtDirection/vfx"));
            Directory.CreateDirectory(outDir);

            var players = Object.FindObjectsByType<PowerVfxPlayer>(FindObjectsSortMode.None);
            var block = new MaterialPropertyBlock();
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);

            for (int i = 0; i < Times.Length; i++)
            {
                float t = Times[i];
                Shader.SetGlobalFloat("_InkStep", Mathf.Floor(t * 12f) / 12f);
                foreach (var p in players)
                {
                    float eat = p.kind == PowerVfxKind.Venin
                        ? Mathf.Clamp01((t - 1.3f) / 1.3f) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.9f, 3.6f, t)))
                        : 0f;
                    Set(p.back, block, (float)p.kind, 0f, t);
                    Set(p.front, block, (float)p.kind, 1f, t);
                    if (p.card != null)
                    {
                        p.card.GetPropertyBlock(block);
                        block.SetFloat("_Eat", eat);
                        p.card.SetPropertyBlock(block);
                    }
                }

                cam.aspect = 16f / 9f;
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                cam.targetTexture = null;

                string file = Path.Combine(outDir, "unity_" + (i + 1) + ".png");
                File.WriteAllBytes(file, tex.EncodeToPNG());
                Debug.Log("Capture écrite : " + file + " (t = " + t + " s)");
            }
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }

        private static void Set(Renderer r, MaterialPropertyBlock block, float effect, float layer, float t)
        {
            if (r == null) return;
            r.GetPropertyBlock(block);
            block.SetFloat("_Effect", effect);
            block.SetFloat("_Layer", layer);
            block.SetFloat("_T", t);
            block.SetFloat("_Seed", 3.7f);
            r.SetPropertyBlock(block);
        }
    }
}
