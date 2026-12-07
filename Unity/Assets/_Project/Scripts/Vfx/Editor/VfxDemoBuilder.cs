using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Deck.Vfx.Editor
{
    /// <summary>
    /// Construit la scène de démonstration des effets : les 4 cartes provisoires côte à côte,
    /// chacune jouant son effet en boucle. Menu : Deck > Créer la scène de démo des effets.
    /// En ligne de commande : -executeMethod Deck.Vfx.Editor.VfxDemoBuilder.Build
    /// </summary>
    public static class VfxDemoBuilder
    {
        private const string Root = "Assets/_Project";
        private const string ScenePath = Root + "/Scenes/VfxDemo.unity";
        private static readonly string[] Cards = { "rat", "crapaud", "hibou", "serpent" };
        // Le carré d effet est 1,5 fois plus grand que le repère de l effet : marge pour les bords.
        private const float VfxExtent = 1.5f;

        [MenuItem("Deck/Créer la scène de démo des effets")]
        public static void Build()
        {
            Directory.CreateDirectory(Root + "/Scenes");
            Directory.CreateDirectory(Root + "/Materials");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Caméra");
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 2.6f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.07f, 0.066f, 0.09f);
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            camGo.tag = "MainCamera";

            new GameObject("Horloge d'encre").AddComponent<InkClock>();

            Material paper = MakeMaterial("Papier", "Deck/PaperBackground");
            Material vfx = MakeMaterial("EffetPouvoir", "Deck/PowerVfx");
            vfx.enableInstancing = true;
            vfx.SetFloat("_Extent", VfxExtent);
            EditorUtility.SetDirty(vfx);

            GameObject table = Quad("Table", paper, new Vector3(0f, 0f, 5f), new Vector3(19.2f, 5.4f, 1f), -10);

            for (int i = 0; i < Cards.Length; i++)
            {
                var slot = new GameObject("Carte " + Cards[i]);
                slot.transform.position = new Vector3((i - 1.5f) * 2.35f, 0f, 0f);

                Material cardMat = MakeMaterial("Carte_" + Cards[i], "Deck/CardInk");
                cardMat.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/Placeholders/carte_" + Cards[i] + ".png");
                EditorUtility.SetDirty(cardMat);

                // Le carré d'effet fait 2,3 unités de côté ; la carte y occupe 0,8 x 1,25 de son repère [-1, 1].
                const float size = 2.3f;
                GameObject back = Quad("Effet derrière", vfx, Vector3.zero, new Vector3(size * VfxExtent, size * VfxExtent, 1f), 0, slot.transform);
                GameObject card = Quad("Carte", cardMat, Vector3.zero, new Vector3(size * 0.40f * 1.2f, size * 0.625f * 1.2f, 1f), 1, slot.transform);
                GameObject front = Quad("Effet devant", vfx, Vector3.zero, new Vector3(size * VfxExtent, size * VfxExtent, 1f), 2, slot.transform);

                var player = slot.AddComponent<PowerVfxPlayer>();
                player.back = back.GetComponent<Renderer>();
                player.front = front.GetComponent<Renderer>();
                player.card = card.GetComponent<Renderer>();
                player.kind = (PowerVfxKind)i;
                player.loop = true;
            }

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("Scène de démo des effets créée : " + ScenePath);
        }

        private static Material MakeMaterial(string name, string shaderName)
        {
            string path = Root + "/Materials/" + name + ".mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find(shaderName);
            if (shader == null) throw new System.InvalidOperationException("Shader introuvable : " + shaderName);
            if (existing != null) { existing.shader = shader; return existing; }
            var material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static GameObject Quad(string name, Material material, Vector3 position, Vector3 scale, int order, Transform parent = null)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            if (parent != null) go.transform.SetParent(parent, false);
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
