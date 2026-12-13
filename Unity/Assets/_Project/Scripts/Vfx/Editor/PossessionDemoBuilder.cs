using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Deck.Vfx.Editor
{
    /// <summary>
    /// Scène de démonstration de la cinématique « la possession » (shader Deck/Possession), en boucle, plein cadre 16:9.
    /// -executeMethod Deck.Vfx.Editor.PossessionDemoBuilder.Build
    /// -executeMethod Deck.Vfx.Editor.PossessionDemoBuilder.Capture   (sans -nographics : il faut le GPU)
    /// </summary>
    public static class PossessionDemoBuilder
    {
        private const string Root = "Assets/_Project";
        public const string ScenePath = Root + "/Scenes/Possession.unity";
        public const string MaterialPath = Root + "/Materials/Possession.mat";
        public const string ArtDir = Root + "/Art/Cinematics/";
        private const float OrthoSize = 2.5f;

        /// <summary>Le matériau de la cinématique (créé s'il manque), avec la planche des héros et la phrase du traître.</summary>
        public static Material EnsureMaterial()
        {
            Shader shader = Shader.Find("Deck/Possession");
            if (shader == null) throw new System.InvalidOperationException("Shader introuvable : Deck/Possession");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, MaterialPath);
            }
            mat.shader = shader;
            mat.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(ArtDir + "atlas_heros.png"));
            mat.SetTexture("_TextTex", AssetDatabase.LoadAssetAtPath<Texture2D>(ArtDir + "texte_sort.png"));
            mat.SetFloat("_Aspect", 16f / 9f);
            mat.SetFloat("_Reveal", 1f);
            mat.SetFloat("_Chosen", 2f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        [MenuItem("Deck/Créer la scène de la possession")]
        public static void Build()
        {
            Directory.CreateDirectory(Root + "/Scenes");
            Directory.CreateDirectory(Root + "/Materials");
            if (!AngelDemoBuilder.ReportShader("Deck/Possession")) throw new System.InvalidOperationException("Le shader Deck/Possession ne compile pas (voir le journal).");

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Caméra");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = OrthoSize;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.07f, 0.066f, 0.09f);
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            camGo.tag = "MainCamera";

            new GameObject("Horloge d'encre").AddComponent<InkClock>();

            Material mat = EnsureMaterial();
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Possession";
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.localScale = new Vector3(OrthoSize * 2f * 16f / 9f, OrthoSize * 2f, 1f);
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            var cine = quad.AddComponent<PossessionCinematic>();
            cine.target = renderer;
            cine.chosen = 2;
            cine.loop = true;
            cine.playOnEnable = true;
            cine.traitorText = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtDir + "texte_sort.png");
            cine.loyalText = AssetDatabase.LoadAssetAtPath<Texture2D>(ArtDir + "texte_loyal.png");

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("Scène de la possession créée : " + ScenePath);
        }

        [MenuItem("Deck/Capturer la possession")]
        public static void Capture()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Camera cam = Camera.main;
            var cine = Object.FindFirstObjectByType<PossessionCinematic>();
            cine.enabled = false;
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../ArtDirection/vfx"));
            Directory.CreateDirectory(outDir);
            Shot(cam, cine, 3.0f, 2, true, Path.Combine(outDir, "possession_1.png"));
            Shot(cam, cine, 6.0f, 2, true, Path.Combine(outDir, "possession_2.png"));
            Shot(cam, cine, 8.0f, 2, true, Path.Combine(outDir, "possession_3.png"));
            Shot(cam, cine, 8.0f, 1, true, Path.Combine(outDir, "possession_crapaud.png"));
            Shot(cam, cine, 7.5f, 2, false, Path.Combine(outDir, "possession_loyal.png"));
        }

        /// <summary>
        /// Les yeux de Melchisédech sur chacun des six héros (retour de Loïc du 13 décembre : « pourquoi un seul œil ? », sur le Chien) :
        /// une planche composée comme à une table qui a ce héros (GreyboxUI.CinemaAtlas), le héros à une place différente à chaque fois,
        /// la séquence figée à 8 s. Écrit ArtDirection/vfx/possession_yeux_&lt;héros&gt;.png. Sans -nographics (il faut le GPU).
        /// -executeMethod Deck.Vfx.Editor.PossessionDemoBuilder.CaptureEyes
        /// </summary>
        [MenuItem("Deck/Capturer les yeux de la possession")]
        public static void CaptureEyes()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Camera cam = Camera.main;
            var cine = Object.FindFirstObjectByType<PossessionCinematic>();
            cine.enabled = false;
            Material mat = cine.target != null ? cine.target.sharedMaterial : null;
            if (mat == null) throw new System.InvalidOperationException("La scène de la possession n'a pas de matériau.");
            Texture keep = mat.GetTexture("_MainTex");
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../ArtDirection/vfx"));
            Directory.CreateDirectory(outDir);
            string[] heroes = { "rat", "crapaud", "hibou", "serpent", "poisson", "chien" };
            var atlas = new RenderTexture(2048, 800, 0, RenderTextureFormat.ARGB32) { name = "Planche des yeux", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            try
            {
                for (int h = 0; h < heroes.Length; h++)
                {
                    int slot = h % 4;
                    var order = new string[4];
                    order[slot] = heroes[h];
                    int k = 0;
                    foreach (string o in heroes)
                    {
                        if (o == heroes[h]) continue;
                        while (k < 4 && order[k] != null) k++;
                        if (k >= 4) break;
                        order[k] = o;
                    }
                    RenderTexture prev = RenderTexture.active;
                    RenderTexture.active = atlas;
                    GL.Clear(false, true, new Color(0.94f, 0.9f, 0.82f));
                    GL.PushMatrix();
                    GL.LoadPixelMatrix(0, 2048, 800, 0);
                    for (int i = 0; i < 4; i++)
                    {
                        Texture2D card = HeroCard(order[i]);
                        if (card != null) Graphics.DrawTexture(new Rect(i * 512, 0, 512, 800), card);
                    }
                    GL.PopMatrix();
                    RenderTexture.active = prev;
                    mat.SetTexture("_MainTex", atlas);
                    cine.slots = order;
                    Shot(cam, cine, 8.0f, slot, true, Path.Combine(outDir, "possession_yeux_" + heroes[h] + ".png"));
                    Debug.Log("[YEUX] " + heroes[h] + " à la place " + slot + " (" + string.Join(",", order) + ") : œil de " + cine.ChosenHero);
                }
            }
            finally
            {
                mat.SetTexture("_MainTex", keep);
                cine.slots = null;
                Object.DestroyImmediate(atlas);
            }
        }

        /// <summary>La carte d'un héros, comme GreyboxArt.HeroCard : les quatre d'entrée dans Art/Placeholders, les deux à débloquer dans Resources/Heroes.</summary>
        private static Texture2D HeroCard(string id)
        {
            string path = id == "poisson" || id == "chien" ? Root + "/Resources/Heroes/carte_" + id + ".png" : Root + "/Art/Placeholders/carte_" + id + ".png";
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static void Shot(Camera cam, PossessionCinematic cine, float t, int chosen, bool traitor, string file)
        {
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            Shader.SetGlobalFloat("_InkStep", Mathf.Floor(t * 12f) / 12f);
            cine.Show(t, chosen, traitor);
            cam.aspect = 16f / 9f;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            File.WriteAllBytes(file, tex.EncodeToPNG());
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Debug.Log("Capture écrite : " + file + " (t = " + t + " s, carte " + chosen + (traitor ? ", traître" : ", loyal") + ")");
        }
    }
}
