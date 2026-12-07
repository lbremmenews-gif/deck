using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// « Tu es possédé », interface v2 : la scène assombrie, le ruban, la carte du Possédé animée, le texte à l'encre crème,
    /// la languette verte à droite pour accepter. La cinématique de l'œil passe avant (rien ne change là-dessus).
    /// </summary>
    public sealed partial class GreyboxUI
    {
        private void DrawRevealV2(int playerId)
        {
            Rect r = _overlay.rect;
            float s = Mathf.Min(r.width / 1920f, r.height / 1080f);
            if (s <= 0f) s = 1f;
            Image dim = Pic(_overlay, null, "Voile");
            dim.color = new Color(0.114f, 0.102f, 0.137f, 0.94f);
            dim.rectTransform.anchorMin = Vector2.zero; dim.rectTransform.anchorMax = Vector2.one;
            dim.rectTransform.offsetMin = dim.rectTransform.offsetMax = Vector2.zero;
            dim.raycastTarget = true;
            RectTransform stage = UiKit.Rect("Scène", _overlay);
            stage.anchorMin = stage.anchorMax = new Vector2(0.5f, 0.5f);
            stage.sizeDelta = new Vector2(1920f, 1080f);
            stage.localScale = new Vector3(s, s, 1f);

            Image rib = Pic(stage, "ruban_titre", "Ruban");
            At(rib.rectTransform, 960, 150, 760, 84);
            if (rib.sprite == null) rib.color = UiKit.Red;
            rib.color = UiKit.Hex(0xe8573f);
            Label(rib.rectTransform, "TU ES LE POSSÉDÉ", 36, UiKit.Cream, true, 0, -2, 620, 60, 10f);

            Texture2D flip = null;
            if (_art != null && _art.flips != null)
                foreach (Texture2D t in _art.flips) if (t != null && t.name == "flip_possede") flip = t;
            RectTransform card = UiKit.Rect("Le Possédé", stage);
            At(card, 960, 540, 330, 516);
            card.localEulerAngles = new Vector3(0, 0, -1.5f);
            if (flip != null)
            {
                SheetPlayer sp = SheetPlayer.Make(card, "Planche", flip, Deck.Vfx.CardFlipbook.Columns, Deck.Vfx.CardFlipbook.Rows);
                sp.frames = 12; sp.fps = 12f;
                var rt = (RectTransform)sp.transform;
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            }
            else
            {
                var ri = card.gameObject.AddComponent<RawImage>();
                ri.texture = _art != null ? _art.possede : null;
                ri.raycastTarget = false;
            }

            TextMeshProUGUI line = Label(stage, TraitorRevealText, 28, UiKit.Cream, false, 960 - 960, 870 - 540, 1100, 90, 0f);
            line.fontStyle = FontStyles.Italic;
            line.textWrappingMode = TextWrappingModes.Normal;
            Label(stage, "Personne d'autre ne le sait. Cache-le bien.", 21, UiKit.Hex(0xb9ac8f), false, 0, 940 - 540, 1000, 34, 0f);

            Image tab = Pic(stage, "languette_valider", "J'accepte");
            At(tab.rectTransform, 1920 - 95 + 10, 950, 190, 120);
            if (tab.sprite == null) tab.color = UiKit.Green;
            tab.raycastTarget = true;
            var b = tab.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            int p = playerId;
            b.onClick.AddListener(() => { Sfx.Play("clic", 0.6f); MarkRevealSeen(p); });
            HoverLift.Add(tab, tab.rectTransform, new Vector2(-8f, 0f));
            Label(stage, "j'accepte", 19, UiKit.Cream, false, 1846 - 960, 1028 - 540, 160, 30, 0f);
        }

        private Image Pic(Transform parent, string sprite, string name)
        {
            RectTransform rt = UiKit.Rect(name, parent);
            var im = rt.gameObject.AddComponent<Image>();
            im.sprite = sprite != null && _art != null ? _art.Ui(sprite) : null;
            im.raycastTarget = false;
            return im;
        }

        /// <summary>Place dans la scène 1920 × 1080 (centre, y vers le bas).</summary>
        private static void At(RectTransform rt, float cx, float cy, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(cx - 960f, 540f - cy);
        }

        private TextMeshProUGUI Label(Transform parent, string text, float size, Color c, bool bold, float x, float y, float w, float h, float spacing)
        {
            TextMeshProUGUI t = UiKit.Text(parent, text, size, c);
            if (_art != null) { TMP_FontAsset f = bold && _art.fontBold != null ? _art.fontBold : _art.font; if (f != null) t.font = f; }
            t.alignment = TextAlignmentOptions.Center;
            t.characterSpacing = spacing;
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(x, -y);
            return t;
        }
    }
}
