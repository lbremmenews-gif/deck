using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// La page d'un héros dans la Collection (24 décembre). Avant : son nom, sa vie, ses styles et son don sur une seule ligne, puis ses cartes.
    /// Maintenant, elle s'ouvre sur une affiche à sa couleur : sa carte de tarot, son nom, ses PV, son don, sa façon de jouer, et ses deux
    /// cartes de départ posées à droite. Melchisédech a la sienne.
    /// Maquette, mêmes mesures (lues dans ce fichier) : node Docs/maquette-vfx/pageheros.js.
    /// </summary>
    public sealed partial class CombatScreen
    {
        // l'affiche : HpX, HpY son coin dans la page ; les autres mesures partent de ce coin
        private const float HpX = 76f, HpY = 14f, HpW = 1768f, HpH = 398f;
        private const float HpArtX = 146f, HpArtW = 194f, HpTextX = 296f, HpTextW = 980f, HpCardX = 1410f, HpCardStep = 214f, HpCardW = 186f, HpCardY = 216f, HpSharedX = 56f;

        private float DrawClassCards(RectTransform c, F.CodexClassV cls)
        {
            if (cls == null) return 100f;
            List<F.CardV> start = cls.cards.Where(k => k.rarity == "depart").ToList();
            bool beside = start.Count > 0 && start.Count <= 2; // plus de deux cartes de départ : elles gardent leur rangée, comme les autres
            Texture2D art = _art != null ? _art.HeroCard(cls.id, out _) : null;
            RectTransform banner = Poster(c, art, Color.Lerp(ClassInk(cls.id), UiKit.Ink, cls.id == "hibou" ? 0.38f : 0.26f), cls.name, cls.maxHp + " PV");
            PosterText(banner, "SON DON", "<b>" + cls.innateName + "</b> : " + cls.innateText, 102f, 23f, 58f, false);
            var lines = TitleMenu.StyleLines(cls.mechanic, cls.mechanicText);
            PosterStyles(banner, cls.id, lines, 200f);
            if (beside)
            {
                TextMeshProUGUI t = Txt(banner, start.Count > 1 ? "SES CARTES DE DÉPART" : "SA CARTE DE DÉPART", 17, UiKit.Hex(0xf0cf7a), true, TextAlignmentOptions.Center, 4);
                PlaceTL(t.rectTransform, HpCardX - 130f + (start.Count - 1) * HpCardStep * 0.5f - 90f, 27f, 440f, 28f);
                for (int i = 0; i < start.Count; i++) ColCard(c, start[i], HpX + HpCardX + i * HpCardStep, HpY + HpCardY, HpCardW);
            }
            return DrawCardGroups(c, cls.cards, HpY + HpH + 26f, null, beside ? "depart" : null);
        }

        private const float HpFacesX = 1312f, HpFacesStep = 126f, HpFacesW = 184f, HpBossW = 560f;

        /// <summary>Une carte d'un éventail posé à droite d'une affiche (image fixe).</summary>
        private void FanCard(RectTransform box, int i, int n, float cx, float step, float w, string sprite)
        {
            float t = i - (n - 1) * 0.5f, h = w * 1.5625f;
            RectTransform card = UiKit.Rect("Carte " + sprite, box);
            Place(card, cx + t * step, HpFanY - 4f + t * t * 4f, w, h);
            Image shade = Img(card, "__aucun", "Ombre"); shade.sprite = null; shade.color = new Color(0.03f, 0.02f, 0.01f, 0.35f); shade.raycastTarget = false; Local(shade.rectTransform, -5f, 7f, w, h);
            Image face = Img(card, sprite, "Dessin"); UiKit.Stretch(face.rectTransform);
            card.localEulerAngles = new Vector3(0f, 0f, -t * 3f);
            HoverLift.Add(face, card, new Vector2(0f, 14f));
        }

        private float DrawBossCards(RectTransform c)
        {
            RectTransform banner = Poster(c, LocArt.Of(HowToCard("melchisedech")), UiKit.Hex(0x3b2d52), "Melchisédech", null);
            PosterText(banner, "LE DERNIER COMBAT", "Le possédé le prend en main et joue ces cartes contre vous.", 108f, 25f, 66f, false, HpTextX, HpBossW);
            PosterText(banner, "SIX VISAGES", "Il prend la tête du héros possédé, et trois cartes faites avec ses dons.", 222f, 25f, 100f, false, HpTextX, HpBossW);
            // ses six têtes en éventail : une petite image par hôte (Docs/maquette-vfx/visages.js), les planches animées pèseraient trop lourd ici
            string[] ids = { "rat", "crapaud", "hibou", "serpent", "poisson", "chien" };
            for (int i = 0; i < ids.Length; i++) FanCard(banner, i, ids.Length, HpFacesX, HpFacesStep, HpFacesW, Profile.Open(ids[i]) ? "visage_" + ids[i] : "carte_fermee");
            return DrawCardGroups(c, _codex.boss, HpY + HpH + 26f, null);
        }

        // « Pour tous » : les cartes sans héros. À droite, les six héros en éventail (les héros pas encore gagnés y sont aussi, la carte retournée).
        private const float HpFanX = 1322f, HpFanStep = 92f, HpFanW = 160f, HpFanY = 190f;

        private float DrawSharedCards(RectTransform c)
        {
            RectTransform banner = Poster(c, null, Color.Lerp(UiKit.Hex(0xb9752f), UiKit.Ink, 0.3f), "Pour tous", null, HpSharedX);
            PosterText(banner, "SANS HÉROS", "Elles vont dans n'importe quel deck.", 108f, 23f, 58f, false, HpSharedX);
            PosterText(banner, "D'OÙ ELLES VIENNENT",
                "<b>Les Atouts</b> : un pour chacun, derrière la Porte de chaque étage.\n<b>Les rares</b> : elles tombent du ciel, un jour d'Enlèvement.\n<b>Les jetons</b> : ils se glissent dans ta main sans demander.", 196f, 22f, 132f, true, HpSharedX);
            string[] ids = { "rat", "crapaud", "hibou", "serpent", "poisson", "chien" };
            for (int i = 0; i < ids.Length; i++)
            {
                float t = i - (ids.Length - 1) * 0.5f, h = HpFanW * 1.5625f;
                Texture2D tex = _art != null ? _art.HeroCard(ids[i], out _) : null;
                bool open = Profile.Open(ids[i]) && tex != null;
                RectTransform card = UiKit.Rect("Carte " + ids[i], banner);
                Place(card, HpFanX + t * HpFanStep, HpFanY + t * t * 5f, HpFanW, h);
                Image shade = Img(card, "__aucun", "Ombre"); shade.sprite = null; shade.color = new Color(0.03f, 0.02f, 0.01f, 0.3f); shade.raycastTarget = false; Local(shade.rectTransform, -5f, 7f, HpFanW, h);
                if (open)
                {
                    RectTransform face = UiKit.Rect("Dessin", card); UiKit.Stretch(face);
                    var ri = face.gameObject.AddComponent<RawImage>(); ri.texture = tex; ri.raycastTarget = false;
                }
                else { Image back = Img(card, "carte_fermee", "Dos"); back.raycastTarget = false; UiKit.Stretch(back.rectTransform); }
                card.localEulerAngles = new Vector3(0f, 0f, -t * 4f);
            }
            return DrawCardGroups(c, _codex.neutral, HpY + HpH + 26f, null);
        }

        /// <summary>L'affiche : sa couleur et ses rayons, la carte de tarot un peu penchée, le nom en grand et les PV sur un cœur.</summary>
        private RectTransform Poster(RectTransform c, Texture2D art, Color hue, string name, string hp, float tx = HpTextX)
        {
            RectTransform box = UiKit.Rect("Affiche " + name, c);
            PlaceTL(box, HpX, HpY, HpW, HpH);
            RectTransform clip = UiKit.Rect("Couleur", box); PlaceTL(clip, 5f, 5f, HpW - 10f, HpH - 10f);
            clip.gameObject.AddComponent<RectMask2D>();
            Image flat = Img(clip, "__aucun", "Aplat"); flat.sprite = null; flat.color = hue; flat.raycastTarget = false; UiKit.Stretch(flat.rectTransform);
            Image rays = Img(clip, "notes_rayons", "Rayons"); rays.raycastTarget = false;
            if (rays.sprite == null) rays.enabled = false;
            rays.color = UiKit.Glow(hue, 0.13f);
            Local(rays.rectTransform, HpArtX - HpW * 0.5f, HpH * 0.02f, 2700f, 2700f); // les rayons partent de la carte du héros
            RectTransform spin = rays.rectTransform;
            _colAnims.Add(now => { if (spin == null) return false; spin.localEulerAngles = new Vector3(0f, 0f, Mathf.Floor(Time.unscaledTime * 8f) * 0.3f % 360f); return true; });
            Image frame = Img(box, "heros_affiche", "Cadre"); frame.raycastTarget = false; UiKit.Stretch(frame.rectTransform);
            if (frame.sprite == null) frame.enabled = false;

            if (art != null)
            {
                float h = HpArtW * 1.5625f;
                RectTransform card = UiKit.Rect("Carte de " + name, box); PlaceTL(card, HpArtX - HpArtW * 0.5f, (HpH - h) * 0.5f, HpArtW, h);
                Image shade = Img(card, "__aucun", "Ombre"); shade.sprite = null; shade.color = new Color(0.03f, 0.02f, 0.01f, 0.35f); shade.raycastTarget = false; Local(shade.rectTransform, 6f, 8f, HpArtW, h);
                RectTransform face = UiKit.Rect("Dessin", card); UiKit.Stretch(face);
                var ri = face.gameObject.AddComponent<RawImage>(); ri.texture = art; ri.raycastTarget = false;
                card.localEulerAngles = new Vector3(0f, 0f, 2.5f);
            }
            TextMeshProUGUI t = Txt(box, name, 60, UiKit.Cream, true, TextAlignmentOptions.MidlineLeft);
            Gothic(t, name);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            float tw = Mathf.Min(620f, t.Measure(name).x);
            PlaceTL(t.rectTransform, tx, 22f, 640f, 76f);
            if (hp == null) return box;
            Image heart = Img(box, "picto_coeur", "PV"); heart.preserveAspect = true; heart.raycastTarget = false;
            PlaceTL(heart.rectTransform, tx + tw + 34f, 38f, 46f, 46f);
            TextMeshProUGUI v = Txt(box, hp, 30, UiKit.Cream, true, TextAlignmentOptions.MidlineLeft);
            PlaceTL(v.rectTransform, tx + tw + 90f, 40f, 200f, 44f);
            return box;
        }

        private const float HpStylesH = 138f, HpStylePic = 42f, HpStyleX = 58f;

        /// <summary>Les façons de jouer, chacune avec sa vignette (les mêmes que sur la fiche du choix du héros : Docs/maquette-vfx/styles.js).</summary>
        private void PosterStyles(RectTransform box, string cls, List<string> lines, float y)
        {
            TextMeshProUGUI head = Txt(box, "SA FAÇON DE JOUER", 17, UiKit.Hex(0xf0cf7a), true, TextAlignmentOptions.MidlineLeft, 4);
            PlaceTL(head.rectTransform, HpTextX, y, HpTextW, 26f);
            float step = HpStylesH / Mathf.Max(1, lines.Count), w = HpTextW - HpStyleX;
            var ts = new List<TextMeshProUGUI>();
            for (int i = 0; i < lines.Count; i++)
            {
                float cy = y + 32f + (i + 0.5f) * step;
                Image pic = Img(box, "style_" + cls + "_" + i, "Vignette " + i); pic.raycastTarget = false;
                Place(pic.rectTransform, HpTextX + HpStylePic * 0.5f, cy, HpStylePic, HpStylePic);
                if (pic.sprite == null) pic.enabled = false;
                TextMeshProUGUI t = Txt(box, lines[i], 22, UiKit.Cream, false, TextAlignmentOptions.MidlineLeft);
                t.textWrappingMode = TextWrappingModes.Normal;
                PlaceTL(t.rectTransform, HpTextX + HpStyleX, cy - step * 0.5f, w, step);
                ts.Add(t);
            }
            // la même taille pour toutes les lignes : celle qui fait tenir la plus longue
            for (float size = 22f; size >= 15f; size -= 0.5f)
            {
                bool fits = true;
                foreach (TextMeshProUGUI t in ts) { t.fontSize = size; fits &= t.Measure(t.text, w, 0f).y <= step + 1f; }
                if (fits) break;
            }
        }

        /// <summary>Un petit titre doré et, dessous, son texte : une phrase, ou une ligne par façon de jouer avec sa puce. Le texte rapetisse s'il dépasse la place.</summary>
        private void PosterText(RectTransform box, string title, string text, float y, float size, float room, bool dots, float tx = HpTextX, float tw = HpTextW)
        {
            TextMeshProUGUI head = Txt(box, title, 17, UiKit.Hex(0xf0cf7a), true, TextAlignmentOptions.MidlineLeft, 4);
            PlaceTL(head.rectTransform, tx, y, tw, 26f);
            string[] lines = text.Split('\n');
            float dx = dots ? 28f : 0f, w = tw - dx;
            var ts = lines.Select(l => { TextMeshProUGUI t = Txt(box, l, size, UiKit.Cream, false, TextAlignmentOptions.TopLeft); t.textWrappingMode = TextWrappingModes.Normal; return t; }).ToList();
            for (float s = size; ; s -= 0.5f)
            {
                float total = 0f;
                foreach (TextMeshProUGUI t in ts) { t.fontSize = s; total += t.Measure(t.text, w, 0f).y + 8f; }
                if (total - 8f <= room || s <= 16f) break;
            }
            float yy = y + 30f;
            foreach (TextMeshProUGUI t in ts)
            {
                float h = t.Measure(t.text, w, 0f).y;
                PlaceTL(t.rectTransform, tx + dx, yy, w, h + 2f);
                if (dots)
                {
                    Image d = Img(box, "__aucun", "Puce"); d.sprite = null; d.color = UiKit.Hex(0xf0cf7a); d.raycastTarget = false;
                    Place(d.rectTransform, tx + 9f, yy + t.fontSize * 0.62f, 9f, 9f); d.rectTransform.localEulerAngles = new Vector3(0f, 0f, 45f);
                }
                yy += h + 8f;
            }
        }
    }
}
