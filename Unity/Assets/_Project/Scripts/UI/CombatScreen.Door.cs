using System;
using System.Collections.Generic;
using System.Linq;
using Deck.Authority;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;
using FK = Deck.Rules.Flow.IntentKind;

namespace Deck.UI
{
    /// <summary>
    /// « Sous la porte » (demande de Loïc du 8 décembre) et la fausse piste du possédé (21 décembre).
    ///   - Une fiche trouvée sous sa porte le dit sur son billet (« sous ta porte ») : elle vient de la Taupe, et dit vrai.
    ///   - Le possédé : sur la page noire, « DONNER UNE FAUSSE PISTE », puis un joueur. À la fin du combat, la Taupe la lui remet à la place de la vraie.
    /// </summary>
    public sealed partial class CombatScreen
    {
        public int DebugPlantRows;
        public void DebugOpenPlant() => ShowPlantPopup();

        private const string DoorTip = "Trouvée sous ta porte, sans annonce. Elle vient de la Taupe : elle dit vrai.";
        private const string PisteTip = "Une piste de la Taupe dit vrai. Mais une fois par étage, le possédé peut l'échanger contre une fausse.";

        /// <summary>Le titre d'un billet : d'où vient la fiche (trouvée sous la porte, ou donnée par le jeu).</summary>
        private string FicheHeadFull(F.FicheV fi)
        {
            if (fi.slipped && fi.kind == 3) return "Combat n° " + fi.answer + " · sous ta porte";
            return FicheHead(fi);
        }

        // ------------------------------------------------------------------ la fausse piste du possédé

        /// <summary>Page noire : où en est la fausse piste, en une ligne.</summary>
        private string PlantLine(F.FlowView f)
            => f.plantsLeft <= 0 ? "Déjà remise à cet étage." : f.plantTarget >= 0 ? "La Taupe la remettra " + ToWhom(SeatName(f.plantTarget)) + "." : "Encore une à cet étage.";

        /// <summary>Page noire : le bouton qui ouvre la fenêtre, tant que la fausse piste n'est pas partie.</summary>
        private void PlantButton(RectTransform panel, F.FlowView f, float y)
        {
            if (!f.clues || f.plantsLeft <= 0) return;
            // 440 de large, sous la page de gauche : son bord droit s'arrête avant « FERMER »
            Button b = KitButton(panel, "bouton_sombre", f.plantTarget >= 0 ? "CHANGER DE JOUEUR" : "DONNER UNE FAUSSE PISTE", 0, 0, 440, 60, 16, UiKit.Cream, () => { ClosePopup(); ShowPlantPopup(); });
            Local((RectTransform)b.transform, -400f, y, 440, 60);
            DebugTarget("secret:plant", b.targetGraphic);
        }

        // la fausse piste : le titre, les cartes des joueurs, leur nom, puis FERMER (Docs/maquette-vfx/faussepiste.js lit ces mesures)
        private const float FpTitleY = 176f, FpTextY = 262f, FpCardY = 546f, FpCardW = 280f, FpCardH = 437f, FpStep = 380f, FpNameY = 810f, FpNameW = 280f, FpNameH = 62f, FpFootY = 890f, FpCloseY = 970f;

        /// <summary>La fenêtre du possédé : à qui la Taupe remettra la fausse piste. Un clic sur la carte d'un joueur suffit. Depuis le
        /// 24 décembre, les trois cartes sur la scène violette, au lieu d'une boîte crème et de trois boutons.</summary>
        private void ShowPlantPopup()
        {
            F.FlowView f = Flow;
            if (f == null || _v == null || f.plantsLeft <= 0) return;
            int me = _v.playerId;
            ClosePopup();
            _popupOpen = true;
            Stage(_popup, 2, FpCardY, 0f);
            TextMeshProUGUI title = Txt(_popup, Caps("La fausse piste"), 72, UiKit.Cream, true, TextAlignmentOptions.Center, 6);
            Place(title.rectTransform, 960, FpTitleY, 1200, 92);
            Gothic(title, "La fausse piste");
            TextMeshProUGUI intro = Txt(_popup, "À la fin du combat, la Taupe la remettra à la place de la vraie. À qui ?", 27, UiKit.Cream, false, TextAlignmentOptions.Center);
            Place(intro.rectTransform, 960, FpTextY, 1300, 42);
            intro.enableAutoSizing = true; intro.fontSizeMin = 17; intro.fontSizeMax = 27; intro.textWrappingMode = TextWrappingModes.NoWrap;
            List<F.SeatV> others = f.seats.Where(s => s.player != me).ToList();
            DebugPlantRows = others.Count;
            for (int k = 0; k < others.Count; k++)
            {
                F.SeatV s = others[k];
                int target = s.player;
                bool on = target == f.plantTarget;
                float x = 960f + (k - (others.Count - 1) * 0.5f) * FpStep;
                RectTransform card = BigCard(_popup, FlipNamed(s.classId), Deck.Vfx.CardFlipbook.Columns, Deck.Vfx.CardFlipbook.Rows, 12, 12f,
                    x, FpCardY, FpCardW, FpCardH, k % 2 == 0 ? -1f : 1f);
                Image plate = Img(_popup, on ? "bouton_jaune" : "bouton_creme", "Nom de " + s.name);
                if (plate.sprite == null) plate.color = on ? UiKit.Ochre : UiKit.Cream;
                plate.raycastTarget = false;
                Place(plate.rectTransform, x, FpNameY, FpNameW, FpNameH);
                TextMeshProUGUI nm = Txt(plate.rectTransform, on ? "CHOISI" : Caps(s.name), 23, UiKit.Ink, true, TextAlignmentOptions.Center, 2);
                Local(nm.rectTransform, 0f, -2f, FpNameW - 34f, FpNameH - 16f);
                nm.enableAutoSizing = true; nm.fontSizeMin = 13; nm.fontSizeMax = 23; nm.textWrappingMode = TextWrappingModes.NoWrap; nm.raycastTarget = false;
                // la carte et son nom ne font qu'une seule cible
                Image hit = Img(_popup, "__aucun", "Donner à " + s.name);
                hit.sprite = null; hit.color = new Color(1f, 1f, 1f, 0.004f);
                hit.canvasRenderer.cullTransparentMesh = false;
                float top = FpCardY - FpCardH * 0.5f - 10f, bottom = FpNameY + FpNameH * 0.5f;
                Place(hit.rectTransform, x, (top + bottom) * 0.5f, FpNameW + 20f, bottom - top);
                hit.raycastTarget = true;
                DebugTarget("plant:to" + target, hit);
                if (on) continue;
                MakeClickable(hit, () => { ClosePopup(); Emit(PlayerIntent.Plant(me, target)); });
                HoverLift.Add(hit, card, new Vector2(0f, -10f));
            }
            TextMeshProUGUI foot = Txt(_popup, "Une seule par étage. Tu peux changer jusqu'à la fin du combat.", 22, UiKit.Cream, false, TextAlignmentOptions.Center);
            Place(foot.rectTransform, 960, FpFootY, 1200, 36);
            foot.enableAutoSizing = true; foot.fontSizeMin = 14; foot.fontSizeMax = 22; foot.textWrappingMode = TextWrappingModes.NoWrap;
            KitButton(_popup, "bouton_creme", "FERMER", 960, FpCloseY, 220, 64, 21, UiKit.Ink, ClosePopup);
        }
    }
}
