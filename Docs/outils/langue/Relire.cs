using System;
using System.IO;
using System.Linq;
using Deck.Rules;

/// <summary>
/// « -- relire textes.txt dossier » : ce que le jeu affiche pour chaque texte français du fichier (un par ligne, « \n » pour un retour), dans les sept langues.
/// Un fichier par langue dans le dossier : le français, une tabulation, le texte affiché. Dix secondes pour dix mille textes.
/// À faire avant et après un changement de Loc.cs ou des tables : « diff » montre alors tout ce qu'il change, et rien d'autre.
/// </summary>
internal static class Relire
{
    internal static void Run(string texts, string dir)
    {
        string Table(string lang) => File.ReadAllText("Unity/Assets/_Project/Resources/Loc/" + lang + ".txt");
        string[] all = File.ReadAllLines(texts).Select(s => s.Replace("\\n", "\n").Replace("\\t", "\t").Replace("\\\\", "\\")).ToArray();
        Directory.CreateDirectory(dir);
        foreach (string lang in Loc.Codes)
        {
            if (lang != Loc.French) Loc.Load(Table(lang), lang, lang == Loc.English ? null : Table(Loc.English));
            Loc.SetLanguage(lang);
            File.WriteAllLines(Path.Combine(dir, lang + ".txt"), all.Select(s => Loc.Escape(s) + "\t" + Loc.Escape(Loc.T(s))));
        }
        Console.WriteLine(all.Length + " textes, " + Loc.Codes.Length + " langues, dans " + dir);
    }
}
