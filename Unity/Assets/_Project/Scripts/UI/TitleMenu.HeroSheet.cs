using System.Collections.Generic;
using System.Text.RegularExpressions;
using Deck.Rules.Arcana;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// La fiche du héros au moment de le choisir (24 décembre, « tous les textes c'est tout collé »). Avant : trois lignes à puces en petit, sous un
    /// titre, et le même « 30 pièces » pour tout le monde. Maintenant : une vignette dessinée par façon de jouer, son nom en grand, sa phrase dessous.
    /// Maquette et vignettes (style_<héros>_<n°>) : Docs/maquette-vfx/styles.js, qui lit les mesures Hs… ci-dessous.
    /// </summary>
    public sealed partial class TitleMenu
    {
        // depuis le haut de la fiche (680 de haut) ; la marge rouge finit 80 px après son bord gauche
        private const float HsHpY = 180f, HsRuleY = 212f, HsRow = 262f, HsStep = 84f, HsPic = 74f, HsTextX = 98f, HsName = 24f, HsLine = 21f;
        private const float HsSepY = 487f, HsGiftY = 571f;

        private static readonly Regex HsNamed = new Regex(@"^<b>(.+?)</b>\s*[:：]\s*(.+)$", RegexOptions.Compiled | RegexOptions.Singleline);

        /// <summary>Pour l'essai : vignettes de style introuvables pour le héros montré.</summary>
        public string DebugStyleMissing = "";

        private void HeroSheet(RectTransform ink, HeroClass hc, string cls, float fx, float fy, float fw)
        {
            float left = fx + 80f, width = fw - 130f, mid = fx + fw * 0.5f + 20f;
            Color soft = UiKit.Hex(0x2a2520);
            Image heart = Img(ink, "picto_coeur", "Coeur"); Place(heart.rectTransform, left + 18f, fy + HsHpY, 36, 36);
            TextMeshProUGUI hp = Txt(ink, hc != null ? hc.MaxHp + " PV" : "", 28, UiKit.Hex(0xa8321f), true, TextAlignmentOptions.MidlineLeft);
            PlaceTL(hp.rectTransform, left + 46f, fy + HsHpY - 20f, 200f, 40f);
            Image filet = Img(ink, "notes_filet", "Filet");
            Place(filet.rectTransform, mid, fy + HsRuleY, fw - 140f, filet.sprite != null ? 16 : 2);
            if (filet.sprite == null) filet.color = UiKit.Ink;

            List<string> styles = HeroStyles(hc);
            DebugHeroStyleLines = styles.Count; DebugHeroStyleSize = HsLine; DebugStyleMissing = "";
            // s'il n'y en a que deux, elles se partagent la place des trois
            float step = HsStep * 3f / Mathf.Clamp(styles.Count, 2, 6), first = fy + HsRow + (step - HsStep) * 0.5f;
            for (int i = 0; i < styles.Count; i++)
            {
                float y = first + i * step;
                Image pic = Img(ink, "style_" + cls + "_" + i, "Vignette " + i);
                Place(pic.rectTransform, left + HsPic * 0.5f, y, HsPic, HsPic);
                if (pic.sprite == null) { pic.enabled = false; DebugStyleMissing += " style_" + cls + "_" + i; }
                HeroStyleRow(ink, styles[i], left + HsTextX, y, width - HsTextX, step - 6f);
            }

            // le don de naissance, dans un médaillon au soleil
            Image sep = Img(ink, "notes_trait", "Trait");
            if (sep.sprite == null) sep.color = UiKit.Ink;
            sep.color = new Color(sep.color.r, sep.color.g, sep.color.b, 0.5f);
            Place(sep.rectTransform, mid, fy + HsSepY, fw - 140f, sep.sprite != null ? 8 : 1);
            Image medal = Img(ink, "fiche_medaillon", "Médaillon");
            if (medal.sprite != null) { Place(medal.rectTransform, left + 54f, fy + HsGiftY, 120, 120); _ficheMedal = medal.rectTransform; } else medal.enabled = false;
            Image sign = Img(ink, "signe_" + cls, "Atout"); Place(sign.rectTransform, left + 54f, fy + HsGiftY, 58, 58);
            float gx = left + 134f, gw = width - 134f;
            TextMeshProUGUI dh = Txt(ink, "DON DE NAISSANCE", 16, UiKit.Red, true, TextAlignmentOptions.MidlineLeft, 4);
            PlaceTL(dh.rectTransform, gx, fy + 509f, gw, 26f);
            TextMeshProUGUI an = Txt(ink, hc != null ? hc.InnateName : "", 28, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft);
            PlaceTL(an.rectTransform, gx, fy + 535f, gw, 40f);
            TextMeshProUGUI at = Txt(ink, hc != null ? hc.InnateText : "", HsLine, soft, false, TextAlignmentOptions.TopLeft);
            at.textWrappingMode = TextWrappingModes.Normal;
            PlaceTL(at.rectTransform, gx, fy + 579f, gw, 68f); // finit à 647, le filet du bas est à 665
            at.enableAutoSizing = true; at.fontSizeMin = 14; at.fontSizeMax = HsLine; // trois lignes dans la fiche étroite de la table : il rétrécit
        }

        /// <summary>« La Pluie : des Babioles… » : le nom en grand, la phrase dessous. La phrase entière est traduite d'abord, puis coupée.</summary>
        private void HeroStyleRow(RectTransform ink, string style, float x, float y, float w, float room)
        {
            Color soft = UiKit.Hex(0x2a2520);
            TextMeshProUGUI line = Txt(ink, style, HsLine, soft, false, TextAlignmentOptions.TopLeft);
            line.textWrappingMode = TextWrappingModes.Normal;
            Match m = line is LocText shown ? HsNamed.Match(shown.Shown) : HsNamed.Match(style);
            float head = 0f; string said = line is LocText all ? all.Shown : style;
            TextMeshProUGUI name = null;
            if (m.Success)
            {
                head = 32f;
                name = Txt(ink, "", HsName, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft, 1);
                string body = m.Groups[2].Value;
                body = char.ToUpperInvariant(body[0]) + body.Substring(1);
                if (name is LocText n) n.Put(style, m.Groups[1].Value); else name.text = m.Groups[1].Value;
                if (line is LocText l) l.Put(style, body); else line.text = body;
                said = body;
            }
            // la phrase rétrécit si elle déborde ; le tout reste centré sur la vignette
            float h = 0f;
            for (float size = HsLine; size >= 14f; size -= 1f)
            {
                line.fontSize = size;
                h = line.GetPreferredValues(said, w, 0f).y; // « said » est déjà traduite : Measure la traduirait une seconde fois
                DebugHeroStyleSize = Mathf.Min(DebugHeroStyleSize, size);
                if (head + h <= room) break;
            }
            float top = y - (head + h) * 0.5f;
            if (name != null) PlaceTL(name.rectTransform, x, top, w, head);
            PlaceTL(line.rectTransform, x, top + head, w, h + 4f);
        }
    }
}
