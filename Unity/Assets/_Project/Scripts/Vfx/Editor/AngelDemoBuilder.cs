using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Deck.Vfx.Editor
{
    /// <summary>
    /// Scène de démonstration de l'ange aux yeux (shader Deck/AngelEyes) sur fond de papier.
    /// -executeMethod Deck.Vfx.Editor.AngelDemoBuilder.Build
    /// -executeMethod Deck.Vfx.Editor.AngelDemoBuilder.Capture   (sans -nographics : il faut le GPU)
    /// </summary>
    public static class AngelDemoBuilder
    {
        private const string Root = "Assets/_Project";
        public const string ScenePath = Root + "/Scenes/AngelDemo.unity";
        private static readonly float[] Times = { 2.8f, 4.5f };

        [MenuItem("Deck/Créer la scène de l'ange aux yeux")]
        public static void Build()
        {
            Directory.CreateDirectory(Root + "/Scenes");
            Directory.CreateDirectory(Root + "/Materials");
            if (!ReportShader("Deck/AngelEyes")) throw new System.InvalidOperationException("Le shader Deck/AngelEyes ne compile pas (voir le journal).");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Caméra");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 2.8f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.07f, 0.066f, 0.09f);
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            camGo.tag = "MainCamera";

            new GameObject("Horloge d'encre").AddComponent<InkClock>();

            Material paper = MakeMaterial("Papier", "Deck/PaperBackground");
            Material angel = MakeMaterial("AngeAuxYeux", "Deck/AngelEyes");
            angel.SetFloat("_Aspect", 16f / 9f);
            angel.SetFloat("_Paper", 0f);
            angel.SetFloat("_T", 4.5f);
            EditorUtility.SetDirty(angel);

            Quad("Papier", paper, new Vector3(0f, 0f, 5f), new Vector3(10.2f, 5.75f, 1f), -10);
            GameObject quad = Quad("Ange aux yeux", angel, Vector3.zero, new Vector3(9f, 9f * 9f / 16f, 1f), 0);
            var loop = quad.AddComponent<AngelLoop>();
            loop.target = quad.GetComponent<Renderer>();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("Scène de l'ange créée : " + ScenePath);
        }

        [MenuItem("Deck/Capturer l'ange aux yeux")]
        public static void Capture()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Camera cam = Camera.main;
            var loop = Object.FindFirstObjectByType<AngelLoop>();
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../ArtDirection/vfx"));
            Directory.CreateDirectory(outDir);
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            for (int i = 0; i < Times.Length; i++)
            {
                float t = Times[i];
                Shader.SetGlobalFloat("_InkStep", Mathf.Floor(t * 12f) / 12f);
                loop.enabled = false;
                loop.SetTime(t);
                cam.aspect = 16f / 9f;
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                tex.Apply();
                RenderTexture.active = null;
                cam.targetTexture = null;
                string file = Path.Combine(outDir, "ange_" + (i + 1) + ".png");
                File.WriteAllBytes(file, tex.EncodeToPNG());
                Debug.Log("Capture écrite : " + file + " (t = " + t + " s)");
            }
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
        }

        /// <summary>Écrit dans le journal les erreurs et avertissements de compilation du shader.</summary>
        public static bool ReportShader(string name)
        {
            Shader shader = Shader.Find(name);
            if (shader == null) { Debug.LogError("Shader introuvable : " + name); return false; }
            bool ok = true;
            foreach (ShaderMessage m in ShaderUtil.GetShaderMessages(shader))
            {
                string line = "[" + name + "] " + m.severity + " ligne " + m.line + " : " + m.message + " " + m.messageDetails;
                if (m.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error) { ok = false; Debug.LogError(line); }
                else Debug.LogWarning(line);
            }
            if (ShaderUtil.ShaderHasError(shader)) ok = false;
            Debug.Log("[" + name + "] compilation " + (ok ? "OK" : "EN ÉCHEC"));
            return ok;
        }

        private static Material MakeMaterial(string name, string shaderName)
        {
            string path = Root + "/Materials/" + name + ".mat";
            Shader shader = Shader.Find(shaderName);
            if (shader == null) throw new System.InvalidOperationException("Shader introuvable : " + shaderName);
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) { existing.shader = shader; return existing; }
            var material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static GameObject Quad(string name, Material material, Vector3 position, Vector3 scale, int order)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go;
        }
    }
}
