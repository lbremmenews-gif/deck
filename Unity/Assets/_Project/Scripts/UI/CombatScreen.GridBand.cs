using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// Le haut de la double page de la carte (24 décembre, polissage ; bêta-testeurs : « trop austère ») : un bandeau peint à la couleur de l'étage,
    /// sous la barre du haut, porte le nom de l'étage à gauche et la question du moment à droite, en crème. Chaque étage a donc sa couleur
    /// dès qu'on ouvre la carte.
    /// Images et maquette : Docs/maquette-vfx/bandeau-carte.js, qui lit les mesures Gb… de ce fichier.
    /// </summary>
    public sealed partial class CombatScreen
    {
        private const float GbY = 58f, GbH = 80f, GbMid = 99f, GbSub = 146f, GbFold = 895f;
        /// <summary>Une teinte franche par lieu (même ordre que GridRegionHex), assez sombre pour le texte crème.</summary>
        private static readonly int[] GbHues = { 0x5b5568, 0xa8642f, 0x2f548f, 0x3f7a4e, 0x2c7377, 0x96640f, 0xa8402f };

        /// <summary>Vrai si le bandeau est posé : les titres passent alors en crème, et la phrase dessous descend un peu.</summary>
        private bool GridBand(F.GridV g)
        {
            DebugGridBand = false;
            if (_art.Ui("carte_bandeau") == null) return false;
            Color hue = UiKit.Hex(GbHues[Mathf.Clamp(g.theme, 0, 6)]);
            Image band = Img(_phase, "carte_bandeau", "Bandeau de l'étage");
            band.raycastTarget = false;
            band.color = hue;
            PlaceTL(band.rectTransform, 0f, GbY, StageW, GbH);
            DebugGridBand = true;
            return true;
        }

        public bool DebugGridBand { get; private set; }
    }
}
