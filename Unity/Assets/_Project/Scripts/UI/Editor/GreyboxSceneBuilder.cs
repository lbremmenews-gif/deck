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
            controller.art = MakeArt(game);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("Scène greybox créée : " + ScenePath);
        }

        private const string ArtDir = "Assets/_Project/Art/Placeholders/";

        /// <summary>Les images et matériaux de la DA, reliés à la scène (ils seront donc inclus dans les builds).</summary>
        public static GreyboxArt MakeArt(GameObject host)
        {
            var art = host.AddComponent<GreyboxArt>();
            art.paper = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Papier.mat");
            art.vfx = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/EffetPouvoir.mat");
            const string inkPath = "Assets/_Project/Materials/CarteInterface.mat";
            Material ink = AssetDatabase.LoadAssetAtPath<Material>(inkPath);
            if (ink == null)
            {
                ink = new Material(Shader.Find("Deck/CardInk"));
                AssetDatabase.CreateAsset(ink, inkPath);
            }
            art.cardInk = ink;
            Texture2D T(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(ArtDir + "carte_" + n + ".png");
            art.rat = T("rat"); art.crapaud = T("crapaud"); art.hibou = T("hibou"); art.serpent = T("serpent");
            art.gabriel = T("gabriel"); art.roue = T("roue"); art.seraphin = T("seraphin"); art.cherubin = T("cherubin");
            art.melchisedech = T("melchisedech"); art.possede = T("possede");
            art.flips = new[] { "rat", "crapaud", "hibou", "serpent", "gabriel", "roue", "seraphin", "cherubin", "melchisedech", "possede" }
                .Select(n => AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Art/Cards/flip_" + n + ".png")).Where(t => t != null).ToArray();
            art.possession = Deck.Vfx.Editor.PossessionDemoBuilder.EnsureMaterial();
            art.possessionTextTraitor = AssetDatabase.LoadAssetAtPath<Texture2D>(Deck.Vfx.Editor.PossessionDemoBuilder.ArtDir + "texte_sort.png");
            art.possessionTextLoyal = AssetDatabase.LoadAssetAtPath<Texture2D>(Deck.Vfx.Editor.PossessionDemoBuilder.ArtDir + "texte_loyal.png");
            if (art.flips.Length < 10) Debug.LogWarning("Planches d'animation manquantes : " + art.flips.Length + "/10.");
            if (art.paper == null || art.vfx == null || art.possede == null || art.rat == null) Debug.LogWarning("Certaines images ou matériaux de la DA sont introuvables.");
            return art;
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
            Render(controller.uiCamera, "../ArtDirection/greybox/traitre_revelation.png");
            controller.Ui.MarkRevealSeen(traitor);
            int loyal = auth.Players.First(p => p != traitor);
            // Image figée d'une action : la carte du héros loyal frappe (0,9 s après le début), l'effet est calé dessus ;
            // la première carte ennemie est en pleine attaque.
            string loyalHero = auth.ViewFor(loyal).className;
            controller.Ui.StartAttack(loyalHero, 0.9f);
            PlayerView tv = auth.ViewFor(traitor);
            if (tv.monsters.Count > 0) controller.Ui.StartAttack("m:" + tv.monsters[0].name, 0.55f);
            controller.Ui.ShowVfx(loyalHero, 0.9f + GreyboxUI.VfxLead);
            Render(controller.uiCamera, "../ArtDirection/greybox/local_traitre.png");
            controller.Ui.ClearVfx();
            controller.SelectSeat(loyal);
            Render(controller.uiCamera, "../ArtDirection/greybox/local_loyal.png");

            if (controller.AdvanceUntil(loyal, v => v.phase == "Reward" && v.rewardPending))
                Render(controller.uiCamera, "../ArtDirection/greybox/choix_recompense.png");
            else Debug.LogWarning("Écran de récompense non atteint.");
            if (controller.AdvanceUntil(loyal, v => (v.phase == "PathChoice" && v.pathPending) || (v.phase == "Event" && v.eventPending)))
                Render(controller.uiCamera, "../ArtDirection/greybox/choix_chemin.png");
            else Debug.LogWarning("Écran de chemin non atteint.");

            // La cinématique de la possession dans l'interface, figée (traître puis loyal).
            Shader.SetGlobalFloat("_InkStep", 8f);
            controller.SelectSeat(traitor);
            controller.Ui.PlayCinematic(PossessionPlan.For(auth.ViewFor(traitor)), 8.0f, false);
            Render(controller.uiCamera, "../ArtDirection/greybox/cinematique_traitre.png");
            controller.SelectSeat(loyal);
            controller.Ui.PlayCinematic(PossessionPlan.For(auth.ViewFor(loyal)), 7.5f, false);
            Render(controller.uiCamera, "../ArtDirection/greybox/cinematique_loyal.png");
            controller.Ui.ResetForNewGame();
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
