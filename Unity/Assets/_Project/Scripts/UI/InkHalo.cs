using TMPro;
using UnityEngine;

namespace Deck.UI
{
    /// <summary>
    /// Le vrai trait d'encre autour d'un mot ou d'un nombre (24 décembre). Le contour de TextMeshPro ne s'est jamais vu dans le jeu :
    /// nos polices sont faites pendant la partie avec le shader mobile, dont le contour demande un mot-clé (OUTLINE_ON) que rien n'allume, et
    /// leur marge ne laisserait qu'un filet de moins d'un pixel. Ici, des copies du mot à l'encre sont posées en couronne juste derrière lui,
    /// à des distances un peu inégales : un trait épais, tracé à la main, comme sur les dessins.
    /// Les copies suivent le mot à chaque image (texte, langue, taille, place, transparence) et partent avec lui.
    /// </summary>
    [DisallowMultipleComponent]
    public class InkHalo : MonoBehaviour
    {
        /// <summary>Une copie du mot, à l'encre : jamais traduite ni comptée comme un texte du jeu.</summary>
        public class Copy : TextMeshProUGUI { }

        // la couronne : direction et distance (1 = l'épaisseur demandée) ; le bas est plus appuyé, comme une plume qui pèse
        private static readonly Vector3[] Ring =
        {
            new Vector3(1f, 0f, 1.00f), new Vector3(0.707f, 0.707f, 0.92f), new Vector3(0f, 1f, 1.02f), new Vector3(-0.707f, 0.707f, 1.06f),
            new Vector3(-1f, 0f, 0.94f), new Vector3(-0.707f, -0.707f, 1.12f), new Vector3(0f, -1f, 1.28f), new Vector3(0.707f, -0.707f, 1.16f),
        };

        private TextMeshProUGUI _t;
        private readonly Copy[] _copies = new Copy[8];
        private float _px;
        private Color _color;
        private bool _made;

        /// <summary>Entoure « t » d'un trait de « px » pixels de scène. Rappeler la fonction change le trait sans rien empiler.</summary>
        public static InkHalo Add(TextMeshProUGUI t, float px, Color color)
        {
            if (t == null || t.transform.parent == null) return null;
            if (!t.TryGetComponent(out InkHalo h)) h = t.gameObject.AddComponent<InkHalo>();
            h._t = t; h._px = px; h._color = color;
            h.Make();
            h.Follow();
            return h;
        }

        /// <summary>La même couleur, éclaircie pour tenir au milieu d'un trait noir (le rouge et le bleu du jeu s'y éteignaient).</summary>
        public static Color Bright(Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            Color b = Color.HSVToRGB(h, s, Mathf.Max(v, h > 0.2f && h < 0.5f ? 0.74f : 0.92f)); // un vert trop clair tourne à la menthe
            b.a = c.a;
            return b;
        }

        private void Make()
        {
            if (_made) return;
            _made = true;
            for (int i = 0; i < _copies.Length; i++)
            {
                var go = new GameObject("Trait d'encre", typeof(RectTransform));
                go.transform.SetParent(_t.transform.parent, false);
                go.transform.SetSiblingIndex(_t.transform.GetSiblingIndex()); // juste derrière le mot
                Copy c = go.AddComponent<Copy>();
                c.raycastTarget = false;
                _copies[i] = c;
            }
        }

        private void LateUpdate() => Follow();

        private void OnEnable() { if (_made) Follow(); }

        private void OnDisable() { foreach (Copy c in _copies) if (c != null) c.enabled = false; }

        private void OnDestroy() { foreach (Copy c in _copies) if (c != null) Destroy(c.gameObject); }

        private void Follow()
        {
            if (_t == null || !_made) return;
            bool on = _t.enabled && gameObject.activeSelf && _t.color.a > 0.004f;
            string shown = on ? Shown(_t) : "";
            on = on && shown.Length > 0;
            RectTransform from = _t.rectTransform;
            Color ink = _color;
            float a = _t.color.a;
            ink.a *= a * a; // huit copies l'une sur l'autre : le trait s'efface avec le mot, pas après lui
            for (int i = 0; i < _copies.Length; i++)
            {
                Copy c = _copies[i];
                if (c == null) continue;
                if (c.enabled != on) c.enabled = on;
                if (!on) continue;
                if (c.font != _t.font && _t.font != null) c.font = _t.font;
                if (c.text != shown) c.text = shown;
                if (c.fontStyle != _t.fontStyle) c.fontStyle = _t.fontStyle;
                if (c.alignment != _t.alignment) c.alignment = _t.alignment;
                if (c.characterSpacing != _t.characterSpacing) c.characterSpacing = _t.characterSpacing;
                if (c.lineSpacing != _t.lineSpacing) c.lineSpacing = _t.lineSpacing;
                if (c.margin != _t.margin) c.margin = _t.margin;
                if (c.textWrappingMode != _t.textWrappingMode) c.textWrappingMode = _t.textWrappingMode;
                if (c.overflowMode != _t.overflowMode) c.overflowMode = _t.overflowMode;
                if (!c.overrideColorTags) c.overrideColorTags = true;
                if (c.enableAutoSizing != _t.enableAutoSizing) c.enableAutoSizing = _t.enableAutoSizing;
                if (_t.enableAutoSizing)
                {
                    if (c.fontSizeMin != _t.fontSizeMin) c.fontSizeMin = _t.fontSizeMin;
                    if (c.fontSizeMax != _t.fontSizeMax) c.fontSizeMax = _t.fontSizeMax;
                }
                else if (c.fontSize != _t.fontSize) c.fontSize = _t.fontSize;
                if (c.color != ink) c.color = ink;

                RectTransform to = c.rectTransform;
                if (to.anchorMin != from.anchorMin) to.anchorMin = from.anchorMin;
                if (to.anchorMax != from.anchorMax) to.anchorMax = from.anchorMax;
                if (to.pivot != from.pivot) to.pivot = from.pivot;
                if (to.sizeDelta != from.sizeDelta) to.sizeDelta = from.sizeDelta;
                if (to.localRotation != from.localRotation) to.localRotation = from.localRotation;
                if (to.localScale != from.localScale) to.localScale = from.localScale;
                float d = _px * Ring[i].z * Mathf.Abs(from.localScale.x);
                Vector2 at = from.anchoredPosition + new Vector2(Ring[i].x, Ring[i].y) * d;
                if (to.anchoredPosition != at) to.anchoredPosition = at;
            }
        }

        private static string Shown(TextMeshProUGUI t) => (t is LocText l ? l.Shown : t.text) ?? "";
    }
}
