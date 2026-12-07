using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace Deck.UI
{
    /// <summary>Petites fabriques uGUI pour l'interface greybox construite par code.</summary>
    public static class UiKit
    {
        public static readonly Color Paper = new Color(0.93f, 0.89f, 0.80f);
        public static readonly Color PanelColor = new Color(0.16f, 0.15f, 0.17f, 0.96f);
        public static readonly Color Ink = new Color(0.10f, 0.09f, 0.10f);
        public static readonly Color ButtonColor = new Color(0.86f, 0.80f, 0.68f);
        public static readonly Color ButtonSelected = new Color(0.93f, 0.71f, 0.27f);
        public static readonly Color Muted = new Color(0.70f, 0.66f, 0.60f);
        public static readonly Color Danger = new Color(0.78f, 0.25f, 0.20f);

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
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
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
            var button = rt.gameObject.AddComponent<UnityEngine.UI.Button>();
            button.targetGraphic = img;
            button.interactable = interactable;
            var colors = button.colors;
            colors.disabledColor = new Color(0.45f, 0.43f, 0.40f, 0.8f);
            colors.highlightedColor = new Color(1f, 0.95f, 0.85f);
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
