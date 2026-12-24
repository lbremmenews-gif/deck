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
            => f.plantsLeft <= 0 ? "Déjà remise à cet étage." : f.plantTarget >= 0 ? "La Taupe la remettra à " + SeatName(f.plantTarget) + "." : "Encore une à cet étage.";

        /// <summary>Page noire : le bouton qui ouvre la fenêtre, tant que la fausse piste n'est pas partie.</summary>
        private void PlantButton(RectTransform panel, F.FlowView f, float y)
        {
            if (!f.clues || f.plantsLeft <= 0) return;
            // 440 de large, sous la page de gauche : son bord droit s'arrête avant « FERMER »
            Button b = KitButton(panel, "bouton_sombre", f.plantTarget >= 0 ? "CHANGER DE JOUEUR" : "DONNER UNE FAUSSE PISTE", 0, 0, 440, 60, 16, UiKit.Cream, () => { ClosePopup(); ShowPlantPopup(); });
            Local((RectTransform)b.transform, -400f, y, 440, 60);
            DebugTarget("secret:plant", b.targetGraphic);
        }

        /// <summary>La fenêtre du possédé : à qui la Taupe remettra la fausse piste. Un clic sur un joueur suffit.</summary>
        private void ShowPlantPopup()
        {
            F.FlowView f = Flow;
            if (f == null || _v == null || f.plantsLeft <= 0) return;
            int me = _v.playerId;
            RectTransform panel = OpenPopup("La fausse piste", 1000, 500);   // le titre et FERMER viennent avec la fenêtre
            panel.name = "La fausse piste (fenêtre)";
            TextMeshProUGUI intro = Txt(panel, "À la fin du combat, la Taupe la remettra à la place de la vraie. Elle t'écartera à tort, et rien ne la distinguera d'une autre.", 21, UiKit.Ink, false, TextAlignmentOptions.Center);
            intro.textWrappingMode = TextWrappingModes.Normal;
            intro.fontStyle = FontStyles.Italic;
            Local(intro.rectTransform, 0, -116, 820, 76);
            TextMeshProUGUI q = Txt(panel, "À qui la donner ?", 26, UiKit.Ink, true, TextAlignmentOptions.Center);
            Local(q.rectTransform, 0, -28, 800, 40);
            List<F.SeatV> others = f.seats.Where(s => s.player != me).ToList();
            DebugPlantRows = others.Count;
            for (int k = 0; k < others.Count; k++)
            {
                F.SeatV s = others[k];
                int target = s.player;
                bool on = target == f.plantTarget;
                float x = (k - (others.Count - 1) * 0.5f) * 280f;
                Button b = KitButton(panel, "bouton_sombre", Caps(s.name), 0, 0, 250, 64, 18, UiKit.Cream, () => { ClosePopup(); Emit(PlayerIntent.Plant(me, target)); });
                b.interactable = !on;
                Center(b, x, 48);
                DebugTarget("plant:to" + target, b.targetGraphic);
                if (!on) continue;
                TextMeshProUGUI tag = Txt(panel, "CHOISI", 16, UiKit.Red, true, TextAlignmentOptions.Center, 3);
                Local(tag.rectTransform, x, 96, 240, 26);
            }
            TextMeshProUGUI foot = Txt(panel, "Une fois par étage. Tu peux changer de joueur jusqu'à la fin du combat.", 18, CountGrey, false, TextAlignmentOptions.Center);
            foot.fontStyle = FontStyles.Italic;
            Local(foot.rectTransform, 0, 140, 800, 30);
        }
    }
}
