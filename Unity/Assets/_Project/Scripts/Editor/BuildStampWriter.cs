using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace Deck.EditorTools
{
    /// <summary>
    /// Juste avant de fabriquer le jeu : écrit la date et l'heure dans Assets/_Project/Resources/build.txt.
    /// C'est le tampon de version (Deck.Net.BuildStamp) : l'hôte et ses invités doivent avoir le même pour jouer ensemble,
    /// et l'écran d'accueil l'affiche en petit.
    /// </summary>
    public sealed class BuildStampWriter : IPreprocessBuildWithReport
    {
        public const string Path = "Assets/_Project/Resources/build.txt";

        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report)
        {
            File.WriteAllText(Path, DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            AssetDatabase.ImportAsset(Path);
        }
    }
}
