using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Xunit;

namespace Deck.Rules.Tests
{
    /// Les noms écrits dans les films (« LE RAT » au bas d'une carte, « À VENDRE »…), récrits dans les six langues par UI/FilmLabels.cs.
    /// Tout Resources/Films est écrit par Docs/maquette-vfx/cinematiques/noms.js (sa notice est en tête).
    public class MotsDesFilmsTests
    {
        private static readonly string Root = Find();
        private static readonly string Films = Path.Combine(Root, "Unity/Assets/_Project/Resources/Films"), Movies = Path.Combine(Root, "Unity/Assets/StreamingAssets/Cinematiques");
        private const string Redo = " (passer « node Docs/maquette-vfx/cinematiques/noms.js mots »)";
        private const int Head = 7, Entry = 17, Mask = 40, Roles = 8;
        private static readonly string[] Heroes = { "serpent", "crapaud", "rat", "hibou", "poisson", "chien" };

        public static IEnumerable<object[]> All => Loc.Codes.Where(c => c != Loc.French).Select(l => new object[] { l });
        /// Les films où passent des cartes à leur nom. Les autres n'ont que le cartouche de FilmWords, ou aucun mot.
        public static IEnumerable<object[]> Families => new[] { "fusion", "fin", "defaite", "revelation", "coup_d_etat", "intro" }.Select(f => new object[] { f });

        private static string Find()
        {
            for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
                if (Directory.Exists(Path.Combine(d.FullName, "Docs/maquette-vfx/cinematiques"))) return d.FullName;
            throw new DirectoryNotFoundException("Docs/maquette-vfx/cinematiques");
        }

        private sealed class Word { public string French; public Dictionary<string, string> Said; public int X, Y, W, H; }

        private static List<Word> Words()
        {
            string[] lines = File.ReadAllLines(Path.Combine(Films, "noms.txt"));
            string[] columns = lines.Last(l => l.StartsWith("#")).Split('\t');
            return lines.Where(l => l.Length > 0 && l[0] != '#').Select(l => l.Split('\t')).Select(c =>
            {
                Assert.Equal(columns.Length, c.Length);
                int[] cell = c[Array.IndexOf(columns, "case")].Split(' ').Take(4).Select(int.Parse).ToArray();
                return new Word { French = c[0], Said = Loc.Codes.Where(l => l != Loc.French).ToDictionary(l => l, l => c[Array.IndexOf(columns, l)]), X = cell[0], Y = cell[1], W = cell[2], H = cell[3] };
            }).ToList();
        }

        [Fact]
        public void Les_mots_des_films_sont_ceux_de_la_table_des_mots_peints()
        {
            var table = File.ReadAllLines(Path.Combine(Root, "Docs/outils/langue/peints/mots.txt")).Where(l => l.Length > 0 && l[0] != '#').Select(l => l.Split('\t')).ToDictionary(c => c[0]);
            string[] codes = { "en", "es", "it", "de", "ru", "zh" };
            List<Word> words = Words();
            Assert.True(words.Count >= 16);
            var wrong = words.SelectMany(w => codes.Select((l, i) => (w, l, want: table[w.French][i + 1])).Where(x => x.w.Said[x.l] != (x.want == "=" ? x.w.French : x.want.Split('^')[0]))
                .Select(x => x.w.French + " (" + x.l + ") : " + x.w.Said[x.l] + " au lieu de " + x.want)).ToList();
            Assert.True(wrong.Count == 0, string.Join("\n", wrong) + Redo);
            foreach (string hero in new[] { "RAT", "CRAPAUD", "HIBOU", "SERPENT", "POISSON", "CHIEN" }) Assert.Contains(words, w => w.French == "LE " + hero);
            for (int i = 0; i < words.Count; i++)
                for (int k = 0; k < i; k++)
                    Assert.False(words[i].X < words[k].X + words[k].W && words[k].X < words[i].X + words[i].W && words[i].Y < words[k].Y + words[k].H && words[k].Y < words[i].Y + words[i].H, words[i].French + " et " + words[k].French + " ont la même case");
        }

        /// Chaque mot traduit est bien dessiné dans sa case, loin des bords ; un mot qui reste français n'y est pas (le film l'a déjà).
        [Theory, MemberData(nameof(All))]
        public void Chaque_mot_des_films_est_dessine_dans_sa_case(string lang)
        {
            byte[] alpha = Alpha(Path.Combine(Films, "noms_" + lang + ".png"), out int width, out int height);
            Assert.Equal((1024, 512), (width, height));
            foreach (Word w in Words())
            {
                int ink = 0, edge = 0;
                for (int y = w.Y; y < w.Y + w.H; y++)
                    for (int x = w.X; x < w.X + w.W; x++)
                        if (alpha[y * width + x] > 100) { ink++; if (y == w.Y || y == w.Y + w.H - 1 || x == w.X || x == w.X + w.W - 1) edge++; }
                Assert.True(w.Said[lang] == w.French ? ink == 0 : ink > 200, w.French + " en " + lang + " : " + ink + " points encrés" + Redo);
                Assert.True(edge == 0, w.French + " en " + lang + " : coupé par le bord de sa case");
            }
        }

        /// Tous les films qu'une famille peut avoir, par la fin de leur nom : les quatre héros de la table, puis le possédé.
        private static List<string> Endings(string family)
        {
            if (family == "coup_d_etat") return Heroes.ToList();
            var tables = Enumerable.Range(0, 64).Select(m => Heroes.Where((_, i) => (m >> i & 1) != 0).ToList()).Where(t => t.Count == 4).ToList();
            return tables.SelectMany(t => family == "intro" ? new[] { string.Join("-", t) } : t.Select(h => string.Join("-", t) + "_" + h)).ToList();
        }

        /// Le relevé d'une famille se lit d'un bout à l'autre, il connaît tous ses films, ses images se suivent, et ses masques servent à un film.
        [Theory, MemberData(nameof(Families))]
        public void La_place_des_noms_est_lisible_image_par_image(string family)
        {
            byte[] d = File.ReadAllBytes(Path.Combine(Films, "noms_" + family + ".bytes"));
            int Short(int at) => BitConverter.ToInt16(d, at);
            int words = Words().Count, last = -1, p = 2, seen = 0;
            Assert.Equal(2, d[0]);
            var films = new List<string>();
            for (int i = 0; i < d[1]; p += 1 + d[p], i++) films.Add(System.Text.Encoding.ASCII.GetString(d, p + 1, d[p]));
            Assert.Equal(Endings(family).OrderBy(f => f, StringComparer.Ordinal), films.OrderBy(f => f, StringComparer.Ordinal));
            ulong mine = films.Count == 64 ? ulong.MaxValue : (1UL << films.Count) - 1;
            int frames = Short(p);
            p += 2;
            for (int i = 0; i < frames; i++)
            {
                int image = Short(p), top = Short(p + 2), bottom = Short(p + 4), count = d[p + 6];
                Assert.True(image > last && top >= 0 && top < 400 && bottom > 680 && bottom <= 1080 && count > 0, family + ", image " + image);
                last = image; p += Head;
                for (int k = 0; k < count; k++)
                {
                    int id = d[p], x = Short(p + 1) / 8, y = Short(p + 3) / 8;
                    float high = MathF.Sqrt(Short(p + 9) * Short(p + 9) + Short(p + 11) * Short(p + 11)) / 4096f;
                    Assert.True(id < words || id >= 100 && id < 100 + Roles, family + ", image " + image + " : mot " + id);
                    Assert.True(x > -200 && x < 2120 && y > -60 && y < 1140 && high > 0.1f && high < 8f, family + ", image " + image + " : place " + x + ", " + y + ", hauteur " + high);
                    for (int m = 0; m < d[p + 16]; m++) Assert.True((BitConverter.ToUInt64(d, p + Entry + m * Mask) & mine) != 0, family + ", image " + image + " : un masque pour aucun film");
                    p += Entry + d[p + 16] * Mask; seen++;
                }
            }
            Assert.Equal(d.Length, p);
            Assert.True(seen > 100, family + " : " + seen + " mots en tout");
            if (Directory.Exists(Movies)) Assert.Equal(films.Count, Directory.GetFiles(Movies, family + "_*.mp4").Length);
        }

        /// La transparence d'un PNG écrit par noms.js (RVBA, sans filtre).
        private static byte[] Alpha(string png, out int width, out int height)
        {
            byte[] b = File.ReadAllBytes(png);
            int At(int i) => b[i] << 24 | b[i + 1] << 16 | b[i + 2] << 8 | b[i + 3];
            width = At(16); height = At(20);
            using var data = new MemoryStream();
            for (int p = 8; p < b.Length; p += 12 + At(p)) if (b[p + 4] == 'I' && b[p + 5] == 'D') data.Write(b, p + 8, At(p));
            data.Position = 0;
            using var raw = new MemoryStream();
            using (var z = new ZLibStream(data, CompressionMode.Decompress)) z.CopyTo(raw);
            byte[] all = raw.ToArray(), alpha = new byte[width * height];
            Assert.Equal(height * (1 + width * 4), all.Length);
            for (int y = 0; y < height; y++)
            {
                Assert.Equal(0, all[y * (1 + width * 4)]);
                for (int x = 0; x < width; x++) alpha[y * width + x] = all[y * (1 + width * 4) + 4 + x * 4];
            }
            return alpha;
        }
    }
}
