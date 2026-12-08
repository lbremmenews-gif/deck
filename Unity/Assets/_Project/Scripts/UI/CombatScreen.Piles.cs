using System.Collections.Generic;
using System.Linq;
using Deck.Authority;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Piles consultables : un clic sur la pioche, la défausse ou le petit tas des cartes parties ouvre la grille du deck
    /// (titre et nombre de cartes ; Échap ou un clic à côté la referme). Texte « en Ombre » du Hibou : en violet sous le texte
    /// de la carte, cadre liseré de violet. Repères : Docs/maquette-vfx/README.md, « Piles consultables et texte en Ombre ».
    /// </summary>
    public sealed partial class CombatScreen
    {
        private static readonly Color ShadowViolet = UiKit.Hex(0x6b3fa0);

        /// <summary>Pour le test : le titre de la dernière grille de cartes ouverte.</summary>
        public string DebugPopupTitle = "";
        public bool DebugPopupOpen => _popupOpen;

        private static readonly string[] PileTitles = { "Ta pioche, rangée par nom", "Ta défausse", "Parties pour ce combat" };

        /// <summary>0 pioche, 1 défausse, 2 cartes parties.</summary>
        public void ShowPile(int which)
        {
            Deck.Rules.Flow.FlowView f = _v != null && _v.hasFlow ? _v.flow : null;
            List<Deck.Rules.Flow.CardV> pile = null;
            if (f != null && f.combat != null)
                pile = which == 0 ? f.combat.drawPile : which == 1 ? f.combat.discardPile : f.combat.exhaustPile;
            var cards = (pile ?? new List<Deck.Rules.Flow.CardV>()).Select(c => (c.name, c.text)).ToList();
            ShowCardList(PileTitles[Mathf.Clamp(which, 0, 2)], cards);
        }

        private string ShadowOf(CardView cv)
        {
            Deck.Rules.Flow.CardV m = FlowCard(cv.instanceId);
            return m == null ? "" : m.shadowText ?? "";
        }

        /// <summary>Le texte normal remonte un peu ; dessous, ce que la carte fait vraiment en Ombre, en violet ; liseré violet autour du cadre.</summary>
        private void ShadowLine(Transform frame, TextMeshProUGUI body, string shadow)
        {
            // Zone de texte de la face : 318 × 220 centrée en (0, 154) ; on la partage en deux.
            Local(body.rectTransform, 0f, 154f - 52f, 318f, 120f);
            body.fontSizeMax = 26;
            TextMeshProUGUI s = Txt(frame, shadow, 22, ShadowViolet, false, TextAlignmentOptions.Center);
            Local(s.rectTransform, 0f, 154f + 64f, 318f, 92f);
            s.textWrappingMode = TextWrappingModes.Normal;
            s.enableAutoSizing = true; s.fontSizeMin = 14; s.fontSizeMax = 24;
            s.fontStyle = FontStyles.Italic;
            s.name = "En Ombre";
            const float inset = 6f, th = 6f;
            float w = FaceW - inset * 2f, h = FaceH - inset * 2f;
            void Edge(float x, float y, float ew, float eh)
            {
                Image e = Img(frame, "__aucun", "Liseré violet");
                e.sprite = null;
                e.color = new Color(ShadowViolet.r, ShadowViolet.g, ShadowViolet.b, 0.9f);
                Local(e.rectTransform, x, y, ew, eh);
            }
            Edge(0f, -h * 0.5f, w, th);
            Edge(0f, h * 0.5f, w, th);
            Edge(-w * 0.5f, 0f, th, h);
            Edge(w * 0.5f, 0f, th, h);
        }
    }
}
