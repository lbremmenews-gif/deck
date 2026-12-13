using System.IO;
using System.Linq;
using Deck.UI;
using Deck.UI.Editor;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Deck.Net.Editor
{
    /// <summary>
    /// Scène du jeu en ligne (accueil, salon, partie) et build Windows.
    /// -executeMethod Deck.Net.Editor.NetSceneBuilder.Build
    /// -executeMethod Deck.Net.Editor.NetSceneBuilder.BuildWindows
    /// </summary>
    public static class NetSceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Reseau.unity";
        private const string PrefabDir = "Assets/_Project/Prefabs";
        private const string TablePath = PrefabDir + "/Table.prefab";
        private const string ListPath = PrefabDir + "/PrefabsReseau.asset";
        public const string BuildExe = @"C:\Users\lbrem\claude\deck\Build\Melchisedec.exe";

        [MenuItem("Deck/Créer la scène du jeu en ligne")]
        public static void Build()
        {
            Directory.CreateDirectory(PrefabDir);

            // Le préfabriqué de la table : un objet réseau, créé par l'hôte au démarrage.
            var tableGo = new GameObject("Table");
            tableGo.AddComponent<NetworkObject>();
            tableGo.AddComponent<NetTable>();
            GameObject table = PrefabUtility.SaveAsPrefabAsset(tableGo, TablePath);
            Object.DestroyImmediate(tableGo);

            var list = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(ListPath);
            if (list == null)
            {
                list = ScriptableObject.CreateInstance<NetworkPrefabsList>();
                AssetDatabase.CreateAsset(list, ListPath);
            }
            if (!list.Contains(table)) list.Add(new NetworkPrefab { Prefab = table });
            EditorUtility.SetDirty(list);
            AssetDatabase.SaveAssets();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera cam = GreyboxSceneBuilder.MakeCamera();
            GreyboxSceneBuilder.MakeEventSystem();

            var netGo = new GameObject("NetworkManager");
            var nm = netGo.AddComponent<NetworkManager>();
            var utp = netGo.AddComponent<UnityTransport>();
            nm.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = utp,
                EnableSceneManagement = false, // une seule scène : seuls les objets réseau créés par l'hôte comptent
                ConnectionApproval = false,
            };
            nm.NetworkConfig.Prefabs.NetworkPrefabsLists.Add(list);

            var gameGo = new GameObject("Jeu en ligne");
            var online = gameGo.AddComponent<OnlineGame>();
            online.uiCamera = cam;
            online.art = GreyboxSceneBuilder.MakeArt(gameGo);
            online.tablePrefab = table;

            EditorSceneManager.SaveScene(scene, ScenePath);
            SetBuildScenes();
            Debug.Log("Scène du jeu en ligne créée : " + ScenePath);
        }

        public static void SetBuildScenes()
        {
            string[] order = { ScenePath, GreyboxSceneBuilder.ScenePath, "Assets/_Project/Scenes/VfxDemo.unity", "Assets/_Project/Scenes/AngelDemo.unity" };
            EditorBuildSettings.scenes = order.Where(File.Exists).Select(p => new EditorBuildSettingsScene(p, true)).ToArray();
        }

        [MenuItem("Deck/Construire le jeu pour Windows")]
        public static void BuildWindows()
        {
            SetBuildScenes();
            PlayerSettings.productName = "Melchisedec";
            PlayerSettings.runInBackground = true; // deux fenêtres sur le même PC continuent de tourner
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; // plein écran par défaut (Alt+Entrée pour une fenêtre)
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.visibleInBackground = true;
            Directory.CreateDirectory(Path.GetDirectoryName(BuildExe));
            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = BuildExe,
                target = BuildTarget.StandaloneWindows64,
                // Données du jeu rangées compressées (LZ4 haute compression) dans Melchisedec_Data/data.unity3d, décompressées
                // à la lecture : sans aucune perte, le dossier du jeu passe d'environ 4 Go à environ 2 Go (images en aplats et
                // planches d'animation très compressibles). Les films de StreamingAssets restent des fichiers à part (13 déc., « jeu trop lourd »).
                options = BuildOptions.CompressWithLz4HC,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log("[BUILD] " + report.summary.result + " · " + report.summary.totalErrors + " erreur(s) · " + (report.summary.totalSize / (1024 * 1024)) + " Mo · " + BuildExe);
            if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }
    }
}
