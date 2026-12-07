using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Deck.EditorTools
{
    /// <summary>
    /// Le moteur de règles a une seule source : Prototype/Rules (testée avec dotnet test).
    /// Ce menu recopie cette source dans Assets/_Project/Scripts/Rules. Ne modifie jamais la copie à la main.
    /// Équivalent hors Unity : Tools/SyncRules.ps1.
    /// </summary>
    public static class RulesSync
    {
        private static readonly string[] Folders = { "Definitions", "Runtime", "Content", "Bots" };
        private const string Destination = "Assets/_Project/Scripts/Rules";

        [MenuItem("Deck/Resynchroniser le moteur de règles depuis Prototype")]
        public static void Sync()
        {
            string source = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Prototype/Rules"));
            string dest = Path.GetFullPath(Path.Combine(Application.dataPath, "../" + Destination));
            if (!Directory.Exists(source)) { Debug.LogError("Source introuvable : " + source); return; }
            int copied = 0, removed = 0;
            foreach (string folder in Folders)
            {
                string from = Path.Combine(source, folder), to = Path.Combine(dest, folder);
                Directory.CreateDirectory(to);
                var wanted = Directory.Exists(from) ? Directory.GetFiles(from, "*.cs", SearchOption.AllDirectories) : new string[0];
                foreach (string file in wanted)
                {
                    string target = Path.Combine(to, file.Substring(from.Length + 1));
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    if (!File.Exists(target) || File.ReadAllText(target) != File.ReadAllText(file)) { File.Copy(file, target, true); copied++; }
                }
                var keep = wanted.Select(f => f.Substring(from.Length + 1)).ToHashSet();
                foreach (string file in Directory.GetFiles(to, "*.cs", SearchOption.AllDirectories))
                {
                    if (keep.Contains(file.Substring(to.Length + 1))) continue;
                    File.Delete(file);
                    if (File.Exists(file + ".meta")) File.Delete(file + ".meta");
                    removed++;
                }
            }
            string asmdef = Path.Combine(source, "Deck.Rules.asmdef");
            if (File.Exists(asmdef)) File.Copy(asmdef, Path.Combine(dest, "Deck.Rules.asmdef"), true);
            AssetDatabase.Refresh();
            Debug.Log("Moteur de règles resynchronisé : " + copied + " fichier(s) copié(s), " + removed + " supprimé(s).");
        }
    }
}
