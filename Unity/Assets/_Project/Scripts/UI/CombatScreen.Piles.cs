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

        private static readonly string[] PileTitles = { "Ta pioche", "Ta défausse", "Parties pour ce combat" };
        // le tapis de jeu : vert pour le deck, puis une couleur par pile (l'ordre de PileTitles)
        private static readonly Color DeckFelt = UiKit.Hex(0x3f6a48);
        private static readonly Color[] PileFelts = { UiKit.Hex(0x2f548f), UiKit.Hex(0x96301f), UiKit.Hex(0x5d4585) };

        /// <summary>0 pioche, 1 défausse, 2 cartes parties.</summary>
        public void ShowPile(int which)
        {
            Deck.Rules.Flow.FlowView f = _v != null && _v.hasFlow ? _v.flow : null;
            List<Deck.Rules.Flow.CardV> pile = null;
            if (f != null && f.combat != null)
                pile = which == 0 ? f.combat.drawPile : which == 1 ? f.combat.discardPile : f.combat.exhaustPile;
            which = Mathf.Clamp(which, 0, 2);
            ShowCardGrid(PileTitles[which], pile ?? new List<Deck.Rules.Flow.CardV>(), PileFelts[which]);
            if (which != 0 || pile == null || pile.Count < 2) return;
            TextMeshProUGUI note = Txt(_popup, "Rangée par nom, pas dans l'ordre du tirage.", 20, UiKit.Cream, false, TextAlignmentOptions.MidlineRight);
            note.fontStyle = FontStyles.Italic;
            Place(note.rectTransform, 1590f, 196f, 420f, 36f); // à la place des intercalaires du deck
            note.enableAutoSizing = true; note.fontSizeMin = 14; note.fontSizeMax = 20; note.textWrappingMode = TextWrappingModes.NoWrap;
        }

        /// <summary>
        /// La grille des cartes (pioche, défausse, cartes parties, deck) : posées sur un tapis de jeu cousu, à la couleur de la pile
        /// (24 décembre, « trop austère » ; Docs/maquette-vfx/tapis.js), titre et nombre de cartes en crème, petite croix en haut à droite ; les vraies faces des cartes, à la taille qui tient.
        /// Échap, la croix ou un clic à côté la referme.
        /// </summary>
        private void ShowCardGrid(string title, List<Deck.Rules.Flow.CardV> cards, Color? felt = null)
        {
            ClosePopup();
            _popupOpen = true;
            // écran plus large que 16/9 : l'ourlet du tapis continue de chaque côté
            Image hem = Img(_popup, "__aucun", "Ourlet"); hem.sprite = null; hem.color = Color.Lerp(felt ?? DeckFelt, UiKit.Ink, 0.3f); hem.raycastTarget = true;
            PlaceTL(hem.rectTransform, -400f, -400f, StageW + 800f, StageH + 800f);
            Image veil = Img(_popup, "tapis_cartes", "Tapis de jeu");
            veil.color = felt ?? DeckFelt;
            veil.raycastTarget = true;
            UiKit.Stretch(veil.rectTransform);
            var vb = veil.gameObject.AddComponent<Button>();
            vb.transition = Selectable.Transition.None;
            vb.onClick.AddListener(ClosePopup);
            string head = title + " · " + cards.Count + (cards.Count > 1 ? " cartes" : " carte");
            DebugPopupTitle = title + " · " + cards.Count;
            TextMeshProUGUI t = Txt(_popup, Caps(head), 46, UiKit.Cream, true, TextAlignmentOptions.Center, 4);
            Place(t.rectTransform, 960, 200, 780, 58); // sous la bande du Lecteur, qui finit à y 166 : à y 186, ils se touchaient
            t.enableAutoSizing = true; t.fontSizeMin = 24; t.fontSizeMax = 46; t.textWrappingMode = TextWrappingModes.NoWrap;
            Gothic(t, head);
            // la petite croix
            Image hit = Img(_popup, "__aucun", "Croix");
            hit.sprite = null; hit.color = new Color(1f, 1f, 1f, 0.004f);
            hit.canvasRenderer.cullTransparentMesh = false;
            Place(hit.rectTransform, 1834, 86, 64, 64);
            hit.raycastTarget = true;
            InkStrokeLocal(hit.rectTransform, 0, 0, 46, 7, 45f);
            InkStrokeLocal(hit.rectTransform, 0, 0, 46, 7, -45f);
            foreach (Image bar in hit.GetComponentsInChildren<Image>()) if (bar != hit) bar.color = UiKit.Cream;
            MakeClickable(hit, ClosePopup);
            if (cards.Count == 0)
            {
                TextMeshProUGUI e = Txt(_popup, "Aucune carte.", 32, UiKit.Cream, false);
                e.fontStyle = FontStyles.Italic;
                Place(e.rectTransform, 960, 520, 600, 60);
                return;
            }
            PileKinds(cards);
            List<List<Deck.Rules.Flow.CardV>> stacks = StackCards(cards);
            DebugStacks = stacks.Count;
            // la plus grande taille de carte qui tient dans x 110..1810, y 250..1050 (le haut reste au Lecteur)
            const float areaW = 1700f, areaH = 800f, gapX = 22f, gapY = 20f;
            float w = 90f; int cols = Mathf.FloorToInt((areaW + gapX) / (90f + gapX));
            for (float tw = 300f; tw >= 90f; tw -= 5f)
            {
                int c = Mathf.Max(1, Mathf.FloorToInt((areaW + gapX) / (tw + gapX)));
                int rows = Mathf.CeilToInt(stacks.Count / (float)c);
                if (rows * (tw * 1.5625f + gapY) - gapY <= areaH) { w = tw; cols = c; break; }
            }
            cols = Mathf.Min(cols, stacks.Count);
            float h = w * 1.5625f, totalW = cols * (w + gapX) - gapX;
            int nRows = Mathf.CeilToInt(stacks.Count / (float)cols);
            float totalH = nRows * (h + gapY) - gapY;
            float x0 = 960f - totalW * 0.5f + w * 0.5f, y0 = 250f + Mathf.Max(0f, areaH - totalH) * 0.25f + h * 0.5f;
            float s = w / FaceW;
            GridZoom zoom = _popup.gameObject.AddComponent<GridZoom>(); // confort (21 décembre) : la carte survolée grossit pour se lire
            zoom.owner = this;
            for (int i = 0; i < stacks.Count; i++)
            {
                Deck.Rules.Flow.CardV c = stacks[i][0];
                float cx = x0 + (i % cols) * (w + gapX), cy = y0 + (i / cols) * (h + gapY);
                StackPapers(_popup, cx, cy, w, h, stacks[i].Count);
                RectTransform face = BuildFace(_popup, "Carte " + c.name, c.classId, FlowType(c.kind), c.glyph, c.name, c.text, c.cost, out _, out _, out _, c.id, c);
                Place(face, cx, cy, FaceW, FaceH);
                face.localScale = new Vector3(s, s, 1f);
                face.localEulerAngles = new Vector3(0, 0, ((i * 37) % 5 - 2) * 0.35f);
                StackBadge(face, stacks[i].Count);
                zoom.Add(face, new Vector2(cx, cy), w, h, s);
            }
        }

        /// <summary>Tests : le nombre de paquets de cartes pareilles montrés par la dernière grille.</summary>
        public int DebugStacks;

        /// <summary>
        /// Les cartes pareilles se mettent en paquet, « ×5 » (24 décembre, polissage) : un deck de départ remplissait deux rangées de la même
        /// carte. Même carte, même amélioration, même mention, même texte et même coût ; l'ordre reste celui de la première.
        /// </summary>
        private static List<List<Deck.Rules.Flow.CardV>> StackCards(List<Deck.Rules.Flow.CardV> cards)
            => cards.GroupBy(c => (c.id, c.name, c.up, c.mention, c.text, c.cost, c.ephemeral)).Select(g => g.ToList()).ToList();

        /// <summary>Les bords des autres cartes du paquet, qui dépassent à droite et en bas (deux au plus).</summary>
        private void StackPapers(Transform parent, float cx, float cy, float w, float h, int n)
        {
            for (int k = Mathf.Min(n - 1, 2); k >= 1; k--)
            {
                float off = 6f * k;
                Image edge = Img(parent, "__aucun", "Carte dessous"); edge.sprite = null; edge.color = UiKit.Ink; edge.raycastTarget = false;
                Place(edge.rectTransform, cx + off, cy + off, w - 6f, h - 6f);
                Image page = Img(parent, "__aucun", "Papier dessous"); page.sprite = null; page.color = UiKit.Hex(0xe2d3ac); page.raycastTarget = false;
                Place(page.rectTransform, cx + off, cy + off, w - 12f, h - 12f);
            }
        }

        /// <summary>Le nombre de cartes du paquet, dans une pastille vermillon au coin haut droit : elle suit la carte quand elle grossit.</summary>
        private void StackBadge(RectTransform face, int n)
        {
            if (n < 2) return;
            Image rim = Img(face, "pastille_nombre", "Paquet"); rim.color = UiKit.Ink; rim.raycastTarget = false;
            Local(rim.rectTransform, FaceW * 0.5f - 22f, -FaceH * 0.5f + 24f, 82f, 82f);
            Image dot = Img(rim.rectTransform, "pastille_nombre", "Rond"); dot.color = UiKit.Red; dot.raycastTarget = false;
            Local(dot.rectTransform, 0f, 0f, 72f, 72f);
            TextMeshProUGUI t = Txt(rim.rectTransform, "×" + n, 34, UiKit.Cream, true);
            Local(t.rectTransform, 0f, 0f, 66f, 44f);
            t.enableAutoSizing = true; t.fontSizeMin = 20; t.fontSizeMax = 34; t.textWrappingMode = TextWrappingModes.NoWrap;
        }

        /// <summary>À gauche du titre : combien d'attaques, de parades, de pouvoirs.</summary>
        private void PileKinds(List<Deck.Rules.Flow.CardV> cards)
        {
            var parts = new List<string>();
            foreach (var k in new[] { ("attaque", "attaque"), ("parade", "parade"), ("pouvoir", "pouvoir"), ("malediction", "malédiction") })
            {
                int n = cards.Count(c => c.kind == k.Item1);
                if (n > 0) parts.Add("<b><color=#f0c04a>" + n + "</color></b> " + k.Item2 + (n > 1 ? "s" : ""));
            }
            TextMeshProUGUI t = Txt(_popup, string.Join("   ", parts), 23, UiKit.Cream, false, TextAlignmentOptions.MidlineLeft);
            Place(t.rectTransform, 330f, 196f, 430f, 36f); // x 115 à 545 : le titre le plus long (« Parties pour ce combat ») commence après
            t.enableAutoSizing = true; t.fontSizeMin = 15; t.fontSizeMax = 23; t.textWrappingMode = TextWrappingModes.NoWrap;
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
