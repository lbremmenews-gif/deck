using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Deck.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Les noms écrits dans les films (« LE RAT » au bas d'une carte, « À VENDRE » sur l'affiche de Napoléon…), dans la langue du jeu.
    /// Le film garde ses mots français ; à chaque image, le jeu recouvre leurs lettres avec le fond du film, pris juste au-dessus et juste
    /// au-dessous, écrit le mot traduit à la même place, puis repose le film là où quelque chose passait devant.
    /// Tout vient de Docs/maquette-vfx/cinematiques/noms.js, rangé dans Resources/Films : noms_[famille].bytes (la place de chaque mot, image par
    /// image), noms.txt (les mots) et noms_[langue].png (leur dessin). Créé par FilmWords, qui tient aussi les cartouches.
    /// </summary>
    internal sealed class FilmLabels
    {
        private const float SheetW = 1024f, SheetH = 512f;
        private const int Role = 100, Head = 7, Entry = 17, Columns = 32, Rows = 3, Films = 8, Mask = 32;   // un masque : les films où il sert, puis ce qu'il cache
        /// L'ordre des alliés dans les films (SEQ de victoire.js) ; les places de l'intro, et qui remplace un absent.
        private static readonly string[] Allies = { "hibou", "serpent", "poisson", "chien", "crapaud", "rat" }, Seats = { "serpent", "crapaud", "rat", "hibou" }, Spare = { "poisson", "chien" };
        private static readonly Color32 White = new Color32(255, 255, 255, 255), Clear = new Color32(255, 255, 255, 0);

        /// Une ligne de noms.txt.
        private sealed class Word
        {
            public string French, Said;
            public float X, Y, W, H, Scale;        // sa case dans l'image des mots, et les points de l'image pour une unité du dessin
            public float Room, Half, Up, Down;     // la largeur observée dans le film ; les lettres françaises, autour du centre du mot
            public float Above, Below;             // les deux rangées sans lettres d'où vient le fond
            public float Edge => (Up + Down) * 0.1f;   // un peu plus que les lettres : leur bord bave dans le film
        }

        private readonly List<Word> _words = new List<Word>();
        private readonly int[] _roles = { -1, -1, -1, -1, -1, -1, -1, -1 };   // le possédé, ses trois alliés, les quatre places de l'intro
        private byte[] _data;
        private int[] _at;                         // où commence chaque image du relevé
        private RectTransform _screen, _page;
        private RawImage _film;
        private FilmLayer _back, _ink, _front;
        private int _shown = -1, _me;              // l'image à l'écran ; le rang de ce film dans sa famille
        private readonly byte[] _veil = new byte[Mask];   // ce qui passe devant le mot en cours (Veil)

        /// Les mots posés sur l'image en ce moment, séparés par des barres.
        public string Shown { get; private set; } = "";

        private FilmLabels() { }

        /// <summary>Prépare les noms de ce film par-dessus l'image. Rien si sa famille n'en porte pas, ou s'il manque une pièce : il se joue tel quel.</summary>
        public static FilmLabels For(RectTransform screen, string film)
        {
            const string coup = "coup_d_etat";
            string family = film.StartsWith(coup, StringComparison.Ordinal) ? coup : film.Split('_')[0];
            var image = screen.GetComponent<RawImage>();
            var track = Resources.Load<TextAsset>("Films/noms_" + family);
            if (image == null || track == null || film.Length <= family.Length) return null;
            var list = Resources.Load<TextAsset>("Films/noms");
            var sheet = Resources.Load<Texture2D>("Films/noms_" + Loc.Lang);
            if (list == null || sheet == null) return null;
            var n = new FilmLabels { _screen = screen, _film = image, _data = track.bytes };
            if (!n.ReadWords(list.text) || !n.ReadFrames(film.Substring(family.Length + 1)) || !n.Cast(family, film.Substring(family.Length + 1).Split('_')))
            {
                Debug.LogWarning("[FILM] noms illisibles : " + film);
                return null;
            }
            n.Build(sheet);
            return n;
        }

        // ------------------------------------------------------------ les fichiers

        private bool ReadWords(string text)
        {
            int lang = -1;
            foreach (string raw in text.Split('\n'))
            {
                string[] c = raw.TrimEnd('\r').Split('\t');
                if (c[0].StartsWith("#", StringComparison.Ordinal)) { if (c.Length > 1) lang = Array.IndexOf(c, Loc.Lang); continue; } // la dernière ligne de la notice nomme les colonnes
                if (c.Length == 1) continue;
                if (lang < 1 || c.Length < lang + 4) return false;
                float[] a = Numbers(c[c.Length - 3]), b = Numbers(c[c.Length - 2]), d = Numbers(c[c.Length - 1]);
                if (a.Length != 5 || b.Length != 4 || d.Length != 2) return false;
                _words.Add(new Word { French = c[0], Said = c[lang], X = a[0], Y = a[1], W = a[2], H = a[3], Scale = a[4], Room = b[0], Half = b[1], Up = b[2], Down = b[3], Above = d[0], Below = d[1] });
            }
            return _words.Count > 0;
        }

        private static float[] Numbers(string s) => Array.ConvertAll(s.Split(' '), x => float.Parse(x, CultureInfo.InvariantCulture));

        /// D'abord les films de la famille : la place de celui-ci (« name » : la fin de son nom) dit quels masques sont pour lui. Puis où commence
        /// chaque image du relevé : son numéro, le haut et le bas du film entre les bandes noires, le nombre de mots, et les mots, chacun suivi de
        /// ses masques quand quelque chose passe devant.
        private bool ReadFrames(string name)
        {
            if (_data == null || _data.Length < 4 || _data[0] != 2) return false;
            int p = 2;
            _me = -1;
            for (int i = 0; i < _data[1]; p += 1 + _data[p], i++)
                if (p >= _data.Length || p + _data[p] >= _data.Length) return false;
                else if (Encoding.ASCII.GetString(_data, p + 1, _data[p]) == name) _me = i;
            if (_me < 0) return false;
            _at = new int[Short(p)];
            p += 2;
            for (int i = 0; i < _at.Length; i++)
            {
                if (p + Head > _data.Length) return false;
                _at[i] = p;
                int count = _data[p + Head - 1];
                p += Head;
                for (int k = 0; k < count; k++) { if (p + Entry > _data.Length) return false; p += Length(p); }
            }
            return p == _data.Length;
        }

        private int Length(int p) => Entry + _data[p + Entry - 1] * (Films + Mask);

        private int Short(int p) => (short)(_data[p] | _data[p + 1] << 8);

        // ------------------------------------------------------------ qui tient quel rôle

        /// « fusion_[les quatre]_[le possédé] », « intro_[les quatre] », « coup_d_etat_[le possédé] ».
        private bool Cast(string family, string[] part)
        {
            bool intro = family == "intro", alone = part.Length == 1 && !intro;
            string[] party = alone ? new string[0] : part[0].Split('-');
            string possessed = intro ? "" : part[part.Length - 1];
            if (!intro && !Hero(0, possessed)) return false;
            int k = 1, spare = 0;
            foreach (string h in Allies)
                if (h != possessed && k < 4 && Array.IndexOf(party, h) >= 0 && !Hero(k++, h)) return false;
            for (int i = 0; intro && i < Seats.Length; i++)
            {
                string h = Seats[i];
                if (Array.IndexOf(party, h) < 0)
                {
                    while (spare < Spare.Length && Array.IndexOf(party, Spare[spare]) < 0) spare++;
                    if (spare == Spare.Length) return false;
                    h = Spare[spare++];
                }
                if (!Hero(4 + i, h)) return false;
            }
            return true;
        }

        private bool Hero(int role, string hero)
        {
            string card = "LE " + hero.ToUpperInvariant();
            _roles[role] = _words.FindIndex(w => w.French == card);
            return _roles[role] >= 0;
        }

        // ------------------------------------------------------------ à l'écran

        private void Build(Texture2D sheet)
        {
            _page = UiKit.Rect("Noms du film", _screen);
            _page.anchorMin = _page.anchorMax = new Vector2(0.5f, 0.5f); _page.sizeDelta = new Vector2(FilmLayer.PageW, FilmLayer.PageH);
            _page.gameObject.AddComponent<RectMask2D>(); // rien ne sort de l'image, sur un écran plus large
            _back = Layer("Fond", null); _ink = Layer("Mots", sheet); _front = Layer("Devant", null);
            _page.gameObject.SetActive(false);
        }

        private FilmLayer Layer(string name, Texture picture)
        {
            RectTransform rt = UiKit.Rect(name, _page);
            UiKit.Stretch(rt);
            var l = rt.gameObject.AddComponent<FilmLayer>();
            l.raycastTarget = false; l.Picture = picture;
            return l;
        }

        /// <summary>L'image du film à cet instant (en secondes).</summary>
        public void At(double time)
        {
            if (_page == null) return;
            int at = _film.enabled ? Find((int)Math.Round(time * 24d)) : -1;
            if (_page.gameObject.activeSelf != at >= 0) _page.gameObject.SetActive(at >= 0);
            if (at < 0) { _shown = -1; Shown = ""; return; }
            float fit = _screen.rect.width / FilmLayer.PageW;
            _page.localScale = new Vector3(fit, fit, 1f);
            _back.Picture = _front.Picture = _film.texture;
            if (at == _shown) return;
            _shown = at;
            _back.Clear(); _ink.Clear(); _front.Clear();
            Draw(_at[at]);
            _back.Done(); _ink.Done(); _front.Done();
        }

        /// La place de cette image dans le relevé ; -1 si elle ne porte aucun nom.
        private int Find(int image)
        {
            int a = 0, b = _at.Length - 1;
            while (a <= b)
            {
                int m = (a + b) / 2, k = Short(_at[m]);
                if (k == image) return m;
                if (k < image) a = m + 1; else b = m - 1;
            }
            return -1;
        }

        private void Draw(int p)
        {
            float top = Short(p + 2), bottom = Short(p + 4);
            int count = _data[p + Head - 1];
            Shown = "";
            p += Head;
            for (int i = 0; i < count; p += Length(p), i++)
            {
                int id = _data[p] >= Role ? _roles[_data[p] - Role] : _data[p];
                if (id < 0 || id >= _words.Count || _words[id].Said == _words[id].French) continue;
                Word w = _words[id];
                Shown += (Shown.Length > 0 ? "|" : "") + w.Said;
                // le centre du mot et ses deux axes, en points du film
                var o = new Vector2(Short(p + 1), Short(p + 3)) / 8f;
                Vector2 x = new Vector2(Short(p + 5), Short(p + 7)) / 4096f, y = new Vector2(Short(p + 9), Short(p + 11)) / 4096f;
                bool veiled = Veil(p);
                Cover(w, o, x, y, veiled);
                var ink = new Color32(_data[p + 13], _data[p + 14], _data[p + 15], 255);
                Vector2 cx = x * (w.W * 0.5f / w.Scale), cy = y * (w.H * 0.5f / w.Scale);
                _ink.Quad(o - cx - cy, o + cx - cy, o + cx + cy, o - cx + cy, Cell(w.X, w.Y), Cell(w.X + w.W, w.Y), Cell(w.X + w.W, w.Y + w.H), Cell(w.X, w.Y + w.H), ink, ink, ink, ink);
                if (veiled) PutBack(w, o, x, y);
            }
            // les bandes noires du cinéma passent devant tout
            if (top > 0f) Same(new Vector2(0f, 0f), new Vector2(FilmLayer.PageW, 0f), new Vector2(FilmLayer.PageW, top), new Vector2(0f, top), White, White, White, White);
            if (bottom < FilmLayer.PageH) Same(new Vector2(0f, bottom), new Vector2(FilmLayer.PageW, bottom), new Vector2(FilmLayer.PageW, FilmLayer.PageH), new Vector2(0f, FilmLayer.PageH), White, White, White, White);
        }

        /// Ce qui passe devant ce mot, dans ce film : les masques des héros qui y jouent, réunis en un seul. Faux si rien ne le cache.
        private bool Veil(int p)
        {
            bool any = false;
            for (int i = 0, m = p + Entry; i < _data[p + Entry - 1]; i++, m += Films + Mask)
            {
                if ((_data[m + (_me >> 3)] >> (_me & 7) & 1) == 0) continue;
                for (int k = 0; k < Mask; k++)
                {
                    int a = any ? _veil[k] : 255, b = _data[m + Films + k], least = a & b;
                    if (k < Columns * Rows / 4) { least = 0; for (int s = 0; s < 8; s += 2) least |= Mathf.Min(a >> s & 3, b >> s & 3) << s; }
                    _veil[k] = (byte)least;
                }
                any = true;
            }
            return any;
        }

        // ------------------------------------------------------------ le fond, sur les lettres françaises

        /// La rangée du dessus, étirée sur les lettres, que celle du dessous remplace peu à peu vers le bas. Là où quelque chose passe devant l'une,
        /// l'autre fait tout ; devant les deux, on prend le fond de la colonne la plus proche.
        private void Cover(Word w, Vector2 o, Vector2 x, Vector2 y, bool veiled)
        {
            if (!veiled)
            {
                Patch(w, o, x, y, 0, Columns, 0, w.Above, White);
                Patch(w, o, x, y, 0, Columns, 0, w.Below, Clear);
                return;
            }
            for (int c = 0, n; c < Columns; c = n)
            {
                int from = Nearest(c, out bool above);
                for (n = c + 1; n < Columns && from == c && Nearest(n, out bool same) == n && same == above;) n++;
                Patch(w, o, x, y, c, n, from - c, above ? w.Above : w.Below, White);
            }
            for (int c = 0, n; c < Columns; c = n)
            {
                bool both = Clean(c, true) && Clean(c, false);
                for (n = c + 1; n < Columns && (Clean(n, true) && Clean(n, false)) == both;) n++;
                if (both) Patch(w, o, x, y, c, n, 0, w.Below, Clear);
            }
        }

        /// Les colonnes c à n des lettres, recouvertes par la même rangée du film, prise « shift » colonnes plus loin.
        private void Patch(Word w, Vector2 o, Vector2 x, Vector2 y, int c, int n, int shift, float row, Color32 up)
        {
            float step = w.Room / Columns, half = w.Half + w.Edge, u0 = Mathf.Max(-half, (c - Columns / 2) * step), u1 = Mathf.Min(half, (n - Columns / 2) * step);
            if (u0 >= u1) return;
            float thin = 1.2f / Mathf.Max(0.2f, y.magnitude);
            Vector2 l = o + x * u0, r = o + x * u1, a = y * (-w.Up - w.Edge), b = y * (w.Down + w.Edge), s = x * (shift * step), v0 = y * (row - thin), v1 = y * (row + thin);
            _back.Quad(l + a, r + a, r + b, l + b, Film(l + s + v0), Film(r + s + v0), Film(r + s + v1), Film(l + s + v1), up, up, White, White);
        }

        /// Le fond est bien là, dans cette colonne, au-dessus (ou au-dessous) des lettres.
        private bool Clean(int c, bool above) => (_veil[(above ? 24 : 28) + (c >> 3)] >> (c & 7) & 1) != 0;

        private int Nearest(int c, out bool above)
        {
            for (int d = 0; d < Columns; d++)
                for (int k = c - d; k <= c + d; k += Mathf.Max(1, 2 * d))
                {
                    if (k < 0 || k >= Columns) continue;
                    if (Clean(k, true)) { above = true; return k; }
                    if (Clean(k, false)) { above = false; return k; }
                }
            above = true;
            return c;
        }

        // ------------------------------------------------------------ ce qui passe devant

        /// Le film revient, carreau par carreau, là où le mot français était caché.
        private void PutBack(Word w, Vector2 o, Vector2 x, Vector2 y)
        {
            Vector2 step = x * (w.Room / Columns), l = o - x * (w.Room * 0.5f);
            float third = (w.Up + w.Down) / Rows;
            for (int c = 0; c < Columns; c++)
                for (int r = 0; r < Rows; r++)
                {
                    Color32 a = Corner(c, r), b = Corner(c + 1, r), d = Corner(c + 1, r + 1), e = Corner(c, r + 1);
                    if (a.a + b.a + d.a + e.a == 0) continue;
                    Vector2 left = l + step * c, up = y * (r == 0 ? -w.Up - w.Edge : -w.Up + third * r), down = y * (r == Rows - 1 ? w.Down + w.Edge : -w.Up + third * (r + 1));
                    Same(left + up, left + step + up, left + step + down, left + down, a, b, d, e);
                }
        }

        /// Le coin commun à quatre carreaux : aussi caché que le plus caché d'entre eux. Un carreau voilé, qu'on lit encore, garde le mot traduit :
        /// le film y laisserait voir le mot français dessous.
        private Color32 Corner(int c, int r)
        {
            int seen = 3;
            for (int i = Mathf.Max(0, c - 1); i <= c && i < Columns; i++)
                for (int k = Mathf.Max(0, r - 1); k <= r && k < Rows; k++) { int n = i * Rows + k; seen = Mathf.Min(seen, _veil[n >> 2] >> (n & 3) * 2 & 3); }
            return new Color32(255, 255, 255, (byte)(seen > 1 ? 0 : seen == 1 ? 170 : 255));
        }

        /// Un morceau du film, posé là où il est déjà, par-dessus les mots.
        private void Same(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 ca, Color32 cb, Color32 cc, Color32 cd) => _front.Quad(a, b, c, d, Film(a), Film(b), Film(c), Film(d), ca, cb, cc, cd);

        private static Vector2 Film(Vector2 p) => new Vector2(p.x / FilmLayer.PageW, 1f - p.y / FilmLayer.PageH);
        private static Vector2 Cell(float x, float y) => new Vector2(x / SheetW, 1f - y / SheetH);

        public void Remove()
        {
            Shown = "";
            if (_page != null) UnityEngine.Object.Destroy(_page.gameObject);
            _page = null;
        }
    }
}
