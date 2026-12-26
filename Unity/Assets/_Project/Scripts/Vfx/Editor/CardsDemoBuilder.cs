using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Deck.Vfx.Editor
{
    /// <summary>
    /// Scène des 10 cartes animées sur fond papier, qui attaquent chacune à leur tour.
    /// -executeMethod Deck.Vfx.Editor.CardsDemoBuilder.Build
    /// -executeMethod Deck.Vfx.Editor.CardsDemoBuilder.Capture   (sans -nographics)
    /// </summary>
    public static class CardsDemoBuilder
    {
        private const string Root = "Assets/_Project";
        public const string ScenePath = Root + "/Scenes/CartesAnimees.unity";
        public static readonly string[] Names = { "rat", "crapaud", "hibou", "serpent", "possede", "gabriel", "roue", "seraphin", "cherubin", "melchisedech" };

        /// <summary>Matériau CardInk réglé pour la planche d'une carte (partagé par la démo et l'interface).</summary>
        public static Material FlipMaterial(string name)
        {
            Directory.CreateDirectory(Root + "/Materials");
            string path = Root + "/Materials/Flip_" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Deck/CardInk"));
                AssetDatabase.CreateAsset(mat, path);
            }
            // planches rangées dans Resources/CardFlips depuis le 13 décembre (« jeu trop lourd ») ; Art/Cards avant
            mat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Resources/CardFlips/flip_" + name + ".png")
                ?? AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/Cards/flip_" + name + ".png");
            mat.SetFloat("_Cols", CardFlipbook.Columns);
            mat.SetFloat("_Rows", CardFlipbook.Rows);
            mat.SetFloat("_Frame", 0);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        [MenuItem("Deck/Créer la scène des cartes animées")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Caméra");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 3.7f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.07f, 0.066f, 0.09f);
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            camGo.tag = "MainCamera";
            new GameObject("Horloge d'encre").AddComponent<InkClock>();

            Material paper = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Papier.mat");
            Quad("Papier", paper, new Vector3(0, 0, 5), new Vector3(13.6f, 7.6f, 1), -10);

            var director = new GameObject("Mise en scène").AddComponent<CardsDemoDirector>();
            var cards = new CardFlipbook[Names.Length];
            const float h = 3.25f, w = h * 0.64f; // carré 20 % plus grand que la carte (ombre)
            for (int i = 0; i < Names.Length; i++)
            {
                int col = i % 5, row = i / 5;
                var go = Quad("Carte " + Names[i], FlipMaterial(Names[i]), new Vector3((col - 2) * 2.5f, row == 0 ? 1.75f : -1.75f, 0), new Vector3(w, h, 1), 0);
                var fb = go.AddComponent<CardFlipbook>();
                fb.meshTarget = go.GetComponent<Renderer>();
                fb.idleOffset = i * 5;
                cards[i] = fb;
            }
            director.cards = cards;
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("Scène des cartes animées créée : " + ScenePath);
        }

        public static void Capture()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var cards = Object.FindFirstObjectByType<CardsDemoDirector>().cards;
            // 1) Repos : chaque carte à une image différente de sa boucle.
            for (int i = 0; i < cards.Length; i++) cards[i].SetFrame((i * 5) % CardFlipbook.IdleFrames);
            Render("cartes_animees_1.png", 0.25f);
            // 2) Action : plusieurs cartes en plein coup (image du coup et juste après), les autres au repos.
            for (int i = 0; i < cards.Length; i++) cards[i].SetFrame((i * 5) % CardFlipbook.IdleFrames);
            Set(cards, "crapaud", CardFlipbook.HitFrame);
            Set(cards, "seraphin", CardFlipbook.HitFrame + 2);
            Set(cards, "rat", CardFlipbook.HitFrame + 4);
            Set(cards, "melchisedech", CardFlipbook.HitFrame + 1);
            Set(cards, "gabriel", CardFlipbook.HitFrame - 3);
            Render("cartes_animees_2.png", 0.5f);
        }

        private static void Set(CardFlipbook[] cards, string name, int frame)
        {
            int i = System.Array.IndexOf(Names, name);
            if (i >= 0 && i < cards.Length) cards[i].SetFrame(frame);
        }

        private static void Render(string fileName, float inkStep)
        {
            Camera cam = Camera.main;
            Shader.SetGlobalFloat("_InkStep", inkStep);
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../ArtDirection/vfx"));
            Directory.CreateDirectory(dir);
            var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            cam.aspect = 16f / 9f;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            File.WriteAllBytes(Path.Combine(dir, fileName), tex.EncodeToPNG());
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Debug.Log("Capture écrite : " + fileName);
        }

        private static GameObject Quad(string name, Material material, Vector3 position, Vector3 scale, int order)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.position = position;
            go.transform.localScale = scale;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.sortingOrder = order;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            return go;
        }
    }
}
