using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// Les avis en vignettes (Loïc, 21 décembre, devant le résultat de la fête foraine : « tous les textes c'est tout collé, tout serré,
    /// j'aime pas, rends ça beau, je veux plus voir de texte comme ça… et plus concis aussi »). Une vignette de papier par nouvelle : une
    /// étiquette, un dessin, un titre de quelques mots, une phrase courte ; elles tombent l'une après l'autre. Un avis sans vignettes
    /// (les épreuves) garde ses phrases, mais une par ligne, à gauche, avec de l'air et un filet entre elles.
    /// </summary>
    public sealed partial class CombatScreen
    {
        /// <summary>Tests : le nombre de vignettes du dernier avis (0 : des lignes), et la plus petite écriture qu'il a prise.</summary>
        public int DebugTiles;
        public float DebugTileText;

        /// <summary>Le lieu derrière les vignettes, assombri. Sans lieu : la nuit et une lueur.</summary>
        private static readonly Dictionary<string, string> TileDecors = new Dictionary<string, string>
        {
            { "La Fête foraine", "foire_allee" }, { F.ArcanaGame.PrisonName, "scene_lieu_prison" },
            { "La Planche Ouija", "mini_ouija" }, { "La Statue", "mini_statue" }, { "La Garde de Nuit", "mini_garde" },
            { "La Cassette Maudite", "mini_cassette" }, { "L'Effet Mandela", "mini_mandela" }, { "Zone 51", "mini_zone51" },
            { "La Radio des Nombres", "mini_radio" }, { "Le Direct du Pape Reptilien", "mini_pape" }
        };

        /// <summary>Tests : montre cet avis tout de suite, par-dessus l'écran du moment.</summary>
        public void DebugShowNotice(F.NoticeV n)
        {
            if (_v == null || !_v.hasFlow || _v.flow == null) return;
            ClearNotice();
            _noticeFlow = _v.flow;
            DrawNoticeV2(_v.playerId, n);
        }

        /// <summary>Pas de ligne qui commence par « : » ou « » », ni de dernier mot tout seul : ces mots-là restent avec leur voisin.</summary>
        private static string KeepTogether(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            s = System.Text.RegularExpressions.Regex.Replace(s, "(?:« )?[^\\s<>«»]+ [:;!?»]|« [^\\s<>«»]+", m => "<nobr>" + m.Value + "</nobr>");
            return System.Text.RegularExpressions.Regex.Replace(s, "[^\\s<>]+ [^\\s<>]{1,7}$", m => "<nobr>" + m.Value + "</nobr>");
        }

        private void NoticeBack(string title)
        {
            Image veil = Img(_noticeLayer, "__aucun", "Voile"); veil.sprite = null;
            veil.color = ReportNight; // opaque : aucun mot de l'écran du dessous ne se lit derrière
            PlaceTL(veil.rectTransform, -400, -400, StageW + 800, StageH + 800);
            veil.raycastTarget = true;
            if (TileDecors.TryGetValue(title ?? "", out string decor) && SceneBack(_noticeLayer, decor))
            {
                Image dark = Img(_noticeLayer, "__aucun", "Pénombre"); dark.sprite = null;
                dark.color = new Color(0.07f, 0.05f, 0.09f, 0.95f); // mélange linéaire : à 0,9 la pancarte du décor se lisait sous le ruban
                PlaceTL(dark.rectTransform, 0, 0, StageW, StageH);
                // le haut de l'image du lieu est vide : la barre du jeu passe d'habitude devant
                Image cap = Img(_noticeLayer, "__aucun", "Haut"); cap.sprite = null; cap.color = ReportNight;
                PlaceTL(cap.rectTransform, 0, 0, StageW, 64f);
            }
            Image glow = Img(_noticeLayer, "scene_halo_or", "Lueur");
            if (glow.sprite == null) glow.enabled = false;
            glow.color = new Color(1f, 0.86f, 0.6f, 0.32f);
            Place(glow.rectTransform, 960, 540, 1900, 1100);
        }

        private void NoticeRibbon(string title, float cy)
        {
            Image rib = Img(_noticeLayer, "ruban_titre", "Ruban");
            Place(rib.rectTransform, 960, cy, 860, 92);
            rib.color = UiKit.Hex(0xe8573f);
            TextMeshProUGUI t = Txt(rib.rectTransform, Caps(title), 36, UiKit.Cream, true, TextAlignmentOptions.Center, 7);
            Local(t.rectTransform, 0, -2, 700, 64);
            t.enableAutoSizing = true; t.fontSizeMin = 18; t.fontSizeMax = 36;
        }

        private void NoticeSuite(int seat, int id)
        {
            Image wordBack = Img(_noticeLayer, "__aucun", "Fond du mot"); wordBack.sprite = null;
            wordBack.color = ReportNight;
            Place(wordBack.rectTransform, 1846, 1028, 170, 34);
            SuiteTab(_noticeLayer, "suite", () => { if (id >= UpgradeIds) _upgradeSeen[seat] = id - UpgradeIds; else _noticeSeen[seat] = id; ClearNotice(); });
        }

        /// <summary>L'avis en vignettes ; faux s'il n'en a pas.</summary>
        private bool DrawTiles(int seat, F.NoticeV n)
        {
            DebugTiles = 0;
            if (n == null || n.tiles == null || n.tiles.Count == 0) return false;
            DebugNoticeSceneId = "";
            List<F.TileV> tiles = n.tiles.Take(8).ToList();
            bool two = tiles.Count > 5;
            NoticeBack(n.title);
            NoticeRibbon(n.title, two ? 142f : 158f);
            int cols = two ? (tiles.Count + 1) / 2 : tiles.Count;
            float gap = two ? 32f : cols >= 5 ? 28f : 48f;
            float w = Mathf.Min(two ? 390f : 400f, ((two ? 1560f : 1700f) - (cols - 1) * gap) / cols);   // sur deux rangées, la dernière vignette s'arrête avant la flèche « suite »
            float h = two ? 350f : tiles.Any(t => (t.text ?? "").Length > 90) ? 610f : 530f;
            DebugTileText = 99f;
            for (int i = 0; i < tiles.Count; i++)
            {
                int row = two ? i / cols : 0, inRow = two ? Mathf.Min(cols, tiles.Count - row * cols) : cols;
                float cx = 960f + ((two ? i % cols : i) - (inRow - 1) * 0.5f) * (w + gap);
                float cy = two ? 398f + row * (h + 34f) : 565f;
                DrawTile(tiles[i], cx, cy, w, h, i % 2 == 0 ? -0.7f : 0.8f, two, 0.08f + i * 0.13f);
            }
            if (!two && !string.IsNullOrEmpty(n.sub)) ShoutBand(_noticeLayer, n.sub, "micro_ouvert", 960f, 246f, 640f, 54f, 24f); // la fin des Backrooms : on rallume
            DebugTiles = tiles.Count;
            DebugNoticeSheet = new Rect(960f - (cols * (w + gap) - gap) * 0.5f, two ? 223f : 565f - h * 0.5f, cols * (w + gap) - gap, two ? 2f * h + 34f : h);
            NoticeSuite(seat, n.id);
            return true;
        }

        private void DrawTile(F.TileV t, float cx, float cy, float w, float h, float tilt, bool small, float delay)
        {
            RectTransform paper = Ticket(_noticeLayer, "", "", "", cx, cy, w, h, tilt, null);
            paper.name = "Vignette " + t.big;
            float top = -h * 0.5f, inner = w - 56f;
            // l'étiquette
            TextMeshProUGUI tag = Txt(paper, Caps(t.tag), small ? 16 : 19, UiKit.Red, true, TextAlignmentOptions.Center, 4);
            tag.enableAutoSizing = true; tag.fontSizeMin = 12; tag.fontSizeMax = small ? 16 : 19;
            Local(tag.rectTransform, 0, top + (small ? 28f : 38f), inner, 28);
            // le dessin
            float ph = small ? 112f : 236f, py = top + (small ? 48f : 66f) + ph * 0.5f;
            TilePicture(paper, t, py, inner, ph);
            if (!string.IsNullOrEmpty(t.badge))
            {
                Image bd = Img(paper, t.badge, "Insigne");
                if (bd.sprite == null) bd.enabled = false;
                bd.preserveAspect = true;
                Local(bd.rectTransform, ph * 0.36f, py + ph * 0.34f, ph * 0.38f, ph * 0.44f);
            }
            // le titre
            float by = py + ph * 0.5f + (small ? 10f : 18f), bh = small ? 40f : 78f;
            TextMeshProUGUI big = Txt(paper, t.big, small ? 24 : 33, UiKit.Ink, true, TextAlignmentOptions.Center);
            big.textWrappingMode = TextWrappingModes.Normal;
            big.enableAutoSizing = true; big.fontSizeMin = 16; big.fontSizeMax = small ? 24 : 33;
            Local(big.rectTransform, 0, by + bh * 0.5f, inner, bh);
            float ty = by + bh + (small ? 6f : 12f);
            // la jauge, ou un petit filet
            if (t.goal > 0)
            {
                float bw = Mathf.Min(270f, inner), full = bw * Mathf.Clamp01(t.have / (float)t.goal);
                Image back = Img(paper, "__aucun", "Jauge"); back.sprite = null; back.color = UiKit.Hex(0xd6cbb0);
                Local(back.rectTransform, 0, ty + 12f, bw, 22f);
                UiKit.InkOutline(back.gameObject, 3f);
                Image fill = Img(paper, "__aucun", "Plein"); fill.sprite = null; fill.color = TopGold;
                Local(fill.rectTransform, (full - bw) * 0.5f, ty + 12f, full, 22f);
                ty += 34f;
            }
            else
            {
                Image line = Img(paper, "__aucun", "Filet"); line.sprite = null; line.color = new Color(UiKit.Red.r, UiKit.Red.g, UiKit.Red.b, 0.7f);
                Local(line.rectTransform, 0, ty, 64f, 3f);
                ty += small ? 8f : 16f;
            }
            string says = t.goal > 0 ? t.have + " dents sur " + t.goal + (string.IsNullOrEmpty(t.text) ? "" : "\n" + t.text) : t.text ?? "";
            if (says.Length > 0)
            {
                float th = h * 0.5f - (small ? 16f : 26f) - ty;
                TextMeshProUGUI tx = Txt(paper, KeepTogether(says), small ? 19 : 24, UiKit.Ink, false, TextAlignmentOptions.Top);
                tx.textWrappingMode = TextWrappingModes.Normal;
                tx.lineSpacing = small ? 4f : 12f;
                tx.enableAutoSizing = true; tx.fontSizeMin = 15; tx.fontSizeMax = small ? 19 : 24;
                Local(tx.rectTransform, 0, ty + th * 0.5f, inner, th);
                tx.ForceMeshUpdate();
                DebugTileText = Mathf.Min(DebugTileText, tx.fontSize);
            }
            TileDrop.Add(paper, delay);
        }

        /// <summary>Le dessin d'une vignette : la carte vivante du héros, la relique, l'illustration de la carte, ou une pièce dessinée.</summary>
        private void TilePicture(RectTransform paper, F.TileV t, float y, float w, float h)
        {
            if (t.kind == "heros")
            {
                string cls = _noticeFlow != null && _noticeFlow.seats != null ? ClassOf(_noticeFlow, t.player) : "";
                float cw = h * ReportCardW / ReportCardH;
                RectTransform card = BigCard(paper, FlipNamed(cls), Deck.Vfx.CardFlipbook.Columns, Deck.Vfx.CardFlipbook.Rows, 12, 12f, 0, 0, cw, h, 0f);
                Local(card, 0, y, cw, h);
                return;
            }
            Texture2D tex = t.kind == "relique" ? RelicTex(t.id) : t.kind == "carte" ? Resources.Load<Texture2D>("CardArt/" + t.id) : null;
            if (tex != null)
            {
                float k = Mathf.Min(w / tex.width, h * (t.kind == "relique" ? 0.84f : 0.9f) / tex.height), tw = tex.width * k, th = tex.height * k;
                RectTransform rt = UiKit.Rect("Dessin", paper);
                var ri = rt.gameObject.AddComponent<RawImage>();
                ri.texture = tex; ri.raycastTarget = false;
                Local(rt, 0, y, tw, th);
            }
            else
            {
                Image im = Img(paper, t.kind == "carte" ? "carte_cadre_atout" : t.id, "Dessin");
                if (im.sprite == null) im.enabled = false;
                im.preserveAspect = true;
                Local(im.rectTransform, 0, y, Mathf.Min(w, 260f), h * (t.kind == "carte" ? 1f : 0.86f));
            }
            // à qui : le signe du héros, au coin du dessin
            string owner = t.player >= 0 && _noticeFlow != null && _noticeFlow.seats != null ? ClassOf(_noticeFlow, t.player) : "";
            if (owner.Length > 0)
            {
                float s = h > 200f ? 56f : 40f;
                Image sg = Img(paper, "signe_" + owner, "À " + owner);
                if (sg.sprite == null) sg.enabled = false;
                Local(sg.rectTransform, -w * 0.5f + s * 0.4f, -paper.sizeDelta.y * 0.5f + s * 0.5f + 12f, s, s);
            }
        }

        /// <summary>Un avis sans vignettes : une phrase par ligne, à gauche, une puce, un filet et de l'air entre elles.</summary>
        private void DrawNoticeRows(int seat, F.NoticeV n)
        {
            NoticeBack(n.title);
            const float w = 1180f, pad = 64f, textW = w - 2f * pad - 48f;
            List<string> lines = n.lines.Where(s => !string.IsNullOrEmpty(s)).Take(7).ToList();
            float size = 28f, gap = 44f, total = 0f;
            var texts = new List<TextMeshProUGUI>();
            var heights = new List<float>();
            foreach (string l in lines)
            {
                TextMeshProUGUI t = Txt(_noticeLayer, KeepTogether(l), size, UiKit.Ink, false, TextAlignmentOptions.TopLeft);
                t.textWrappingMode = TextWrappingModes.Normal;
                t.lineSpacing = 10f;
                texts.Add(t);
            }
            for (int pass = 0; pass < 3; pass++)
            {
                heights.Clear(); total = 0f;
                foreach (TextMeshProUGUI t in texts) { t.fontSize = size; float lh = t.Measure(t.text, textW, 0f).y; heights.Add(lh); total += lh; }
                total += gap * Mathf.Max(0, lines.Count - 1);
                if (total <= 580f) break;
                size -= 3f; gap -= 6f;
            }
            float h = Mathf.Max(200f, total + 2f * pad), top = 537f - h * 0.5f;
            NoticeRibbon(n.title, Mathf.Max(120f, top - 72f));
            RectTransform sheet = Ticket(_noticeLayer, "", "", "", 960f, 537f, w, h, 0f, null);
            sheet.name = "Feuille";
            float y = top + (h - total) * 0.5f;
            for (int i = 0; i < texts.Count; i++)
            {
                texts[i].transform.SetAsLastSibling();
                PlaceTL(texts[i].rectTransform, 960f - w * 0.5f + pad + 48f, y, textW, heights[i] + 4f);
                Image dot = Img(_noticeLayer, "notes_puce", "Puce");
                dot.preserveAspect = true;
                Place(dot.rectTransform, 960f - w * 0.5f + pad + 12f, y + size * 0.62f, 24f, 24f);
                y += heights[i];
                if (i < texts.Count - 1)
                {
                    Image line = Img(_noticeLayer, "__aucun", "Filet"); line.sprite = null;
                    line.color = new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0.16f);
                    PlaceTL(line.rectTransform, 960f - w * 0.5f + pad + 48f, y + gap * 0.5f - 1f, textW, 2f);
                }
                y += gap;
            }
            DebugTileText = size;
            DebugNoticeSheet = new Rect(960f - w * 0.5f, top, w, h);
            NoticeSuite(seat, n.id);
        }
    }

    /// <summary>Une vignette qui se pose : elle descend de 40 px et apparaît, après son tour d'attente. Immobile pendant les essais.</summary>
    public sealed class TileDrop : MonoBehaviour
    {
        private const float Dur = 0.28f, From = 40f;
        private RectTransform _rt;
        private CanvasGroup _cg;
        private Vector2 _home;
        private float _at;
        private static readonly bool Still = Environment.GetCommandLineArgs().Any(a => a.StartsWith("-deck-", StringComparison.Ordinal));

        public static void Add(RectTransform rt, float delay)
        {
            if (Still) return;
            var d = rt.gameObject.AddComponent<TileDrop>();
            d._rt = rt; d._home = rt.anchoredPosition; d._at = Time.unscaledTime + delay;
            d._cg = rt.gameObject.AddComponent<CanvasGroup>();
            d._cg.blocksRaycasts = false;
            d.Pose(0f);
        }

        private void Pose(float k)
        {
            float e = 1f - (1f - k) * (1f - k) * (1f - k);
            _rt.anchoredPosition = _home + new Vector2(0f, From * (1f - e));
            _cg.alpha = k;
        }

        private void Update()
        {
            float k = Mathf.Clamp01((Time.unscaledTime - _at) / Dur);
            Pose(k);
            if (k >= 1f) enabled = false;
        }
    }
}
