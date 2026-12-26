using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace Deck.UI
{
    /// <summary>Petites fabriques uGUI pour l'interface greybox construite par code.</summary>
    public static class UiKit
    {
        // Palette de la DA « tarot minimaliste ».
        public static readonly Color Cream = Hex(0xefe4c8);
        public static readonly Color Ink = Hex(0x15131a);
        public static readonly Color Red = Hex(0xc2412b);
        public static readonly Color Blue = Hex(0x2b4f8f);
        public static readonly Color Ochre = Hex(0xe0ac35);
        public static readonly Color Green = Hex(0x4f7d55);

        public static readonly Color Paper = Ink;                       // couleur du texte courant
        public static readonly Color PanelColor = new Color(0.937f, 0.894f, 0.784f, 0.93f);
        public static readonly Color ButtonColor = Hex(0xf7efdc);
        public static readonly Color ButtonSelected = Ochre;
        public static readonly Color Muted = Hex(0x6f6559);
        public static readonly Color Danger = Red;

        /// <summary>
        /// Un voile clair (des rayons) posé sur un aplat. Le jeu mélange en espace linéaire : le même blanc à 0,15 y ressort deux fois plus
        /// que sur une maquette. Rend l'opacité qui donne à l'écran le mélange « look » voulu sur cette couleur.
        /// Le voile garde un peu de la teinte du dessous : tout blanc, il grisait l'ocre et le rouge (Collection, 24 décembre).
        /// </summary>
        public static Color Glow(Color under, float look)
        {
            float d = under.grayscale, lin = Mathf.GammaToLinearSpace(d), top = Mathf.Max(0.01f, under.maxColorComponent);
            Color c = Color.Lerp(Color.white, new Color(under.r / top, under.g / top, under.b / top, 1f), 0.6f);
            c.a = Mathf.Clamp01((Mathf.GammaToLinearSpace(Mathf.Lerp(d, 1f, look)) - lin) / Mathf.Max(0.05f, Mathf.GammaToLinearSpace(c.grayscale) - lin));
            return c;
        }

        public static Color Hex(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);

        /// <summary>Gros contour d'encre autour d'un aplat (le trait de la DA).</summary>
        public static void InkOutline(GameObject go, float width = 3f)
        {
            var o = go.AddComponent<UnityEngine.UI.Outline>();
            o.effectColor = Ink;
            o.effectDistance = new Vector2(width, -width);
        }

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Panel(string name, Transform parent, Color color)
        {
            RectTransform rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            img.color = color;
            img.raycastTarget = false;
            if (color.a > 0.5f) InkOutline(rt.gameObject);
            return rt;
        }

        public static void Anchor(RectTransform rt, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
        }

        public static void Stretch(RectTransform rt, float padding = 0f) => Anchor(rt, Vector2.zero, Vector2.one, new Vector2(padding, padding), new Vector2(-padding, -padding));

        public static UnityEngine.UI.VerticalLayoutGroup Column(RectTransform rt, int spacing = 8, int padding = 12)
        {
            var v = rt.gameObject.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = new RectOffset(padding, padding, padding, padding);
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            return v;
        }

        public static UnityEngine.UI.HorizontalLayoutGroup Row(RectTransform rt, int spacing = 8, int padding = 0)
        {
            var h = rt.gameObject.AddComponent<UnityEngine.UI.HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.padding = new RectOffset(padding, padding, padding, padding);
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = true;
            return h;
        }

        public static TextMeshProUGUI Text(Transform parent, string text, float size = 22f, Color? color = null, FontStyles style = FontStyles.Normal)
        {
            RectTransform rt = Rect("Texte", parent);
            var t = rt.gameObject.AddComponent<LocText>();
            t.text = text;
            t.fontSize = size;
            t.color = color ?? Paper;
            t.fontStyle = style;
            t.richText = true;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.raycastTarget = false;
            return t;
        }

        public static UnityEngine.UI.Button Button(Transform parent, string label, UnityAction onClick, bool interactable = true, bool selected = false, float minHeight = 48f, float size = 21f)
        {
            RectTransform rt = Rect("Bouton " + label, parent);
            var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            img.color = selected ? ButtonSelected : ButtonColor;
            img.raycastTarget = true;
            InkOutline(rt.gameObject, 2f);
            var button = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = img;
            button.interactable = interactable;
            var colors = button.colors;
            colors.disabledColor = new Color(0.80f, 0.76f, 0.66f, 0.85f);
            colors.highlightedColor = new Color(1f, 0.93f, 0.72f);
            button.colors = colors;
            if (onClick != null) button.onClick.AddListener(onClick);
            var le = rt.gameObject.AddComponent<UnityEngine.UI.LayoutElement>();
            le.minHeight = minHeight;

            TextMeshProUGUI t = Text(rt, label, size, Ink);
            t.alignment = TextAlignmentOptions.Center;
            t.margin = new Vector4(10, 4, 10, 4);
            Stretch(t.rectTransform);
            return button;
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                GameObject child = t.GetChild(i).gameObject;
                child.SetActive(false);
                if (Application.isPlaying) Object.Destroy(child);
                else Object.DestroyImmediate(child);
            }
        }
    }
}
