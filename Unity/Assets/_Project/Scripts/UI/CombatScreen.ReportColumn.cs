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
            TextMeshProUGUI body = ReportText(papers, text, RpMost, out float bodyH);
            float sheet = text.Length > 0 ? Mathf.Max(RpHauts[0], bodyH + RpPad) : 0f;
            float ownH = 0f;
            TextMeshProUGUI own = mine.Length > 0 ? ReportText(papers, mine, 200f, out ownH) : null;
            float second = own != null ? Mathf.Max(RpHauts[0], ownH + 40f + 52f) : 0f;

            float total = TitleH + Mathf.Max(0f, sheet - RpTuck) + (own != null ? 16f + second : 0f) + (foot ? RpGap + RpButton : 0f);
            float y = Mathf.Max(RpTop, RpMid - total * 0.5f), ribbonY = y + TitleH * 0.5f;
            y += TitleH - RpTuck;
            if (sheet > 0f)
            {
                ReportSheet(papers, "Feuille", y, sheet);
                Place(body.rectTransform, RpX, y + RpTuck * 0.5f + sheet * 0.5f, RpText + 8f, bodyH + 6f);
                body.transform.SetAsLastSibling();
                y += sheet;
            }
            else { body.gameObject.SetActive(false); y += RpTuck; }
            DebugNoticeSheet = new Rect(RpX - RpW * 0.5f, ribbonY - TitleH * 0.5f, RpW, y - ribbonY + TitleH * 0.5f);
            if (own != null)
            {
                y += 16f;
                ReportSheet(papers, "Feuille pour moi", y, second);
                TextMeshProUGUI head = SceneText(papers, mineHead, 24f, 15f, SceneRust, true, false);
                Place(head.rectTransform, RpX, y + 38f, RpText, 34f);
                Place(own.rectTransform, RpX, y + 56f + (second - 74f) * 0.5f, RpText + 8f, ownH + 6f);
                own.transform.SetAsLastSibling();
                y += second;
            }
            Image rib = Img(papers, "ruban_titre", "Ruban");
            rib.raycastTarget = false; rib.color = UiKit.Hex(0xe8573f);
            Place(rib.rectTransform, RpX, ribbonY, RpRibbon + 20f, TitleH + 6f);
            TextMeshProUGUI t = SceneText(rib.rectTransform, Proper(title), 46f, 24f, UiKit.Cream, true, false);
            Local(t.rectTransform, 0f, -1f, RpRibbon - 90f, 60f);
            return y + RpGap + RpButton * 0.5f;
        }

        /// <summary>Un texte de compte rendu à la plus grande taille qui tient dans most pixels de haut ; height : la place qu'il prend.</summary>
        private TextMeshProUGUI ReportText(Transform parent, string s, float most, out float height)
        {
            TextMeshProUGUI t = SceneText(parent, s, RpBody, 18f, UiKit.Ink, false, true);
            t.enableAutoSizing = false;
            t.lineSpacing = 4f; t.paragraphSpacing = 34f;
            float size = RpBody;
            height = 0f;
            for (; size >= 18f; size--)
            {
                t.fontSize = size;
                height = s.Length > 0 ? t.Measure(s, RpText, 0f).y : 0f;
                if (height <= most) break;
            }
            height = Mathf.Min(height, most);
            return t;
        }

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
