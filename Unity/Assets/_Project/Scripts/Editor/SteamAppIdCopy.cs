using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Deck.EditorTools
{
    /// <summary>
    /// Après chaque build Windows : recopie Unity/steam_appid.txt à côté de Melchisedec.exe. Sans ce fichier, un jeu lancé hors de Steam
    /// (le zip des bêta-testeurs) ne trouve pas Steam. Il contient 480 (l'application d'essai de Valve) tant que Loïc n'a pas sa page
    /// Steamworks ; ensuite son vrai numéro (et UI/SteamService.RealAppId). Un jeu vendu sur Steam, lancé par Steam, n'en a plus besoin.
    /// </summary>
    public sealed class SteamAppIdCopy : IPostprocessBuildWithReport
    {
        public int callbackOrder => 100;

        public void OnPostprocessBuild(BuildReport report)
        {
            BuildTarget t = report.summary.platform;
            if (t != BuildTarget.StandaloneWindows64 && t != BuildTarget.StandaloneWindows && t != BuildTarget.StandaloneLinux64) return;
            string src = Path.Combine(Directory.GetCurrentDirectory(), "steam_appid.txt");
            if (!File.Exists(src)) { Debug.LogWarning("[STEAM] steam_appid.txt absent du projet : le jeu fabriqué ne verra pas Steam hors de Steam."); return; }
            string dir = Path.GetDirectoryName(report.summary.outputPath);
            if (string.IsNullOrEmpty(dir)) return;
            File.Copy(src, Path.Combine(dir, "steam_appid.txt"), true);
            Debug.Log("[STEAM] steam_appid.txt recopié dans " + dir);
        }
    }
}
