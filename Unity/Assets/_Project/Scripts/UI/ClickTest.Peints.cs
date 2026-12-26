using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Deck.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    public sealed partial class ClickTest
    {
        /// <summary>
        /// Lot MP, les mots peints dans les images (LocArt, 25 décembre). « -deck-click-lots MP » : en français, le jeu reçoit ses images d'origine.
        /// Avec « -deck-en », « -deck-zh »… en plus : une image de chaque sorte est relue sur la carte graphique. Là où il y avait un mot français,
        /// exactement le morceau de Resources/Peints ; partout ailleurs, l'image du jeu. Puis la langue change et revient, une image à l'écran.
        /// Planche à regarder : ArtDirection/langues/unity_mots_&lt;langue&gt;.png. Avec « -deck-films » en plus, les mots posés sur les films.
        /// </summary>
        private IEnumerator LotMotsPeints()
        {
            GreyboxArt art = _c.art;
            string lang = LocBoot.Language;
            // décors (le quatrième a une taille qui ne se comprime pas), cartes animées, puis ce que la scène tient : carte fixe, cinématique du possédé
            string[] files = { "Decors/scene_pigeons", "Decors/manchot_coin", "Decors/menu_table", "Decors/mini_radio_ouverte", "CardFlips/flip_rat", "CardFlips/evt_fez", "RobotFlips/flip_rat_robot0" };
            Texture2D[] held = { art.rat, art.Card("tablee"), art.possessionTextTraitor, art.possession.mainTexture as Texture2D };
            if (Loc.IsFrench)
            {
                Check(files.All(f => LocArt.Load(f) != null && LocArt.Load(f) == Resources.Load<Texture2D>(f)) && held.All(t => t != null && LocArt.Of(t) == t),
                    "lot MP : en français, les images d'origine reviennent telles quelles (relancer avec -deck-en, -deck-zh…)");
                yield break;
            }

            const int cw = 480, ch = 360;
            var board = new Texture2D(cw * 4, ch * 3, TextureFormat.RGB24, false);
            int cell = 0;

            void One(string name, Texture2D shown, Texture2D french)
            {
                List<(RectInt from, RectInt to)> words = LocArt.DebugWords(name, out Texture2D sheet, out Vector2Int of);
                if (shown == null || french == null || sheet == null || words.Count == 0) { Check(false, "lot MP : « " + name + " » : image, planche ou morceaux absents"); return; }
                var whole = new Vector2Int(sheet.width, sheet.height);
                float wrong = 0f, changed = 0f, moved = 0f;
                foreach ((RectInt from, RectInt to) in words.Take(10))
                {
                    Color32[] now = Peek(shown, to, of, to.width, to.height);
                    wrong = Mathf.Max(wrong, Gap(now, Peek(sheet, from, whole, from.width, from.height)));
                    changed = Mathf.Max(changed, Gap(now, Peek(french, to, of, to.width, to.height)));
                }
                for (int y = 0; y + 64 <= of.y; y += Mathf.Max(64, of.y / 5))
                    for (int x = 0; x + 64 <= of.x; x += Mathf.Max(64, of.x / 5))
                    {
                        var r = new RectInt(x, y, 64, 64);
                        if (!words.Any(w => w.to.Overlaps(r))) moved = Mathf.Max(moved, Gap(Peek(shown, r, of, 64, 64), Peek(french, r, of, 64, 64)));
                    }
                // une carte fixe se montre aussi en tout petit : ses vignettes doivent avoir suivi. Comparée à elle-même réduite par le calcul, pas à
                // l'image française : celle-ci se réduit parfois par une autre vignette (PC du 26 décembre : 20 d'écart pour une image juste)
                var full = new RectInt(0, 0, of.x, of.y);
                float small = shown.mipmapCount > 1 ? Gap(Peek(shown, full, of, 32, 50), Shrink(Peek(shown, full, of, of.x, of.y), of, 32, 50)) : 0f;
                Check(shown != french && shown.name == french.name && shown.mipmapCount > 1 == french.mipmapCount > 1 && wrong < 2f && changed > 2f && moved < 2f && small < 16f,
                    "lot MP : « " + name + " » porte ses mots en « " + lang + " » (" + shown.format + ", écart au mot voulu " + wrong.ToString("0.0") + ", au français " + changed.ToString("0.0")
                    + ", ailleurs " + moved.ToString("0.0") + ", en petit " + small.ToString("0.0") + ")");
                if (cell >= 12) return;
                RectInt a = words[0].to;
                int wide = Mathf.Min(of.x, Mathf.Max(a.width + 40, a.height * 4)), h = Mathf.Min(of.y, wide * ch / cw), tall = Mathf.Min(ch, cw * h / wide);
                var view = new RectInt(Mathf.Clamp(a.x + (a.width - wide) / 2, 0, of.x - wide), Mathf.Clamp(a.y + (a.height - h) / 2, 0, of.y - h), wide, h);
                Color32[] c = Peek(shown, view, of, cw, tall);
                for (int i = 0; i < c.Length; i++) c[i] = new Color32((byte)(c[i].r * c[i].a / 255), (byte)(c[i].g * c[i].a / 255), (byte)(c[i].b * c[i].a / 255), 255);
                board.SetPixels32(cell % 4 * cw, (2 - cell / 4) * ch, cw, tall, c);
                cell++;
            }

            foreach (string f in files)
            {
                float t0 = Time.realtimeSinceStartup;
                Texture2D shown = LocArt.Load(f);
                float took = (Time.realtimeSinceStartup - t0) * 1000f;
                Texture2D french = Resources.Load<Texture2D>(f); // LocArt a rendu la sienne : celle-ci est relue pour comparer
                One(f.Substring(f.LastIndexOf('/') + 1), shown, french);
                Debug.Log("[CLIC] lot MP : " + f + " chargée et repeinte en " + took.ToString("0") + " ms");
                if (french != null && french != shown) Resources.UnloadAsset(french);
                yield return null;
            }
            foreach (Texture2D t in held) { One(t != null ? t.name : "(absente)", LocArt.Of(t), t); yield return null; }
            Sprite seeds = art.Ui("scene_pigeons_graines"), was = Resources.Load<Sprite>("Ui/scene_pigeons_graines");
            One("scene_pigeons_graines", seeds != null ? seeds.texture : null, was != null ? was.texture : null);
            Check(seeds != null && was != null && seeds != was && seeds.name == was.name && seeds.rect == was.rect && seeds.border == was.border && Mathf.Approximately(seeds.pixelsPerUnit, was.pixelsPerUnit),
                "lot MP : la pièce d'interface repeinte garde sa taille et ses bords");
            board.Apply();
            string png = Path.GetFullPath(Path.Combine(_dir, "../langues/unity_mots_" + lang + ".png"));
            Directory.CreateDirectory(Path.GetDirectoryName(png));
            File.WriteAllBytes(png, board.EncodeToPNG());
            Destroy(board);

            // changer de langue une image à l'écran (sans LocBoot.Set, qui écrirait le choix du joueur)
            var go = new GameObject("Image du lot MP", typeof(RectTransform), typeof(RawImage));
            var live = go.GetComponent<RawImage>();
            live.texture = LocArt.Load("Decors/scene_pigeons");
            Texture painted = live.texture;
            int full = Resources.FindObjectsOfTypeAll<RawImage>().Count(r => r.texture != null);
            float c0 = Time.realtimeSinceStartup;
            Loc.SetLanguage(Loc.French); LocArt.Refresh();
            float ms = (Time.realtimeSinceStartup - c0) * 1000f;
            bool back = live.texture != null && live.texture != painted && live.texture == Resources.Load<Texture2D>("Decors/scene_pigeons");
            Loc.SetLanguage(lang); LocArt.Refresh();
            bool again = live.texture != null && live.texture == LocArt.Load("Decors/scene_pigeons") && live.texture != Resources.Load<Texture2D>("Decors/scene_pigeons");
            Check(back && again, "lot MP : à l'écran, l'image passe au français puis revient en « " + lang + " » (" + ms.ToString("0") + " ms pour tout l'écran)");
            yield return new WaitForSecondsRealtime(1f);
            int left = Resources.FindObjectsOfTypeAll<RawImage>().Count(r => r.texture != null);
            Check(live.texture != null && left >= full, "lot MP : après le ménage, aucune image de l'écran n'a perdu son dessin (" + left + " sur " + full + ")");
            Destroy(go);
            yield return Shot("../langues/unity_apres_" + lang + ".png");
            yield return MotsDesFilms(lang);
        }

        /// <summary>
        /// Les films gardent leurs mots français : le jeu pose les siens par-dessus (FilmWords pour le cartouche d'un étage, FilmLabels pour les noms
        /// qui bougent avec les cartes). Trois films, une image de chacun : ArtDirection/langues/unity_film_&lt;film&gt;_&lt;langue&gt;.png.
        /// </summary>
        private IEnumerator MotsDesFilms(string lang)
        {
            if (!FilmPlayer.Enabled) { Debug.Log("[CLIC] lot MP : films non essayés (ajouter « -deck-films »)"); yield break; }
            foreach ((string film, float at) in new[] { ("coup_d_etat_rat", 2.5f), ("fusion_serpent-crapaud-rat-hibou_rat", 1.2f), ("passage_serpent-crapaud-rat-hibou_2_1", 8.6f) })
            {
                FilmPlayer.Stop();
                bool started = FilmPlayer.Play(film, null);
                float t0 = Time.realtimeSinceStartup;
                while (FilmPlayer.Playing && FilmPlayer.DebugTime < at && Time.realtimeSinceStartup - t0 < at + 8f) yield return null;
                string said = FilmWords.DebugShown;
                Check(started && said.Length > 0, "lot MP : le film « " + film + " » porte ses mots en « " + lang + " » (« " + said + " », à " + FilmPlayer.DebugTime.ToString("0.0") + " s)");
                yield return Shot("../langues/unity_film_" + film.Split('_')[0] + "_" + lang + ".png");
            }
            FilmPlayer.Stop();
        }

        /// <summary>Un morceau d'image tel que la carte graphique le montre. Sa place se compte en haut à gauche, dans un dessin de la taille « of ».</summary>
        private static Color32[] Peek(Texture t, RectInt r, Vector2Int of, int w, int h)
        {
            RenderTexture rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB), was = RenderTexture.active;
            bool srgb = GL.sRGBWrite;
            GL.sRGBWrite = QualitySettings.activeColorSpace == ColorSpace.Linear;
            Graphics.Blit(t, rt, new Vector2((float)r.width / of.x, (float)r.height / of.y), new Vector2((float)r.x / of.x, 1f - (float)r.yMax / of.y));
            GL.sRGBWrite = srgb;
            RenderTexture.active = rt;
            var read = new Texture2D(w, h, TextureFormat.RGBA32, false);
            read.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
            Color32[] c = read.GetPixels32();
            Destroy(read);
            RenderTexture.active = was;
            RenderTexture.ReleaseTemporary(rt);
            return c;
        }

        /// <summary>Une image réduite par le calcul : chaque point est la moyenne de sa case.</summary>
        private static Color32[] Shrink(Color32[] big, Vector2Int of, int w, int h)
        {
            var small = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int x0 = x * of.x / w, x1 = (x + 1) * of.x / w, y0 = y * of.y / h, y1 = (y + 1) * of.y / h, n = (x1 - x0) * (y1 - y0);
                    int r = 0, g = 0, b = 0, a = 0;
                    for (int j = y0; j < y1; j++) for (int i = x0; i < x1; i++) { Color32 c = big[j * of.x + i]; r += c.r; g += c.g; b += c.b; a += c.a; }
                    small[y * w + x] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), (byte)(a / n));
                }
            return small;
        }

        /// <summary>L'écart moyen entre deux morceaux, sur 255 (un point invisible des deux côtés compte pour zéro).</summary>
        private static float Gap(Color32[] a, Color32[] b)
        {
            long sum = 0;
            for (int i = 0; i < a.Length; i++)
                if (a[i].a > 0 || b[i].a > 0)
                    sum += Mathf.Max(Mathf.Max(Mathf.Abs(a[i].r - b[i].r), Mathf.Abs(a[i].g - b[i].g)), Mathf.Max(Mathf.Abs(a[i].b - b[i].b), Mathf.Abs(a[i].a - b[i].a)));
            return (float)sum / Mathf.Max(1, a.Length);
        }
    }
}
