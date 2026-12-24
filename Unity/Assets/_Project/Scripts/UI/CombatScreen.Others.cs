using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// La colonne des autres joueurs, en haut à gauche (refaite le 24 décembre : des chiffres minuscules posés à même le papier, Loïc trouve les
    /// écrans « tout serrés »). Chaque joueur a son étiquette : un onglet à sa couleur avec son écusson, sa vie écrite dans une vraie barre,
    /// ses cartes en main et son énergie ; dessous, ses fioles et ses reliques. Images joueur_ligne et joueur_onglet, maquette :
    /// Docs/maquette-vfx/joueurs.js, qui lit les mesures Ot… ci-dessous. Quand la dessiner ou la retirer : DrawOthers (CombatScreen.Top.cs).
    /// </summary>
    public sealed partial class CombatScreen
    {
        // une étiquette : la hauteur de la première, le pas de l'une à l'autre, sa place ; OtOut : sa largeur hors combat (le procès-verbal commence à x 280)
        private const float OtY = 106f, OtStep = 68f, OtX = 6f, OtH = 64f, OtFight = 398f, OtOut = 270f, OtTab = 60f, OtSign = 46f;
        // ce qu'elle porte : la vie, la main, l'énergie, la coche ; puis la ligne du bas, fioles et reliques
        private const float OtBarX = 76f, OtBarW = 146f, OtBarH = 30f, OtUp = -13f, OtDown = 13f, OtHandX = 246f, OtOrbX = 314f, OtDoneX = 374f, OtFioleX = 86f, OtFioleStep = 23f, OtRelicStep = 27f;

        private void OtherRow(F.FlowView f, F.SeatV seat, string cls, string name, float y, int hp, int max, int hand, int energy, bool done, bool alive)
        {
            bool fight = hand >= 0 || energy >= 0;
            int slots = Mathf.Max(seat.fioleSlots, seat.fioles.Count), relics = seat.relics.Count;
            float relicX = OtFioleX + slots * OtFioleStep + (slots > 0 ? 6f : 0f);
            float wide = fight ? OtFight : OtOut, room = OtX + wide - 18f - relicX;
            // beaucoup de reliques : elles se serrent, l'étiquette ne s'allonge pas
            float step = relics > 1 ? Mathf.Min(OtRelicStep, room / (relics - 1)) : OtRelicStep;

            Image strip = Img(_others, "joueur_ligne", "Étiquette de " + name);
            if (strip.sprite != null) { strip.type = Image.Type.Sliced; strip.pixelsPerUnitMultiplier = 2f; }
            else { strip.color = UiKit.Cream; UiKit.InkOutline(strip.gameObject, 3f); }
            strip.raycastTarget = false;
            PlaceTL(strip.rectTransform, OtX, y - OtH * 0.5f, wide, OtH);
            Image tab = Img(_others, "joueur_onglet", "Onglet");
            tab.raycastTarget = false;
            tab.color = alive ? HeroBand(cls) : UiKit.Hex(0x6d6862);
            PlaceTL(tab.rectTransform, OtX, y - OtH * 0.5f, OtTab, OtH);
            _otherRows.Add((seat.player, new Rect(OtX, y - OtH * 0.5f, wide, OtH))); // une fiole peut se tendre à sa ligne (CombatScreen.FioleArrow.cs)

            const float signX = OtX + OtTab * 0.5f;
            Image sign = Img(_others, "signe_" + cls, Caps(name));
            Place(sign.rectTransform, signX, y, OtSign, OtSign);
            if (!alive) sign.color = new Color(0.6f, 0.58f, 0.56f, 1f);
            // en prison : des barreaux sur l'écusson, sans le chapeau gagné (il l'attend dehors, comme sur sa carte)
            if (seat.prison) { CellBadge(_others, signX, y, OtSign + 6f, false); DebugCellBadges++; }
            else HatBadge(_others, cls, signX, y, OtSign, false);
            // épingles de soupçon sur le portrait ; clic droit : j'épingle (ou retire) le mien
            PinsOn(_others, f, seat.player, signX + 18f, y - 18f, 18f);
            if (f != null && f.clues) { int pl = seat.player; RightClick(sign, () => TogglePin(pl)); }

            // la vie : les chiffres clairs dans la barre, le vide en sombre pour qu'ils se lisent aussi dessus (comme sous les cartes)
            float up = y + OtUp;
            RectTransform bar = UiKit.Rect("Vie de " + name, _others);
            PlaceTL(bar, OtBarX, up - OtBarH * 0.5f, OtBarW, OtBarH);
            Image bg = Img(bar, "barre_fine_fond"); UiKit.Stretch(bg.rectTransform);
            bg.color = new Color(0.27f, 0.25f, 0.3f, 1f);
            Image fill = Img(bar, "barre_fine_plein"); UiKit.Stretch(fill.rectTransform);
            if (fill.sprite == null) fill.color = UiKit.Red;
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(hp / (float)Mathf.Max(1, max)), 1f);
            Image edge = Img(bar, "barre_fine_contour"); UiKit.Stretch(edge.rectTransform);
            if (edge.sprite == null) edge.enabled = false;
            TextMeshProUGUI life = Txt(bar, hp + "/" + max, 18, UiKit.Cream, true, TextAlignmentOptions.Center);
            Local(life.rectTransform, 0f, -1f, OtBarW - 12f, OtBarH + 8f);
            life.enableAutoSizing = true; life.fontSizeMin = 11; life.fontSizeMax = 18; life.textWrappingMode = TextWrappingModes.NoWrap;
            life.outlineWidth = 0.2f; life.outlineColor = UiKit.Ink;
            _otherLife[seat.player] = new OtherLife { label = life, fill = fill, hp = hp, max = max };

            if (hand >= 0) OtherCount("carte_dos", "Cartes en main", hand, OtHandX, up, 17f, 24f);
            if (energy >= 0) OtherCount("orbe_energie", "Energie", energy, OtOrbX, up, 26f, 26f);
            if (done && alive)
            {
                Image ok = Img(_others, "pastille_pret", "A fini");
                Place(ok.rectTransform, fight ? OtDoneX : OtHandX, up, 26, 26);
            }
            float down = y + OtDown;
            for (int k = 0; k < slots; k++)
            {
                F.FioleV fv = seat.fioles.FirstOrDefault(q => q.slot == k);
                if (fv == null && k < seat.fioles.Count && seat.fioles.All(q => q.slot == 0)) fv = seat.fioles[k];
                FioleIcon(_others, fv, OtFioleX + k * OtFioleStep, down, 21f);
            }
            for (int k = 0; k < relics; k++) RelicIcon(_others, seat.relics[k], relicX + k * step, down, 25f);
        }

        /// <summary>Un petit dessin et son nombre : les cartes en main, l'énergie.</summary>
        private void OtherCount(string art, string label, int n, float x, float y, float w, float h)
        {
            Image pic = Img(_others, art, label);
            Place(pic.rectTransform, x, y, w, h);
            TextMeshProUGUI t = Txt(_others, n.ToString(), 21, UiKit.Ink, true, TextAlignmentOptions.MidlineLeft);
            PlaceTL(t.rectTransform, x + 17f, y - 15f, 30f, 28f);
            t.enableAutoSizing = true; t.fontSizeMin = 13; t.fontSizeMax = 21; t.textWrappingMode = TextWrappingModes.NoWrap;
        }
    }
}
