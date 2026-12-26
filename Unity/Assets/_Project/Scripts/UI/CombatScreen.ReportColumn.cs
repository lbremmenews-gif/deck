using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Un compte rendu de la grande carte (« Le Gardien parle », « Le Trésor »…) et un avis lu dans son lieu : le ruban du titre et une feuille à la
    /// mesure du texte, la même matière que la colonne des votes (SceneColumn). Avant le 24 décembre, une feuille de 860 × 550 était peinte dans
    /// chaque lieu, aux trois quarts vide, avec deux lignes de 26 px en haut ; elle cachait tout le côté droit du décor.
    /// Le mot pour un seul joueur (la lucarne du Christ cosmique) a sa propre feuille, dessous.
    /// </summary>
    public sealed partial class CombatScreen
    {
        // Les mêmes mesures que la maquette (Docs/maquette-vfx/scenekit.js, COMPTE) : changer les deux ensemble. RpHauts : une image par hauteur.
        private const float RpX = 1313f, RpW = 800f, RpRibbon = 720f, RpText = 700f, RpTuck = 22f, RpPad = 66f, RpMid = 450f, RpTop = 96f, RpBody = 32f, RpGap = 26f, RpButton = 72f, RpMost = 440f;
        private static readonly float[] RpHauts = { 120f, 165f, 225f, 305f, 410f };

        /// <summary>
        /// Pose le ruban, la feuille et, s'il y en a un, le mot privé ; rend le milieu de la ligne d'en dessous (CONTINUER, ou l'attente des autres).
        /// foot : cette ligne existe (l'ensemble se centre avec elle).
        /// </summary>
        private float ReportColumn(Transform parent, string title, string text, string mine, string mineHead, bool foot)
        {
            RectTransform papers = UiKit.Rect("Compte rendu", parent); UiKit.Stretch(papers);
            text = string.IsNullOrEmpty(text) ? "" : string.Join("\n", text.Split('\n').Select(KeepTogether));
            mine = string.IsNullOrEmpty(mine) ? "" : KeepTogether(mine);
            SaidLines body = text.Length > 0 ? ReportText(papers, text, RpMost) : null;
            float sheet = body != null ? Mathf.Max(RpHauts[0], body.Height + RpPad) : 0f;
            SaidLines own = mine.Length > 0 ? ReportText(papers, mine, 200f) : null;
            float second = own != null ? Mathf.Max(RpHauts[0], own.Height + 40f + 52f) : 0f;

            float total = TitleH + Mathf.Max(0f, sheet - RpTuck) + (own != null ? 16f + second : 0f) + (foot ? RpGap + RpButton : 0f);
            float y = Mathf.Max(RpTop, RpMid - total * 0.5f), ribbonY = y + TitleH * 0.5f;
            y += TitleH - RpTuck;
            if (body != null)
            {
                ReportSheet(papers, "Feuille", y, sheet);
                body.Lay(Place, RpX, y + (RpTuck + sheet - body.Height) * 0.5f);
                y += sheet;
            }
            else y += RpTuck;
            DebugNoticeSheet = new Rect(RpX - RpW * 0.5f, ribbonY - TitleH * 0.5f, RpW, y - ribbonY + TitleH * 0.5f);
            if (own != null)
            {
                y += 16f;
                ReportSheet(papers, "Feuille pour moi", y, second);
                TextMeshProUGUI head = SceneText(papers, mineHead, 24f, 15f, SceneRust, true, false);
                Place(head.rectTransform, RpX, y + 38f, RpText, 34f);
                own.Lay(Place, RpX, y + 56f + (second - 74f - own.Height) * 0.5f);
                y += second;
            }
            Image rib = Img(papers, "ruban_titre", "Ruban");
            rib.raycastTarget = false; rib.color = UiKit.Hex(0xe8573f);
            Place(rib.rectTransform, RpX, ribbonY, RpRibbon + 20f, TitleH + 6f);
            TextMeshProUGUI t = SceneText(rib.rectTransform, Proper(title), 46f, 24f, UiKit.Cream, true, false);
            Local(t.rectTransform, 0f, -1f, RpRibbon - 90f, 60f);
            return y + RpGap + RpButton * 0.5f;
        }

        /// <summary>Les phrases d'un compte rendu, à la plus grande taille qui tient dans most pixels de haut (CombatScreen.SaidLines.cs).</summary>
        private SaidLines ReportText(Transform parent, string text, float most) => new SaidLines(text, line =>
        {
            TextMeshProUGUI t = SceneText(parent, line, RpBody, 18f, UiKit.Ink, false, true);
            t.lineSpacing = 4f;
            return t;
        }).Fit(RpText, most, RpBody, 18f, 0.5f);

        /// <summary>J'ai lu, on attend les autres : la ligne a son papier, à la place du bouton (grise sur les nuages, elle ne se lisait pas).</summary>
        private void ReportWait(string s, float y)
        {
            Paper(_phase, "scene_billet_recit_1", "Attente", RpX, y - 34f, 620f, 68f, UiKit.Hex(0xf1ead7));
            WaitLine(_phase, s, y, RpX, 560f);
        }

        private void ReportSheet(Transform parent, string name, float top, float h)
        {
            int best = 0;
            for (int i = 1; i < RpHauts.Length; i++) if (Mathf.Abs(RpHauts[i] - h) < Mathf.Abs(RpHauts[best] - h)) best = i;
            Paper(parent, "scene_compte_" + (best + 1), name, RpX, top, RpW, h, UiKit.Hex(0xf1ead7));
        }
    }
}
