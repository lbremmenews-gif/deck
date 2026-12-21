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
            ShowCardGrid(PileTitles[Mathf.Clamp(which, 0, 2)], pile ?? new List<Deck.Rules.Flow.CardV>());
        }

        /// <summary>
        /// La grille des cartes (pioche, défausse, cartes parties, deck) : pas de panneau ni de bouton FERMER ; voile de papier clair,
        /// titre et nombre de cartes à l'encre, petite croix d'encre en haut à droite ; les vraies faces des cartes, à la taille qui tient.
        /// Échap, la croix ou un clic à côté la referme.
        /// </summary>
        private void ShowCardGrid(string title, List<Deck.Rules.Flow.CardV> cards)
        {
            ClosePopup();
            _popupOpen = true;
            RawImage veil = PaperVeil(_popup, 0.94f);
            var vb = veil.gameObject.AddComponent<Button>();
            vb.transition = Selectable.Transition.None;
            vb.onClick.AddListener(ClosePopup);
            string head = title + " · " + cards.Count + (cards.Count > 1 ? " cartes" : " carte");
            DebugPopupTitle = title + " · " + cards.Count;
            TextMeshProUGUI t = Txt(_popup, Caps(head), 32, UiKit.Ink, true, TextAlignmentOptions.Center, 7);
            Place(t.rectTransform, 960, 186, 1400, 50);
            InkStroke(_popup, 960 - 150, 218, 300, 4, 0.6f);
            // la petite croix d'encre
            Image hit = Img(_popup, "__aucun", "Croix");
            hit.sprite = null; hit.color = new Color(1f, 1f, 1f, 0.004f);
            hit.canvasRenderer.cullTransparentMesh = false;
            Place(hit.rectTransform, 1834, 86, 64, 64);
            hit.raycastTarget = true;
            InkStrokeLocal(hit.rectTransform, 0, 0, 46, 6, 45f);
            InkStrokeLocal(hit.rectTransform, 0, 0, 46, 6, -45f);
            MakeClickable(hit, ClosePopup);
            if (cards.Count == 0)
            {
                TextMeshProUGUI e = Txt(_popup, "Aucune carte.", 26, UiKit.Ink, false);
                e.fontStyle = FontStyles.Italic;
                Place(e.rectTransform, 960, 520, 600, 60);
                return;
            }
            // la plus grande taille de carte qui tient dans x 110..1810, y 250..1050 (le haut reste au Lecteur)
            const float areaW = 1700f, areaH = 800f, gapX = 22f, gapY = 20f;
            float w = 90f; int cols = Mathf.FloorToInt((areaW + gapX) / (90f + gapX));
            for (float tw = 220f; tw >= 90f; tw -= 5f)
            {
                int c = Mathf.Max(1, Mathf.FloorToInt((areaW + gapX) / (tw + gapX)));
                int rows = Mathf.CeilToInt(cards.Count / (float)c);
                if (rows * (tw * 1.5625f + gapY) - gapY <= areaH) { w = tw; cols = c; break; }
            }
            cols = Mathf.Min(cols, cards.Count);
            float h = w * 1.5625f, totalW = cols * (w + gapX) - gapX;
            int nRows = Mathf.CeilToInt(cards.Count / (float)cols);
            float totalH = nRows * (h + gapY) - gapY;
            float x0 = 960f - totalW * 0.5f + w * 0.5f, y0 = 250f + Mathf.Max(0f, areaH - totalH) * 0.25f + h * 0.5f;
            float s = w / FaceW;
            GridZoom zoom = _popup.gameObject.AddComponent<GridZoom>(); // confort (21 décembre) : la carte survolée grossit pour se lire
            zoom.owner = this;
            for (int i = 0; i < cards.Count; i++)
            {
                Deck.Rules.Flow.CardV c = cards[i];
                RectTransform face = BuildFace(_popup, "Carte " + c.name, c.classId, FlowType(c.kind), c.glyph, c.name, c.text, c.cost, out _, out _, out _, c.id, c);
                Place(face, x0 + (i % cols) * (w + gapX), y0 + (i / cols) * (h + gapY), FaceW, FaceH);
                face.localScale = new Vector3(s, s, 1f);
                face.localEulerAngles = new Vector3(0, 0, ((i * 37) % 5 - 2) * 0.35f);
                zoom.Add(face, new Vector2(x0 + (i % cols) * (w + gapX), y0 + (i / cols) * (h + gapY)), w, h, s);
            }
        }

        private string ShadowOf(CardView cv)
        {
            Deck.Rules.Flow.CardV m = FlowCard(cv.instanceId);
            return m == null ? "" : (m.shadowFull ?? "") + "|" + (m.shadowText ?? "");
        }

        /// <summary>L'encre du texte d'une carte réécrite en Ombre : un violet sombre, lisible sur le papier de la carte.</summary>
        private static readonly Color ShadowInk = UiKit.Hex(0x4b2a7a);

        /// <summary>Pour le test : cartes dessinées avec leur texte d'Ombre, et le dernier texte.</summary>
        public int DebugShadowFaces;
        public string DebugShadowFaceText = "";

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
            ShadowEdges(frame);
        }

        /// <summary>Le liseré violet autour du cadre d'une carte qui agit autrement en Ombre.</summary>
        private void ShadowEdges(Transform frame)
        {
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
