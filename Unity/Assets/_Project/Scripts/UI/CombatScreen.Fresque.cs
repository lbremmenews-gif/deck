using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// La fresque de l'étage (24 décembre, « trop austère ») : au dos des cases pas encore découvertes, un grand paysage coupé en carreaux
    /// (les blés et l'échelle, les astres, le jardin, la mer, la cité, Salem). Au départ on voit le tableau entier ; chaque case retournée en
    /// enlève un morceau. Le dessin est le même à chaque partie : il ne dit rien de ce qui est caché.
    /// Images : Docs/maquette-vfx/fresques.js (Resources/Decors/fresque_1 à 6, Resources/Ui/case_trait). Sans elles, le motif pâle d'avant reste.
    /// </summary>
    public sealed partial class CombatScreen
    {
        /// <summary>La case dessinée fait 0,9 de sa place ; la peinture s'arrête sous le trait d'encre, à 0,88 de la case.</summary>
        private const float FresqueTile = 0.9f, FresqueInset = 0.88f;

        /// <summary>
        /// Pose sur le dos d'une case son morceau de fresque, puis le trait d'encre de la case par-dessus. « s » : le côté de la case dessinée.
        /// Une carte qui n'est pas carrée prend le milieu du tableau. Faux s'il n'y a pas de fresque pour cet étage.
        /// </summary>
        private bool FresquePiece(Image back, F.GridV g, int x, int y, float s)
        {
            if (back == null || g.floors <= 1 || g.theme < 1 || g.theme > 6 || _art == null || _art.Ui("case_trait") == null || _art.Ui("case_tuile") == null) return false;
            Texture2D whole = GreyboxArt.Extra("Decors/fresque_" + g.theme);
            if (whole == null) return false;
            int span = GridSpan(g);
            float u = (x + 0.5f + (span - Mathf.Max(1, g.n)) * 0.5f) / span, v = 1f - (y + 0.5f + (span - GridRows(g)) * 0.5f) / span;
            float side = FresqueTile * FresqueInset / span, px = s * FresqueInset;

            RectTransform rt = UiKit.Rect("Fresque", back.transform);
            RawImage piece = rt.gameObject.AddComponent<RawImage>();
            piece.texture = whole; piece.raycastTarget = false;
            piece.uvRect = new Rect(u - side * 0.5f, v - side * 0.5f, side, side);
            Local(rt, 0f, 0f, px, px);
            Image ink = Img(back.transform, "case_trait", "Trait de la case");
            ink.raycastTarget = false;
            Local(ink.rectTransform, 0f, 0f, s, s);
            return true;
        }
    }
}
