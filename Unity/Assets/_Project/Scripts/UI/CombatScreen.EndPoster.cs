using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// L'affiche de la feuille de fin (24 décembre, polissage) : le titre de la fin était écrit à même le papier, en petit, comme n'importe
    /// quelle page. Il est maintenant sur une affiche, au-dessus des récompenses : sauge quand les restes l'emportent, vermillon quand c'est
    /// Melchisédech, avec les rayons qui tournent par à-coups. Cadre : Docs/maquette-vfx/affichefin.js (lit les mesures Ep… ici).
    /// </summary>
    public sealed partial class CombatScreen
    {
        // à droite de la colonne des autres joueurs, centrée comme les cocardes et le ruban du meilleur tour (x 1140)
        private const float EpX = 450f, EpY = 82f, EpW = 1380f, EpH = 200f, EpHeadY = 42f, EpTitleY = 99f, EpTextY = 158f, EpRays = 0.14f;
        private static readonly Color EpWin = UiKit.Hex(0x3f6a48), EpLoss = UiKit.Hex(0xa53423), EpGold = UiKit.Hex(0xf0cf7a);

        private void EndPoster(F.OverV o, string head, bool restes)
        {
            RectTransform box = UiKit.Rect("Affiche de fin", _phase);
            PlaceTL(box, EpX, EpY, EpW, EpH);
            RectTransform clip = UiKit.Rect("Couleur", box); PlaceTL(clip, 5f, 5f, EpW - 10f, EpH - 10f);
            clip.gameObject.AddComponent<RectMask2D>();
            Image flat = Img(clip, "__aucun", "Aplat"); flat.sprite = null; flat.color = restes ? EpWin : EpLoss; flat.raycastTarget = false;
            UiKit.Stretch(flat.rectTransform);
            Image rays = Img(clip, "notes_rayons", "Rayons"); rays.raycastTarget = false;
            rays.enabled = rays.sprite != null;
            rays.color = UiKit.Glow(flat.color, EpRays);
            Local(rays.rectTransform, 0f, EpH * 0.6f, 3000f, 3000f);
            rays.gameObject.AddComponent<StepSpin>();
            Image frame = Img(box, "fin_affiche", "Cadre"); frame.raycastTarget = false; UiKit.Stretch(frame.rectTransform);
            frame.enabled = frame.sprite != null;

            TextMeshProUGUI w = Txt(box, head, 24, EpGold, true, TextAlignmentOptions.Center, 7);
            Local(w.rectTransform, 0f, EpHeadY - EpH * 0.5f, EpW - 120f, 34f);
            TextMeshProUGUI t = Txt(box, Caps(o.title), 62, UiKit.Cream, true, TextAlignmentOptions.Center, 8);
            Local(t.rectTransform, 0f, EpTitleY - EpH * 0.5f, EpW - 120f, 76f);
            t.enableAutoSizing = true; t.fontSizeMin = 32; t.fontSizeMax = 62; t.textWrappingMode = TextWrappingModes.NoWrap;
            Gothic(t, o.title);
            TextMeshProUGUI body = Txt(box, o.text, 23, UiKit.Cream, false, TextAlignmentOptions.Center);
            Local(body.rectTransform, 0f, EpTextY - EpH * 0.5f, EpW - 120f, 36f);
            body.enableAutoSizing = true; body.fontSizeMin = 15; body.fontSizeMax = 23; body.textWrappingMode = TextWrappingModes.NoWrap;
        }

        /// <summary>Un dessin qui tourne lentement, par à-coups (huit fois par seconde), comme les rayons des affiches.</summary>
        private sealed class StepSpin : MonoBehaviour
        {
            private void Update() => transform.localEulerAngles = new Vector3(0f, 0f, Mathf.Floor(Time.unscaledTime * 8f) * 0.3f % 360f);
        }
    }
}
