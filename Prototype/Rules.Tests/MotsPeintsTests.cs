using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Les mots peints dans les images (pancartes, stands, noms des cartes), dans les six langues : Resources/Peints, posés par UI/LocArt.cs.
    /// Tout est écrit par Docs/outils/langue/peints/refaire.py (mode d'emploi : LISEZMOI.md, à côté).
    public class MotsPeintsTests
    {
        private static readonly string Root = Find();
        private static readonly string Tool = Path.Combine(Root, "Docs/outils/langue/peints"), Game = Path.Combine(Root, "Unity/Assets/_Project"), Out = Path.Combine(Game, "Resources/Peints");
        private const string Redo = " (passer python3 Docs/outils/langue/peints/refaire.py, voir LISEZMOI.md à côté)";

        public static IEnumerable<object[]> All => Loc.Codes.Where(c => c != Loc.French).Select(l => new object[] { l });

        private static string Find()
        {
            for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
                if (Directory.Exists(Path.Combine(d.FullName, "Docs/outils/langue/peints"))) return d.FullName;
            throw new DirectoryNotFoundException("Docs/outils/langue/peints");
        }

        private static List<string[]> Rows(string file) => File.ReadAllLines(file).Where(l => l.Length > 0 && l[0] != '#').Select(l => l.Split('\t')).ToList();

        private static void None(string what, IEnumerable<string> bad)
        {
            var l = bad.Distinct().ToList();
            Assert.True(l.Count == 0, l.Count + " " + what + " :\n" + string.Join("\n", l.Take(40)));
        }

        /// La largeur et la hauteur écrites en tête d'un fichier PNG.
        private static (int W, int H) SizeOf(string png)
        {
            byte[] b = new byte[24];
            using (FileStream f = File.OpenRead(png)) Assert.Equal(24, f.Read(b, 0, 24));
            int At(int i) => b[i] << 24 | b[i + 1] << 16 | b[i + 2] << 8 | b[i + 3];
            return (At(16), At(20));
        }

        [Fact]
        public void Chaque_mot_peint_a_ses_six_traductions()
        {
            var rows = Rows(Path.Combine(Tool, "mots.txt"));
            Assert.True(rows.Count > 300);
            None("lignes incomplètes dans mots.txt", rows.Where(r => r.Length < 7 || r.Length > 8 || r.Take(7).Any(c => c.Trim().Length == 0)).Select(r => string.Join(" | ", r)));
            None("mots en double dans mots.txt", rows.GroupBy(r => r[0]).Where(g => g.Count() > 1).Select(g => g.Key));
            bool Cyr(char c) => c >= '\u0400' && c < '\u0530';
            bool Han(char c) => c >= '\u3400' && c < '\ua000';
            None("mots dans le mauvais alphabet", rows.Where(r => r.Skip(1).Take(4).Any(c => c.Any(x => Cyr(x) || Han(x))) || r[5].Any(Han) || r[6].Any(Cyr)).Select(r => string.Join(" | ", r)));
            None("mots russes où traîne une lettre latine", rows.SelectMany(r => Regex.Matches(r[5], @"\p{L}+").Select(m => m.Value)).Where(w => w.Any(Cyr) && w.Any(c => !Cyr(c))));
        }

        [Theory, MemberData(nameof(All))]
        public void Chaque_morceau_tombe_dans_sa_planche_et_dans_son_image(string lang)
        {
            var size = new Dictionary<string, (int W, int H)>();
            foreach (string p in new[] { "a", "b" })
            {
                string png = Path.Combine(Out, lang + "_" + p + ".png");
                size[p] = SizeOf(png);
                Assert.True(size[p].W % 4 == 0 && size[p].H % 4 == 0 && size[p].W <= 2048 && size[p].H <= 2048, png + " : " + size[p] + ", or l'import d'Unity s'arrête à 2048");
                Assert.True(File.Exists(png + ".meta"), png + ".meta");
            }
            var rows = Rows(Path.Combine(Out, lang + ".txt"));
            Assert.True(rows.Count > 300);
            var bad = new List<string>();
            foreach (string[] r in rows)
            {
                int[] wh = r[2].Split(' ').Select(int.Parse).ToArray();
                (int W, int H) sheet = size[r[1]];
                bool blocks = r[1] == "a" && wh[0] % 4 == 0 && wh[1] % 4 == 0;   // image comprimée : la carte graphique ne copie que des carrés de 4 points
                foreach (string q in r.Skip(3))
                {
                    int[] n = q.Split(' ').Select(int.Parse).ToArray();
                    int nx = n.Length > 6 ? n[6] : 1, ny = n.Length > 6 ? n[7] : 1, px = n.Length > 6 ? n[8] : 0, py = n.Length > 6 ? n[9] : 0;
                    bool ok = (n.Length == 6 || n.Length == 10) && n.Take(6).All(x => x >= 0) && n[2] > 0 && n[3] > 0
                        && n[0] + n[2] <= sheet.W && n[1] + n[3] <= sheet.H && n[4] + (nx - 1) * px + n[2] <= wh[0] && n[5] + (ny - 1) * py + n[3] <= wh[1]
                        && (!blocks || n.Take(6).All(x => x % 4 == 0) && px % 4 == 0 && py % 4 == 0);
                    if (!ok) bad.Add(r[0] + " : " + q);
                }
            }
            None("morceaux mal placés dans " + lang + ".txt" + Redo, bad);
        }

        /// Une image française redessinée après coup garderait, dans les autres langues, des morceaux de l'ancienne.
        [Fact]
        public void Les_images_aux_mots_peints_n_ont_pas_change_depuis()
        {
            var rows = Rows(Path.Combine(Tool, "sources.txt"));
            var keys = rows.Select(r => r[1]).ToHashSet();
            foreach (object[] l in All) None("images sans empreinte dans sources.txt" + Redo, Rows(Path.Combine(Out, l[0] + ".txt")).Select(r => r[0]).Where(k => !keys.Contains(k)));
            string Print(string file) { using (var md5 = MD5.Create()) return string.Concat(md5.ComputeHash(File.ReadAllBytes(file)).Select(b => b.ToString("x2"))); }
            // copie partielle du dépôt : les images absentes ne se vérifient pas
            None("images changées depuis que leurs mots ont été traduits" + Redo, rows.AsParallel().Where(r => File.Exists(Path.Combine(Root, r[2])) && Print(Path.Combine(Root, r[2])) != r[0]).Select(r => r[2]));
        }

        /// LocArt retrouve une image affichée par son seul nom : deux dessins différents ne doivent pas le partager.
        [Fact]
        public void Une_image_aux_mots_peints_a_un_nom_a_elle()
        {
            var names = Rows(Path.Combine(Tool, "sources.txt")).Select(r => Path.GetFileNameWithoutExtension(r[2])).ToHashSet();
            var twins = Directory.EnumerateFiles(Game, "*", SearchOption.AllDirectories).Where(f => f.EndsWith(".png") || f.EndsWith(".jpg"))
                .GroupBy(f => Path.GetFileNameWithoutExtension(f)).Where(g => names.Contains(g.Key) && g.Count() > 1);
            None("images différentes du même nom", twins.Where(g => g.Skip(1).Any(f => !File.ReadAllBytes(f).SequenceEqual(File.ReadAllBytes(g.First())))).Select(g => string.Join(" et ", g)));
        }
    }
}
