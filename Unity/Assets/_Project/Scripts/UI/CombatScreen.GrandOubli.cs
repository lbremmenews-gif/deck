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
    /// « Le Grand Oubli » au bazar de Salem (demande de Loïc du 12 décembre, 23 h 17 : « dans le shop de salem, permet de réduire son
    /// deck à 20 cartes en échange d'une somme d'argent » ; règles du fil des cartes : ArcanaRun.Trim, Balance.TrimKeep 20, TrimPrice 150).
    /// Dans la vitrine, à la place de la quatrième carte : un paquet de cartes ficelé (Resources/Ui/grand_oubli, Docs/maquette-vfx/oublikit.js).
    /// Un clic ouvre le choix : tout le deck à plat sur le papier, 20 cartes déjà gardées par Salem (ShopItemV.keepHint), les autres sous
    /// la bande « OUBLIÉE ». Un clic sur une carte la garde ou l'oublie ; la carte survolée se lit en grand à droite. Le compte
    /// « Gardées : n / 20 » et le bouton « OUBLIER LES N AUTRES », actif à 20 tout juste. L'envoi : PlayerIntent.Keep (Flow Buy, places dans s1).
    /// </summary>
    public sealed partial class CombatScreen
    {
        private int _trimItem = -1;
        private readonly HashSet<int> _trimKeep = new HashSet<int>();
        private RectTransform _trimPreview;
        private int _trimShown = -1, _trimHover = -1;

        /// <summary>Pour le test : l'écran est-il ouvert, combien de cartes posées, combien gardées, combien à garder, envois faits.</summary>
        public bool DebugTrimOpen, DebugTrimReady;
        public int DebugTrimCards, DebugTrimKept, DebugTrimNeed, DebugTrimSent;
        /// <summary>L'article dans la vitrine : « ok », « pauvre », « plein », « vendu » ; vide s'il n'est pas dessiné.</summary>
        public string DebugTrimArticle = "";

        private void TrimReset() { _trimItem = -1; _trimKeep.Clear(); _trimPreview = null; _trimShown = -1; _trimHover = -1; DebugTrimOpen = false; }

        /// <summary>Captures et tests : ouvre le choix du Grand Oubli s'il est proposé et achetable.</summary>
        public bool DebugOpenTrim()
        {
            F.FlowView f = Flow;
            F.ShopItemV it = f?.hotel?.shop?.FirstOrDefault(s => s.kind == "grand_oubli" && !s.sold && !s.full);
            if (it == null) return false;
            _hotelView = 1; _pendingBuy = -1;
            OpenTrim(it);
            return true;
        }

        private void OpenTrim(F.ShopItemV it)
        {
            _trimItem = it.index;
            _trimKeep.Clear();
            foreach (int p in it.keepHint) _trimKeep.Add(p);
            _trimShown = -1; _trimHover = -1;
            Sfx.Play("onglet");
            Redraw();
        }

        /// <summary>
        /// L'article dans la vitrine du bazar, à la place de la quatrième carte (le bazar en propose trois). Avec quatre cartes (une relique
        /// en ajoute une), il se pose en petit sur le sol, sous le carton d'aide. Mêmes cotes que « Une nuit de plus » (DrawNight).
        /// </summary>
        private void TrimArticle(F.FlowView f, F.ShopItemV it, int cardsShown)
        {
            bool slot = cardsShown < 4;
            float cx = slot ? 330f + 110f + 3 * 270f : 1250f, cy = slot ? 380f : 930f, size = slot ? 170f : 100f;
            bool ok = it.price <= f.gold && !it.full;
            DebugTrimArticle = it.sold ? "vendu" : it.full ? "plein" : it.price > f.gold ? "pauvre" : "ok";
            Image pack = Img(_phase, "grand_oubli", "Le Grand Oubli");
            Place(pack.rectTransform, cx, cy, size, size);
            if (pack.sprite == null) pack.color = UiKit.Cream;
            if (it.sold || !ok) pack.color = new Color(1f, 1f, 1f, it.sold ? 0.35f : 0.55f);
            Color light = _bazar ? UiKit.Cream : UiKit.Ink, dim = _bazar ? UiKit.Hex(0xb9ac8f) : UiKit.Muted;
            string sub = it.sold ? "c'est fait" : it.full ? "ton deck a " + it.keep + " cartes ou moins" : "tu gardes " + it.keep + " cartes";
            if (slot)
            {
                TextMeshProUGUI nm = Txt(_phase, "LE GRAND OUBLI", 19, light, true, TextAlignmentOptions.Center, 1);
                Place(nm.rectTransform, cx, cy + 100f, 218f, 26f);
                nm.enableAutoSizing = true; nm.fontSizeMin = 12; nm.fontSizeMax = 19;
                TextMeshProUGUI sb = Txt(_phase, sub, 18, ok && !it.sold ? light : dim, false, TextAlignmentOptions.Center);
                Place(sb.rectTransform, cx, cy + 132f, 218f, 28f); // le montant de la vitrine commence à x 1366
                sb.enableAutoSizing = true; sb.fontSizeMin = 12; sb.fontSizeMax = 18;
                PriceTag(cx + 6f, 622f, it.price, ok, it.sold);
            }
            else
            {
                TextMeshProUGUI nm = Txt(_phase, "LE GRAND OUBLI", 15, light, true, TextAlignmentOptions.Center, 1);
                Place(nm.rectTransform, cx, cy + 62f, 220f, 22f);
                PriceTag(cx + 126f, cy, it.price, ok, it.sold);
            }
            if (slot) ShopZone(it, cx, 460f, 262f, 380f); else ShopZone(it, cx + 40f, cy + 10f, 290f, 130f);
            if (!it.sold && ok)
            {
                F.ShopItemV item = it;
                MakeClickable(pack, () => OpenTrim(item));
                HoverLift.Add(pack, pack.rectTransform, new Vector2(0f, -6f));
                DebugTarget("bazar:grand_oubli", pack);
            }
        }

        private void TrimToggle(int place)
        {
            if (!_trimKeep.Remove(place)) _trimKeep.Add(place);
            _trimHover = place;
            Sfx.Varied("carte_defausse", 0.5f, 0.1f);
            Redraw();
        }

        private static int TrimKindOrder(string kind)
        {
            switch (kind)
            {
                case "attaque": return 0;
                case "parade": return 1;
                case "pouvoir": return 2;
                case "malediction": return 4;
                default: return 3;
            }
        }

        /// <summary>L'écran du choix, à la place du comptoir. Rend faux si l'article n'est plus achetable (le comptoir se dessine alors).</summary>
        private bool DrawTrim(F.FlowView f)
        {
            F.ShopItemV it = f.hotel.shop.FirstOrDefault(s => s.index == _trimItem && s.kind == "grand_oubli");
            List<F.CardV> deck = f.deck ?? new List<F.CardV>();
            if (it == null || it.sold || it.full || it.price > f.gold || it.keep <= 0 || deck.Count <= it.keep) { TrimReset(); return false; }
            int need = it.keep, n = deck.Count;
            var places = new HashSet<int>(deck.Select(c => c.index));
            _trimKeep.RemoveWhere(x => !places.Contains(x));
            DebugTrimOpen = true; DebugTrimNeed = need; DebugTrimCards = 0;

            HotelOverlay("LE GRAND OUBLI", 600, null, 2);
            string line = "Tu gardes " + need + " cartes, les autres partent pour de bon. Salem en a déjà choisi " + need + " : clique une carte pour la garder ou l'oublier.";
            TextMeshProUGUI head = Txt(_phase, line, 22, UiKit.Cream, false, TextAlignmentOptions.Center);
            head.fontStyle = FontStyles.Italic;
            head.enableAutoSizing = true; head.fontSizeMin = 15; head.fontSizeMax = 22;
            Place(head.rectTransform, 960, 204, 1500, 32);

            // à gauche, tout le deck (rangé par genre puis par nom : les copies d'une même carte se suivent) ; à droite, la carte survolée
            const float ax = 110f, aw = 1390f, ay = 286f, ah = 590f, gap = 12f;
            TextMeshProUGUI lt = Txt(_phase, "TON DECK · " + n + " CARTES", 18, UiKit.Cream, true, TextAlignmentOptions.MidlineLeft, 4);
            PlaceTL(lt.rectTransform, ax, 246f, 600f, 26f);
            Image rule = GridBox(_phase, UiKit.Hex(0x8f7bb0), "Filet");
            PlaceTL(rule.rectTransform, 1530f, 250f, 3f, 620f);

            List<F.CardV> shown = deck.OrderBy(c => TrimKindOrder(c.kind)).ThenBy(c => c.name).ThenBy(c => c.up ? 1 : 0).ThenBy(c => c.index).ToList();
            float w = 40f; int cols = 1;
            for (float tw = 150f; tw >= 40f; tw -= 2f)
            {
                int c = Mathf.Max(1, Mathf.FloorToInt((aw + gap) / (tw + gap)));
                int rows = Mathf.CeilToInt(Mathf.Max(1, n) / (float)c);
                w = tw; cols = c;
                if (rows * (tw * 1.5625f + gap) - gap <= ah) break;
            }
            float h = w * 1.5625f, s = w / FaceW;
            for (int i = 0; i < shown.Count; i++)
                TrimCard(shown[i], ax + w * 0.5f + (i % cols) * (w + gap), ay + h * 0.5f + (i / cols) * (h + gap), s);

            _trimPreview = UiKit.Rect("Lecture en grand", _phase);
            PlaceTL(_trimPreview, 0, 0, StageW, StageH);
            _trimShown = -1;
            F.CardV hover = deck.FirstOrDefault(c => c.index == _trimHover);
            if (hover != null) TrimShow(hover);
            else
            {
                TextMeshProUGUI hint = Txt(_trimPreview, "Survole une carte pour la lire en grand.", 20, UiKit.Cream, false, TextAlignmentOptions.Center);
                hint.fontStyle = FontStyles.Italic;
                hint.textWrappingMode = TextWrappingModes.Normal;
                Place(hint.rectTransform, 1690, 480, EvenWidth(hint, hint.text, 300f) + 6f, 90);
            }

            // le compte et les trois boutons
            int kept = _trimKeep.Count;
            bool ready = kept == need;
            DebugTrimKept = kept; DebugTrimReady = ready;
            string tail = kept < need ? "   ·   encore " + (need - kept) + " à garder" : kept > need ? "   ·   " + (kept - need) + " de trop" : "";
            // sur un bout de papier : écrit à même l'établi, il se perdait dans les veines du bois
            Image slip = Img(_phase, "carton_note", "Carton du compte");
            if (slip.sprite != null) slip.color = Color.white;
            TextMeshProUGUI count = Txt(_phase, "Gardées : " + kept + " / " + need + tail, 26, UiKit.Ink, true, TextAlignmentOptions.Center, 2);
            Place(count.rectTransform, 960, 929, 900, 36);
            Place(slip.rectTransform, 960, 929, count.Measure(count.text, 900f, 0f).x + 80f, 50);
            Button back = KitButton(_phase, "bouton_creme", "REVENIR AU BAZAR", 480, 996, 340, 64, 18, UiKit.Ink, () => { TrimReset(); _hotelView = 1; Redraw(); });
            DebugTarget("oubli:retour", back.targetGraphic);
            int item = it.index;
            Button go = KitButton(_phase, ready ? "bouton_jaune" : "bouton_creme", "OUBLIER LES " + (n - need) + " AUTRES · " + it.price + " PIÈCES", 960, 996, 560, 64, 18, ready ? UiKit.Ink : UiKit.Muted, () =>
            {
                if (_v == null || _trimKeep.Count != need) return;
                DebugTrimSent++;
                List<int> keep = _trimKeep.OrderBy(x => x).ToList();
                Emit(PlayerIntent.Keep(_v.playerId, item, keep));
                TrimReset();
                _hotelView = 1;
            });
            go.interactable = ready;
            TextMeshProUGUI gl = go.GetComponentInChildren<TextMeshProUGUI>();
            TrimFit(gl, 18f);
            DebugTarget("oubli:oublier", go.targetGraphic);
            List<int> hint0 = it.keepHint.ToList();
            Button salem = KitButton(_phase, "bouton_creme", "REMETTRE LE CHOIX DE SALEM", 1500, 996, 460, 64, 16, UiKit.Ink, () =>
            {
                _trimKeep.Clear();
                foreach (int p in hint0) _trimKeep.Add(p);
                Redraw();
            });
            TrimFit(back.GetComponentInChildren<TextMeshProUGUI>(), 18f);
            TrimFit(salem.GetComponentInChildren<TextMeshProUGUI>(), 16f);
            DebugTarget("oubli:salem", salem.targetGraphic);
            return true;
        }

        /// <summary>Le libellé d'un des trois boutons : une ligne, qui rapetisse avant de toucher les bords (les traductions sont plus longues).</summary>
        private static void TrimFit(TextMeshProUGUI t, float size)
        {
            if (t == null) return;
            t.margin = new Vector4(24f, 0f, 30f, 10f);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.enableAutoSizing = true; t.fontSizeMin = 11f; t.fontSizeMax = size;
        }

        /// <summary>Une carte du deck : gardée, elle reste claire ; oubliée, elle pâlit sous la bande rouge « OUBLIÉE ».</summary>
        private void TrimCard(F.CardV c, float cx, float cy, float scale)
        {
            RectTransform face = BuildFace(_phase, "Oubli " + c.index + " " + c.name, c.classId, FlowType(c.kind), c.glyph, c.name, c.text, c.cost,
                out Image frame, out Image glow, out _, c.id, c);
            Place(face, cx, cy, FaceW, FaceH);
            face.localScale = new Vector3(scale, scale, 1f);
            DebugTrimCards++;
            if (!_trimKeep.Contains(c.index))
            {
                // la bande, en travers de la carte (dans le repère de la face, 384 × 600), comme « SORT » au Tri
                Image tag = Img(face, "__aucun", "Oubliée");
                tag.sprite = null; tag.color = UiKit.Red; tag.raycastTarget = false;
                Local(tag.rectTransform, 0f, 0f, 340f, 92f);
                tag.rectTransform.localEulerAngles = new Vector3(0f, 0f, -8f);
                UiKit.InkOutline(tag.gameObject, 4f);
                TextMeshProUGUI tt = Txt(tag.rectTransform, "OUBLIÉE", 60, UiKit.Cream, true, TextAlignmentOptions.Center, 8);
                UiKit.Stretch(tt.rectTransform);
                tt.raycastTarget = false;
                var cg = face.gameObject.AddComponent<CanvasGroup>();
                cg.alpha = 0.55f;
            }
            F.CardV card = c;
            CardEvents(frame, () => TrimShow(card), () => TrimToggle(card.index));
            DebugTarget("oubli:carte" + c.index, frame);
            _hoverables.Add((face, scale, glow));
        }

        /// <summary>La carte survolée, lue en grand dans la colonne de droite, avec ce qu'elle deviendra.</summary>
        private void TrimShow(F.CardV c)
        {
            if (_trimPreview == null || c == null) return;
            _trimHover = c.index;
            if (_trimShown == c.index) return;
            _trimShown = c.index;
            UiKit.Clear(_trimPreview);
            const float cx = 1690f, cy = 497f, w = 270f;
            RectTransform face = BuildFace(_trimPreview, "Lecture " + c.name, c.classId, FlowType(c.kind), c.glyph, c.name, c.text, c.cost,
                out Image frame, out _, out _, c.id, c);
            Place(face, cx, cy, FaceW, FaceH);
            face.localScale = new Vector3(w / FaceW, w / FaceW, 1f);
            if (frame != null) frame.raycastTarget = false;
            bool kept = _trimKeep.Contains(c.index);
            TextMeshProUGUI st = Txt(_trimPreview, kept ? "GARDÉE" : "OUBLIÉE", 24, kept ? UiKit.Hex(0x9fdc9a) : UiKit.Hex(0xff9a80), true, TextAlignmentOptions.Center, 4);
            Place(st.rectTransform, cx, cy + w * 0.78125f + 32f, 300f, 32f);
            TextMeshProUGUI how = Txt(_trimPreview, kept ? "clique-la pour l'oublier" : "clique-la pour la garder", 18, UiKit.Cream, false, TextAlignmentOptions.Center);
            how.fontStyle = FontStyles.Italic;
            Place(how.rectTransform, cx, cy + w * 0.78125f + 64f, 300f, 26f);
        }
    }
}
