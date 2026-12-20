using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Xunit;

namespace Deck.Rules.Tests
{
    /// <summary>
    /// Des phrases complètes, même quand on raccourcit. Retour de Loïc du 20 décembre devant la carte Gonflement
    /// (« Ce tour, qui te frappe subit 3. ») : « il manque des mots genre CELUI qui te frappe ». Puis la bulle du Conclave
    /// (« À égalité, il reste. », sans dire qui reste).
    ///
    /// L'essai lit toutes les chaînes écrites dans les règles (Prototype/Rules) et dans les écrans Unity (Scripts/UI), commentaires
    /// exclus, et refuse les tournures tronquées les plus fréquentes :
    ///   - une relative sans antécédent : « qui te frappe subit 3 », « Qui le reçoit perd… », « blesse qui le frappe »,
    ///     « la carte de qui tu crois possédé » (écrire « celui qui », « celui que ») ; les vraies questions (« À qui le donner ? »)
    ///     et les interrogatives indirectes (« on saura qui », « jamais qui ») restent permises ;
    ///   - une règle en style télégraphique : « Égalité : rien. », « Gagné : … Perdu : … », « Compte comme… » sans sujet,
    ///     « À égalité, il reste. ».
    /// Les cartes gardent leurs abréviations de jeu (« 12 Armure. », « Pioche 2. », « Coûte 1 de moins. ») : ce sont des ordres
    /// ou des chiffres, pas des phrases coupées.
    /// </summary>
    public class PhrasesCompletesTests
    {
        private static readonly (string why, Regex re)[] Tronquees =
        {
            ("relative sans antécédent en début de phrase (écrire « Celui qui »)",
                new Regex(@"(?:^|[.!:»]\s+)Qui (?:te|le|la|les|l'|lui|leur|donne|frappe|tient|reçoit|touche|bat|a)\b(?![^?]*\?)")),
            ("relative sans antécédent après une virgule ou deux-points (écrire « celui qui »)",
                new Regex(@"[,:;]\s+qui (?:te|le|la|les|l'|lui|leur)\s*(?:frappe|touche|tient|reçoit|jouera|joue|donne|bat|mord)\b(?![^?]*\?)")),
            ("relative sans antécédent après un verbe ou une préposition (écrire « celui qui »)",
                new Regex(@"(?:\b(?:à|pour) qui (?:frappe|bat|a le plus)\b|\b(?:blesse|mord|pique|punit) qui (?:te|le|la|les|l'))(?![^?]*\?)")),
            ("« de qui tu crois » (écrire « de celui que tu crois »)",
                new Regex(@"\bde qui tu\b")),
            ("règle télégraphique (écrire une phrase : « En cas d'égalité, … », « Si tu gagnes, … »)",
                new Regex(@"(?:^|[.!]\s+)(?:Égalité|Gagné|Perdu|Tenir|Lâcher) : ")),
            ("verbe sans sujet (« Ton vote compte comme… »)",
                new Regex(@"(?:^|[.!]\s+)Compte comme\b")),
            ("« il reste » sans dire qui (« le Chef actuel garde sa place »)",
                new Regex(@"égalité, il reste\b", RegexOptions.IgnoreCase)),
            ("déclencheur suivi de deux-points sans verbe (écrire « Au début de chaque combat, gagne 8 Armure. »)",
                new Regex(@"(?:^|[.!]\s+)(?:Au début de (?:chaque|ton) (?:combat|tour)|Au premier tour de chaque combat|À la fin de ton tour|Quand un ange tombe|Après chaque [^:.,""]{1,40}|Tous les \d+ tours|Au prochain tour|En fin de tour|Chaque fois qu(?:e |')[^:.,""]{1,60}) : ")),
            ("« sur la pioche » (écrire « dans la pioche »)",
                new Regex(@"\bsur (?:la|sa) pioche\b")),
            ("« les annonces tombent » (écrire « les annonces ne valent plus rien »)",
                new Regex(@"annonces tombent\b", RegexOptions.IgnoreCase)),
        };

        private static string Racine()
        {
            for (DirectoryInfo d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
                if (Directory.Exists(Path.Combine(d.FullName, "Prototype", "Rules"))) return d.FullName;
            return null;
        }

        /// Les chaînes d'un fichier C#, sans les commentaires (// et /* */). Assez simple pour ce dépôt : pas de chaînes @"…" multilignes.
        private static IEnumerable<(int line, string text)> Chaines(string src)
        {
            int line = 1, i = 0, n = src.Length;
            while (i < n)
            {
                char ch = src[i];
                if (ch == '\n') { line++; i++; continue; }
                if (ch == '/' && i + 1 < n && src[i + 1] == '/') { while (i < n && src[i] != '\n') i++; continue; }
                if (ch == '/' && i + 1 < n && src[i + 1] == '*')
                {
                    i += 2;
                    while (i + 1 < n && !(src[i] == '*' && src[i + 1] == '/')) { if (src[i] == '\n') line++; i++; }
                    i += 2; continue;
                }
                if (ch == '\'')
                {
                    // caractère : 'x' ou '\x'
                    if (i + 2 < n && src[i + 1] == '\\') { int j = src.IndexOf('\'', i + 3); i = j < 0 ? n : j + 1; }
                    else i = Math.Min(n, i + 3);
                    continue;
                }
                if (ch == '"')
                {
                    bool verbatim = i > 0 && src[i - 1] == '@';
                    var sb = new StringBuilder(); int start = line; i++;
                    while (i < n)
                    {
                        char c = src[i];
                        if (verbatim && c == '"' && i + 1 < n && src[i + 1] == '"') { sb.Append('"'); i += 2; continue; }
                        if (!verbatim && c == '\\' && i + 1 < n) { char e = src[i + 1]; sb.Append(e == 'n' ? '\n' : e); i += 2; continue; }
                        if (c == '"') { i++; break; }
                        if (c == '\n') line++;
                        sb.Append(c); i++;
                    }
                    yield return (start, sb.ToString());
                    continue;
                }
                i++;
            }
        }

        [Fact]
        public void Aucune_phrase_tronquee_dans_les_textes_du_jeu()
        {
            string root = Racine();
            Assert.NotNull(root);
            var dirs = new[] { Path.Combine(root, "Prototype", "Rules"), Path.Combine(root, "Unity", "Assets", "_Project", "Scripts", "UI") };
            var bad = new List<string>();
            int seen = 0;
            foreach (string dir in dirs.Where(Directory.Exists))
                foreach (string f in Directory.GetFiles(dir, "*.cs", SearchOption.AllDirectories))
                {
                    string sep = Path.DirectorySeparatorChar.ToString();
                    if (f.Contains(sep + "obj" + sep) || f.Contains(sep + "bin" + sep)) continue;
                    if (Path.GetFileName(f).Contains("Test")) continue;   // les journaux des essais au clic ne sont pas lus par les joueurs
                    foreach (var (line, text) in Chaines(File.ReadAllText(f)))
                    {
                        if (text.Length < 8 || !text.Contains(' ')) continue;
                        seen++;
                        foreach (var (why, re) in Tronquees)
                            if (re.IsMatch(text)) bad.Add(Path.GetFileName(f) + ":" + line + " : " + why + " : « " + text + " »");
                    }
                }
            Assert.True(seen > 3000, "trop peu de chaînes lues (" + seen + ") : le dossier des sources a-t-il bougé ?");
            Assert.True(bad.Count == 0, "Phrases tronquées :\n" + string.Join("\n", bad));
        }

        [Theory]
        [InlineData("{0} Armure. Ce tour, qui te frappe subit 3.")]
        [InlineData("Qui le reçoit perd ")]
        [InlineData("Lion : blesse qui le frappe.")]
        [InlineData("la moitié de chaque coup revient à qui frappe.")]
        [InlineData("Clique la carte de qui tu crois possédé.")]
        [InlineData("Égalité : rien.")]
        [InlineData("Le Conclave : on y revote. À égalité, il reste.")]
        [InlineData("Compte comme « Fouiller ».")]
        [InlineData("Au début de chaque combat : 8 Armure.")]
        [InlineData("Chaque fois qu'un ange te blesse : +2 Force.")]
        [InlineData("Un Stigmate sur la pioche d'un héros.")]
        [InlineData("Les annonces tombent, le Chef relit la boule.")]
        public void Le_controle_reconnait_les_tournures_tronquees(string text)
        {
            Assert.Contains(Tronquees, t => t.re.IsMatch(text));
        }

        [Theory]
        [InlineData("{0} Armure. Ce tour, celui qui te frappe subit 3.")]
        [InlineData("Un autre Atout : « La Braise ». À qui le donner ?")]
        [InlineData("On saura combien, jamais qui.")]
        [InlineData("La table saura qui l'a achetée.")]
        [InlineData("Il punit qui il veut.")]
        [InlineData("En cas d'égalité, le Chef actuel garde sa place.")]
        [InlineData("Ton vote compte comme « Fouiller », mais chacun perd 7 PV.")]
        [InlineData("Au début de chaque combat, gagne 8 Armure.")]
        [InlineData("Après chaque Porte, le tribunal vote : s'il est démasqué, il tombe.")]
        public void Le_controle_laisse_passer_les_phrases_completes(string text)
        {
            Assert.DoesNotContain(Tronquees, t => t.re.IsMatch(text));
        }
    }
}
