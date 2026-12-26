using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// La scène des avis (24 décembre, « trop austère ») : un fond de couleur plein, des rayons qui tournent par à-coups et un rideau de théâtre,
    /// à la place du noir derrière les comptes rendus. Chaque avis garde toujours la même couleur (tirée de son titre).
    /// Images (avis_rideau, avis_lambrequin) et maquette : Docs/maquette-vfx/avis.js, qui lit les mesures et les couleurs Ns… ci-dessous.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private const float NsCurtainW = 230f, NsValanceH = 112f, NsRays = 0.13f, NsRaysSize = 2600f, NsRaysY = 560f, NsOpen = 0.8f, NsClosedW = 1120f;
        // bleu, sauge, violet : assez sombres pour une phrase crème écrite à même le fond ; puis le vermillon, gardé pour la partie perdue
        private const int NsRed = 3;
        private static readonly Color[] NsFlats = { UiKit.Hex(0x2f548f), UiKit.Hex(0x42694a), UiKit.Hex(0x5d4585), UiKit.Hex(0x96301f) };
        private static readonly Color[] NsCloths = { UiKit.Hex(0x24406f), UiKit.Hex(0x335439), UiKit.Hex(0x47336a), UiKit.Hex(0x6e2015) };

        private static int NoticeHue(string title)
        {
            int h = 0;
            foreach (char c in title ?? "") h = (h * 31 + c) & 0xffff;
            return h % NsRed;
        }

        /// <summary>Pose la scène d'un avis : opaque (aucun mot de l'écran du dessous ne se lit derrière) ; elle prend les clics.</summary>
        private void NoticeStage(string title) => Stage(_noticeLayer, NoticeHue(title), NsRaysY, 0f);

        /// <summary>La scène seule : sa couleur (0 bleu, 1 sauge, 2 violet, NsRed), le centre des rayons (raysY, raysX), et le haut de la frise (sous la barre du jeu, quand elle se voit).</summary>
        private void Stage(RectTransform layer, int hue, float raysY, float top, float raysX = StageW * 0.5f)
        {
            Image flat = Img(layer, "__aucun", "Fond de l'avis"); flat.sprite = null;
            flat.color = NsFlats[hue];
            PlaceTL(flat.rectTransform, -400, -400, StageW + 800, StageH + 800);
            flat.raycastTarget = true;
            Image rays = Img(layer, "notes_rayons", "Rayons");
            rays.raycastTarget = false;
            if (rays.sprite == null) rays.enabled = false;
            rays.color = UiKit.Glow(NsFlats[hue], NsRays);
            Place(rays.rectTransform, raysX, raysY, NsRaysSize, NsRaysSize);
            RectTransform rrt = rays.rectTransform;
            _fezAnim.Add(_ =>
            {
                if (rrt == null) return false;
                // par à-coups, comme les affiches ; à l'heure vraie : l'horloge du combat s'arrête sous une page lue avant lui (PageHoldsFight)
                rrt.localEulerAngles = new Vector3(0f, 0f, Mathf.Floor(Time.realtimeSinceStartup * 8f) * 0.15f % 360f);
                return true;
            });
            // écran plus large que 16/9 : le rideau continue de chaque côté, sinon une bande du fond restait à découvert derrière lui
            foreach (float x in new[] { -400f, StageW - 2f })
            {
                Image wing = Img(layer, "__aucun", "Rideau, hors du cadre"); wing.sprite = null; wing.color = NsCloths[hue]; wing.raycastTarget = false;
                PlaceTL(wing.rectTransform, x, 0f, 402f, StageH);
            }
            NoticeCloth(layer, "avis_rideau", 0f, 0f, NsCurtainW, StageH, hue, false);
            NoticeCloth(layer, "avis_rideau", StageW - NsCurtainW, 0f, NsCurtainW, StageH, hue, true);
            NoticeCloth(layer, "avis_lambrequin", 0f, top, StageW, NsValanceH, hue, false);
        }

        /// <summary>Le rideau s'ouvre sur ce qui vient d'être dessiné (à appeler en dernier) : deux pans fermés qui se retirent, par à-coups.
        /// Rien à faire si l'écran est redessiné après l'ouverture.</summary>
        private void StageOpens(RectTransform layer, int hue, float top, float since)
        {
            if (Now - since > NsOpen) return;
            RectTransform closed = UiKit.Rect("Rideau qui s'ouvre", layer);
            UiKit.Stretch(closed);
            NoticeCloth(closed, "avis_rideau", 0f, 0f, NsClosedW, StageH, hue, false);
            NoticeCloth(closed, "avis_rideau", StageW - NsClosedW, 0f, NsClosedW, StageH, hue, true);
            var left = (RectTransform)closed.GetChild(0);
            var right = (RectTransform)closed.GetChild(1);
            NoticeCloth(closed, "avis_lambrequin", 0f, top, StageW, NsValanceH, hue, false);
            _fezAnim.Add(now =>
            {
                if (closed == null) return false;
                float u = Mathf.Clamp01((Mathf.Floor((now - since) * 15f) / 15f - 0.12f) / (NsOpen - 0.12f));
                if (u >= 1f) { closed.gameObject.SetActive(false); return false; }
                float w = Mathf.Lerp(NsClosedW, NsCurtainW, u * u * (3f - 2f * u));
                Place(left, w * 0.5f, StageH * 0.5f, w, StageH);
                Place(right, StageW - w * 0.5f, StageH * 0.5f, w, StageH);
                return true;
            });
        }

        private void NoticeCloth(RectTransform layer, string sprite, float x, float y, float w, float h, int hue, bool flip)
        {
            Image im = Img(layer, sprite, "Rideau");
            im.raycastTarget = false;
            if (im.sprite == null) im.enabled = false;
            im.color = NsCloths[hue];
            Place(im.rectTransform, x + w * 0.5f, y + h * 0.5f, w, h);   // par son milieu : le rideau de droite se retourne sur place
            if (flip) im.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
        }
    }
}
