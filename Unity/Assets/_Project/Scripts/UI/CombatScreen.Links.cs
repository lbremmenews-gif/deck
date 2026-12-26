using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using F = Deck.Rules.Flow;

namespace Deck.UI
{
    /// <summary>
    /// « Va avec » en images (24 décembre) : sous une carte à prendre, les cartes de mon deck qui vont avec elle ne sont plus une ligne de
    /// noms en petit, mais leurs dessins, en vignettes. On les reconnaît d'un coup d'œil ; au survol, la bulle dit leur nom et ce qu'elles font.
    /// </summary>
    public sealed partial class CombatScreen
    {
        /// <summary>Pour les tests : combien de vignettes « va avec » sont posées à l'écran.</summary>
        public int DebugLinkThumbs;

        /// <summary>Les noms cités par la ligne des règles (« Va avec : A, B. »), sans doublon.</summary>
        private static List<string> GoesWithNames(string line)
        {
            int k = (line ?? "").IndexOf(':');
            if (k < 0) return new List<string>();
            return line.Substring(k + 1).TrimEnd('.', ' ').Split(',').Select(n => n.Trim()).Where(n => n.Length > 0).Distinct().ToList();
        }

        /// <summary>
        /// Une rangée de vignettes centrée en (cx, cy), avec son petit titre au-dessus (son milieu, « capY »). Faux si une seule des cartes n'a
        /// pas de dessin : l'appelant garde alors sa ligne de texte.
        /// </summary>
        private bool LinkThumbs(Transform parent, bool local, List<string> names, string caption, Color ink, float cx, float cy, float capY, float w, float gap)
        {
            List<F.CardV> deck = _v != null && _v.hasFlow && _v.flow != null ? _v.flow.deck : null;
            if (deck == null || names.Count == 0) return false;
            var cards = new List<(F.CardV card, Texture2D art)>();
            foreach (string n in names)
            {
                // la ligne cite le nom de base ; dans mon deck, une carte améliorée s'appelle « Vigile+ » (revue 47 : toute la rangée redevenait du texte)
                F.CardV c = deck.FirstOrDefault(x => x.name == n) ?? deck.FirstOrDefault(x => x.name != null && x.name.StartsWith(n + "+", System.StringComparison.Ordinal));
                Texture2D art = c != null ? CardArt(ShadowArtId(ForgeArtId(c.id), c)) : null;
                if (art == null) return false;
                cards.Add((c, art));
            }
            void Put(RectTransform rt, float x, float y, float pw, float ph) { if (local) Local(rt, x, y, pw, ph); else Place(rt, x, y, pw, ph); }

            TextMeshProUGUI cap = Txt(parent, caption, 18, ink, true, TextAlignmentOptions.Center, 3);
            cap.raycastTarget = false; cap.textWrappingMode = TextWrappingModes.NoWrap;
            Put(cap.rectTransform, cx, capY, 400f, 26f);

            float h = Mathf.Round(w * 224f / 324f); // la fenêtre du dessin sur la carte
            for (int i = 0; i < cards.Count; i++)
            {
                Image box = Img(parent, "__aucun", "Va avec " + cards[i].card.name);
                box.sprite = null; box.color = UiKit.Cream; box.raycastTarget = true;
                Put(box.rectTransform, cx + (i - (cards.Count - 1) * 0.5f) * (w + gap), cy, w, h);
                UiKit.InkOutline(box.gameObject, 3f);
                RectTransform pr = UiKit.Rect("Dessin", box.transform);
                UiKit.Stretch(pr);
                RawImage pic = pr.gameObject.AddComponent<RawImage>();
                pic.texture = cards[i].art; pic.raycastTarget = false;
                CardTint.Back(pic, CardTint.Of(cards[i].card.kind));
                CatFace(pic, false);
                TipOnText(box.rectTransform, cards[i].card.name, cards[i].card.text);
                HoverLift.Add(box, box.rectTransform, new Vector2(0f, -4f));
                DebugLinkThumbs++;
            }
            return true;
        }
    }
}
