using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Deck.Rules;

namespace Deck.Sim
{
    /// <summary>
    /// « notices dossier » : les notices du zip des amis, dans les sept langues. Chacune est le mode d'emploi (Docs/notices/langue.txt) suivi
    /// des pages de « Comment jouer » telles que le jeu les affiche : elles ne peuvent plus prendre de retard sur les règles.
    /// Dans un mode d'emploi, [[JOUER À PLUSIEURS]] devient le nom du bouton dans la langue, [[version]] le tampon écrit sur l'accueil, et [[bêta]]
    /// le titre de la page des nouveautés (« Bêta 15 · 26 décembre »).
    /// </summary>
    internal static class Notices
    {
        /// <summary>Noms sans accent ni lettre étrangère : un zip les rend tels quels partout.</summary>
        private static readonly (string lang, string file)[] Files =
        {
            (Loc.French, "LISEZ-MOI.txt"), (Loc.English, "README.txt"),
            (Loc.German, "README (DE ES IT RU ZH)/Deutsch.txt"), (Loc.Spanish, "README (DE ES IT RU ZH)/Espanol.txt"),
            (Loc.Italian, "README (DE ES IT RU ZH)/Italiano.txt"), (Loc.Russian, "README (DE ES IT RU ZH)/Russkiy.txt"),
            (Loc.Chinese, "README (DE ES IT RU ZH)/Zhongwen.txt"),
        };

        internal static int Go(string[] args)
        {
            if (args.Length == 0) { Console.WriteLine("Il manque le dossier où écrire les notices."); return 1; }
            string version = File.ReadAllText("Unity/Assets/_Project/Resources/build.txt").Trim();
            // la bêta la plus récente est en tête de la page des nouveautés
            string beta = Regex.Match(File.ReadAllText("Unity/Assets/_Project/Scripts/UI/TitleMenu.Notes.cs"), @"new Release\(""beta-\d+"", ""\d+"", ""(.+?)""").Groups[1].Value;
            if (beta == "") { Console.WriteLine("Le titre de la bêta est introuvable dans TitleMenu.Notes.cs."); return 1; }
            foreach (var (lang, file) in Files)
            {
                string path = Path.Combine(args[0], file);
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                // le Bloc-notes de Windows : des retours CRLF, et la marque UTF-8 pour le russe et le chinois
                File.WriteAllText(path, Text(lang, version, beta).Replace("\n", "\r\n"), new UTF8Encoding(true));
            }
            Console.WriteLine(Files.Length + " notices dans " + args[0] + ", " + beta + ", version " + version);
            return 0;
        }

        private static string Text(string lang, string version, string beta)
        {
            string Table(string l) => File.ReadAllText("Unity/Assets/_Project/Resources/Loc/" + l + ".txt");
            if (lang != Loc.French) Loc.Load(Table(lang), lang, lang == Loc.English ? null : Table(Loc.English));
            Loc.SetLanguage(lang);
            string guide = File.ReadAllText("Docs/notices/" + lang + ".txt").Replace("\r", "").Trim();
            guide = Regex.Replace(guide, @"\[\[(.+?)\]\]", m => m.Groups[1].Value == "version" ? version : Loc.T(m.Groups[1].Value == "bêta" ? beta : m.Groups[1].Value));
            var pages = Deck.Rules.Flow.ArcanaGame.CodexOf().howTo;
            return guide + "\n\n\n" + Loc.T("Comment jouer").ToUpperInvariant() + "\n\n"
                + string.Join("\n\n", pages.Select((p, i) => (i + 1) + ". " + Loc.T(p.title).ToUpperInvariant() + "\n" + Loc.T(p.text))) + "\n";
        }
    }
}
