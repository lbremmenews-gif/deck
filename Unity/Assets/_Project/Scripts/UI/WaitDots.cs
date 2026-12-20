using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// « En attente des autres… » qui vit (20 décembre, polir : « que le jeu sorte de son aspect beta, amateur »). Les trois points
    /// s'écrivent l'un après l'autre comme à la plume (les points pas encore écrits restent là, transparents : la ligne ne bouge pas),
    /// et un petit sablier à l'encre (Resources/Ui/sablier, Docs/maquette-vfx/poche.js) se retourne toutes les 2,4 s à gauche du texte.
    /// Se pose sur un texte qui finit par « … » : WaitDots.On(texte, sablier).
    /// </summary>
    public sealed class WaitDots : MonoBehaviour
    {
        private TextMeshProUGUI _t;
        private string _base;
        private int _shown = -1;
        private RectTransform _glass;
        private float _t0;

        public static WaitDots On(TextMeshProUGUI t, Sprite hourglass)
        {
            if (t == null) return null;
            string s = t.text ?? "";
            string b = s.EndsWith("…") ? s.Substring(0, s.Length - 1) : s.EndsWith("...") ? s.Substring(0, s.Length - 3) : null;
            if (b == null) return null;
            WaitDots w = t.gameObject.GetComponent<WaitDots>() ?? t.gameObject.AddComponent<WaitDots>();
            w._t = t; w._base = b; w._t0 = Time.unscaledTime; w._shown = -1;
            if (hourglass != null && w._glass == null)
            {
                // à gauche du texte, à sa hauteur, sans changer la place du texte
                t.ForceMeshUpdate();
                float tw = Mathf.Min(t.GetPreferredValues(b + "...").x, t.rectTransform.rect.width);
                float x = t.alignment == TextAlignmentOptions.Left || t.alignment == TextAlignmentOptions.MidlineLeft || t.alignment == TextAlignmentOptions.TopLeft
                    ? -t.rectTransform.rect.width * 0.5f - 22f : -tw * 0.5f - 22f;
                var go = new GameObject("Sablier", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(t.transform, false);
                w._glass = (RectTransform)go.transform;
                w._glass.anchorMin = w._glass.anchorMax = new Vector2(0.5f, 0.5f);
                w._glass.sizeDelta = new Vector2(t.fontSize * 0.75f, t.fontSize);
                w._glass.anchoredPosition = new Vector2(x, 0f);
                Image im = go.GetComponent<Image>(); im.sprite = hourglass; im.raycastTarget = false; im.color = new Color(t.color.r, t.color.g, t.color.b, 0.9f);   // le sablier est dessiné en blanc : il prend la couleur du texte
            }
            w.Tick();
            return w;
        }

        private void Update() => Tick();

        private void Tick()
        {
            if (_t == null) return;
            float t = Time.unscaledTime - _t0;
            int n = Mathf.FloorToInt(t / 0.38f) % 4;
            if (n != _shown)
            {
                _shown = n;
                string dots = "";
                for (int i = 0; i < 3; i++) dots += i < n ? "." : "<alpha=#00>.</alpha>";
                _t.text = _base + dots;
            }
            if (_glass != null)
            {
                // posé 2 s, puis retourné en 0,4 s (un aller ease-out)
                float c = t % 2.4f;
                float k = c < 2f ? 0f : Mathf.SmoothStep(0f, 1f, (c - 2f) / 0.4f);
                int flips = Mathf.FloorToInt(t / 2.4f);
                _glass.localEulerAngles = new Vector3(0f, 0f, -(flips % 2) * 180f - k * 180f);
            }
        }
    }
}
