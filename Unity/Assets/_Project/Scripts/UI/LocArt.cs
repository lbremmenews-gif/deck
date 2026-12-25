using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using Deck.Rules;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Deck.UI
{
    /// <summary>
    /// Les mots peints dans les images (25 décembre) : pancartes, stands, livres, noms en bas des cartes. Les images du jeu restent en français ;
    /// Resources/Peints ne contient que les morceaux qui changent dans chaque langue (xx_a, xx_b) et où les poser (xx.txt).
    /// Une image chargée par Load, ou passée par Of quand la scène la tient, revient avec ses mots dans la langue du jeu, sous le même nom.
    /// En français, ou si la carte graphique n'y arrive pas, l'image d'origine revient telle quelle.
    /// Ajouter un mot, redessiner une image : Docs/outils/langue/peints/LISEZMOI.md.
    /// </summary>
    public static class LocArt
    {
        /// Un morceau : sa place dans la planche, sa place dans l'image (en haut à gauche), et son pas s'il se répète (cartes animées).
        private struct Patch { public int sx, sy, w, h, dx, dy, nx, ny, px, py; }
        private sealed class Words { public string path; public bool b; public int w, h; public Patch[] patches; }
        /// D'où vient une image faite ici : son chemin dans Resources, ou l'image française elle-même quand la scène la garde en mémoire.
        private struct Source { public string path; public Object french; }

        private const GraphicsFormat Plain = GraphicsFormat.R8G8B8A8_SRGB;
        /// Mis à vrai, toutes les images restent en français. Le jeu le fait seul si la carte graphique n'arrive pas à copier.
        public static bool Off;

        private static string _lang;
        private static readonly Dictionary<string, Words> Index = new Dictionary<string, Words>(StringComparer.Ordinal);   // par nom d'image, sans son dossier
        private static readonly Texture2D[] Sheets = new Texture2D[2];
        private static readonly bool[] Seen = new bool[4];
        private static readonly Dictionary<string, Texture2D> Textures = new Dictionary<string, Texture2D>(StringComparer.Ordinal);
        private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>(StringComparer.Ordinal);
        private static readonly Dictionary<Object, Source> From = new Dictionary<Object, Source>();
        private static readonly List<IDictionary> Caches = new List<IDictionary>();

        // ------------------------------------------------------------------ ce que le jeu appelle

        /// <summary>À la place de Resources.Load : la même image, ses mots dans la langue du jeu.</summary>
        public static Texture2D Load(string path)
        {
            string name = path.Substring(path.LastIndexOf('/') + 1);
            Words w = For(name);
            if (w == null) return Resources.Load<Texture2D>(path);
            if (Textures.TryGetValue(name, out Texture2D had) && had != null) return had;
            Texture2D french = Resources.Load<Texture2D>(path), t = Paint(french, w);
            if (t == null) return french;
            Textures[name] = t;
            From[t] = new Source { path = path };
            Resources.UnloadAsset(french); // sa copie la remplace : pas deux grandes planches en mémoire pour une carte
            return t;
        }

        /// <summary>Le même pour une pièce d'interface (Resources/Ui). Son image française, petite, part au prochain ménage d'Unity.</summary>
        public static Sprite LoadSprite(string path) => Of(Resources.Load<Sprite>(path));

        /// <summary>Une image que la scène tient déjà (cartes fixes, planche de la cinématique).</summary>
        public static Texture2D Of(Texture2D french)
        {
            if (french == null || !On || From.ContainsKey(french)) return french;
            Words w = For(french.name);
            if (w == null) return french;
            if (Textures.TryGetValue(french.name, out Texture2D had) && had != null) return had;
            Texture2D t = Paint(french, w);
            if (t == null) return french;
            Textures[french.name] = t;
            From[t] = w.path != null ? new Source { path = w.path } : new Source { french = french };
            return t;
        }

        public static Sprite Of(Sprite french)
        {
            if (french == null || !On || From.ContainsKey(french)) return french;
            Words w = For(french.name);
            if (w == null) return french;
            if (Sprites.TryGetValue(french.name, out Sprite had) && had != null) return had;
            Texture2D t = Paint(french.texture, w);
            if (t == null) return french;
            float kx = (float)t.width / french.texture.width, ky = (float)t.height / french.texture.height;
            Rect r = french.rect;
            Sprite s = Sprite.Create(t, new Rect(r.x * kx, r.y * ky, r.width * kx, r.height * ky), new Vector2(french.pivot.x / r.width, french.pivot.y / r.height),
                french.pixelsPerUnit * kx, 0, SpriteMeshType.FullRect, french.border * kx);
            s.name = french.name;
            Sprites[s.name] = s;
            From[s] = new Source { french = french };
            From[t] = new Source { french = french.texture };
            return s;
        }

        /// <summary>À la place de Resources.UnloadAsset, pour une image venue de Load.</summary>
        public static void Free(Texture2D t)
        {
            if (t == null) return;
            if (!From.Remove(t)) { Resources.UnloadAsset(t); return; }
            Textures.Remove(t.name);
            Object.Destroy(t);
        }

        /// <summary>Un dictionnaire d'images déjà chargées, qui se vide tout seul quand la langue change.</summary>
        public static Dictionary<TKey, TValue> Cache<TKey, TValue>()
        {
            var d = new Dictionary<TKey, TValue>();
            Caches.Add(d);
            return d;
        }

        /// <summary>La langue vient de changer (Réglages) : ce qui est à l'écran change de mots tout de suite, le reste quand il se rechargera.</summary>
        public static void Refresh()
        {
            var from = new Dictionary<Object, Source>(From);
            Index.Clear(); Textures.Clear(); Sprites.Clear(); From.Clear();
            Sheets[0] = Sheets[1] = null;
            _lang = null;
            foreach (IDictionary d in Caches) d.Clear();
            foreach (RawImage r in Resources.FindObjectsOfTypeAll<RawImage>())
            {
                if (!(r.texture is Texture2D old) || !r.gameObject.scene.IsValid()) continue;
                Texture2D now = Of(French(old, from));
                if (now == null || now == old) continue;
                r.texture = now;
                if (r.material != null && r.material.HasProperty(MainTex) && r.material.mainTexture == old) r.material.mainTexture = now;
            }
            foreach (Image i in Resources.FindObjectsOfTypeAll<Image>())
            {
                if (i.sprite == null || !i.gameObject.scene.IsValid()) continue;
                Sprite now = Of(French(i.sprite, from));
                if (now != null && now != i.sprite) i.sprite = now;
            }
            foreach (BookLeaf l in Resources.FindObjectsOfTypeAll<BookLeaf>())
                if (l.Tex is Texture2D old && Of(French(old, from)) is Texture2D now && now != null) l.Tex = now;
            Resources.UnloadUnusedAssets();
        }

        /// <summary>Pour le test (lot MP) : la planche d'une image, la taille de son dessin, et chaque morceau (sa place dans la planche, puis dans l'image).</summary>
        public static List<(RectInt from, RectInt to)> DebugWords(string name, out Texture2D sheet, out Vector2Int size)
        {
            var l = new List<(RectInt from, RectInt to)>();
            Words w = For(name);
            sheet = w != null ? Sheet(w.b) : null;
            size = w != null ? new Vector2Int(w.w, w.h) : Vector2Int.zero;
            if (w != null)
                foreach (Patch p in w.patches)
                    for (int j = 0; j < p.ny; j++)
                        for (int i = 0; i < p.nx; i++)
                            l.Add((new RectInt(p.sx, p.sy, p.w, p.h), new RectInt(p.dx + i * p.px, p.dy + j * p.py, p.w, p.h)));
            return l;
        }

        private static readonly int MainTex = Shader.PropertyToID("_MainTex");

        private static T French<T>(T shown, Dictionary<Object, Source> from) where T : Object
            => !from.TryGetValue(shown, out Source s) ? shown : s.path != null ? Resources.Load<T>(s.path) : s.french as T;

        // ------------------------------------------------------------------ où poser les mots

        private static bool On
        {
            get
            {
                LocBoot.Ensure();
                if (Loc.IsFrench || Off) return false;
                if (_lang != Loc.Lang) Read(Loc.Lang);
                return Index.Count > 0;
            }
        }

        private static Words For(string name) => On && Index.TryGetValue(name, out Words w) ? w : null;

        private static void Read(string lang)
        {
            _lang = lang;
            Index.Clear();
            var list = Resources.Load<TextAsset>("Peints/" + lang);
            if (list == null) return;
            foreach (string line in list.text.Split('\n'))
            {
                if (line.Length == 0 || line[0] == '#') continue;
                string[] c = line.TrimEnd('\r').Split('\t');
                int[] size = Numbers(c[2]);
                var w = new Words { b = c[1] == "b", w = size[0], h = size[1], patches = new Patch[c.Length - 3] };
                int cut = c[0].IndexOf('/');
                if (Array.IndexOf(Held, c[0].Substring(0, cut)) < 0) w.path = c[0];
                for (int i = 3; i < c.Length; i++)
                {
                    int[] n = Numbers(c[i]);
                    bool many = n.Length > 6;
                    w.patches[i - 3] = new Patch { sx = n[0], sy = n[1], w = n[2], h = n[3], dx = n[4], dy = n[5],
                        nx = many ? n[6] : 1, ny = many ? n[7] : 1, px = many ? n[8] : 0, py = many ? n[9] : 0 };
                }
                Index[c[0].Substring(cut + 1)] = w;
            }
        }

        /// Les images que la scène tient (cartes fixes, cinématique) ou qui sont rangées à deux endroits (pièces d'interface) : leur clé n'est pas un chemin.
        private static readonly string[] Held = { "Ui", "Cartes", "Cinema" };

        private static int[] Numbers(string s) => Array.ConvertAll(s.Split(' '), x => int.Parse(x, CultureInfo.InvariantCulture));

        private static Texture2D Sheet(bool b)
        {
            int i = b ? 1 : 0;
            if (Sheets[i] == null) Sheets[i] = Resources.Load<Texture2D>("Peints/" + _lang + (b ? "_b" : "_a"));
            return Sheets[i];
        }

        // ------------------------------------------------------------------ les poser

        /// Une copie de l'image avec ses mots, faite par la carte graphique ; null si ce n'est pas possible.
        private static Texture2D Paint(Texture2D french, Words w)
        {
            if (french == null) return null;
            RenderTexture active = RenderTexture.active, canvas = null, words = null;
            bool srgb = GL.sRGBWrite;
            Texture2D t = null;
            try
            {
                CopyTextureSupport can = SystemInfo.copyTextureSupport;
                Texture2D sheet = Sheet(w.b);
                if (sheet == null || (can & CopyTextureSupport.Basic) == 0) throw new NotSupportedException(sheet == null ? "planche absente" : "copie impossible");
                // même taille et même format que la planche (décors, cartes animées, pièces d'interface) : une copie exacte, sans rien décompresser
                bool same = french.width == w.w && french.height == w.h && french.mipmapCount == 1 && french.graphicsFormat == sheet.graphicsFormat
                    && (french.graphicsFormat == Plain || (w.w | w.h) % 4 == 0);
                if (same)
                {
                    t = new Texture2D(w.w, w.h, french.format, false, false);
                    t.Apply(false, true);
                    Graphics.CopyTexture(french, t);
                    Lay(w, sheet, t);
                }
                // sinon (cartes fixes, qu'Unity étire à 512 × 1024 et réduit en vignettes) : sur une toile à la taille du dessin d'origine
                else
                {
                    if ((can & CopyTextureSupport.RTToTexture) == 0 || (can & CopyTextureSupport.TextureToRT) == 0) throw new NotSupportedException("copie impossible");
                    bool small = french.mipmapCount > 1;
                    GL.sRGBWrite = QualitySettings.activeColorSpace == ColorSpace.Linear;
                    canvas = RenderTexture.GetTemporary(new RenderTextureDescriptor(w.w, w.h, Plain, 0) { useMipMap = small, autoGenerateMips = false });
                    Graphics.Blit(french, canvas);
                    if (sheet.graphicsFormat != Plain)
                    {
                        words = RenderTexture.GetTemporary(new RenderTextureDescriptor(sheet.width, sheet.height, Plain, 0));
                        Graphics.Blit(sheet, words);
                    }
                    Lay(w, words != null ? (Texture)words : sheet, canvas);
                    if (small) canvas.GenerateMips();
                    t = new Texture2D(w.w, w.h, TextureFormat.RGBA32, small, false);
                    t.Apply(false, true);
                    for (int m = 0; m < t.mipmapCount; m++) Graphics.CopyTexture(canvas, 0, m, t, 0, m);
                }
                Glance(french, t, w, (w.b ? 1 : 0) + (same ? 0 : 2));
                t.name = french.name;
                t.filterMode = french.filterMode;
                t.wrapMode = french.wrapMode;
                t.anisoLevel = french.anisoLevel;
                return t;
            }
            catch (Exception e)
            {
                Off = true; // toutes les images restent en français, plutôt qu'une carte noire
                Debug.LogWarning("[LANGUES] mots peints arrêtés sur « " + french.name + " » : " + e.Message);
                if (t != null) Object.Destroy(t);
                return null;
            }
            finally
            {
                GL.sRGBWrite = srgb;
                RenderTexture.active = active;
                if (canvas != null) RenderTexture.ReleaseTemporary(canvas);
                if (words != null) RenderTexture.ReleaseTemporary(words);
            }
        }

        private static void Lay(Words w, Texture sheet, Texture to)
        {
            foreach (Patch p in w.patches)
                for (int j = 0; j < p.ny; j++)
                    for (int i = 0; i < p.nx; i++) // une texture d'Unity se compte depuis le bas
                        Graphics.CopyTexture(sheet, 0, 0, p.sx, sheet.height - p.sy - p.h, p.w, p.h, to, 0, 0, p.dx + i * p.px, to.height - p.dy - j * p.py - p.h);
        }

        /// La première image de chaque sorte est relue en tout petit : hors de ses mots, elle doit ressembler à l'originale (une copie ratée serait noire).
        private static void Glance(Texture2D french, Texture2D t, Words w, int kind)
        {
            int area = 0;
            foreach (Patch p in w.patches) area += p.w * p.h * p.nx * p.ny;
            if (Seen[kind] || area * 8 > w.w * w.h) return;
            Seen[kind] = true;
            Color32[] a = Tiny(french), b = Tiny(t);
            int off = 0;
            for (int i = 0; i < a.Length; i++)
                if (Math.Abs(a[i].r - b[i].r) + Math.Abs(a[i].g - b[i].g) + Math.Abs(a[i].b - b[i].b) + Math.Abs(a[i].a - b[i].a) > 40) off++;
            if (off * 3 > a.Length) throw new NotSupportedException("la copie ne ressemble pas à l'image");
        }

        private static Color32[] Tiny(Texture t)
        {
            const int n = 24;
            RenderTexture rt = RenderTexture.GetTemporary(new RenderTextureDescriptor(n, n, Plain, 0));
            GL.sRGBWrite = QualitySettings.activeColorSpace == ColorSpace.Linear;
            Graphics.Blit(t, rt);
            RenderTexture.active = rt;
            var read = new Texture2D(n, n, TextureFormat.RGBA32, false);
            read.ReadPixels(new Rect(0, 0, n, n), 0, 0, false);
            Color32[] c = read.GetPixels32();
            Object.Destroy(read);
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(rt);
            return c;
        }
    }
}
