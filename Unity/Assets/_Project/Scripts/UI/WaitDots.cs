using TMPro;
using Deck.Rules;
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
        private Image _glassImg;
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
                // à gauche du texte, à sa hauteur, sans changer la place du texte (PlaceGlass)
                var go = new GameObject("Sablier", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(t.transform, false);
                w._glass = (RectTransform)go.transform;
                w._glass.anchorMin = w._glass.anchorMax = new Vector2(0.5f, 0.5f);
                Image im = go.GetComponent<Image>(); w._glassImg = im; im.enabled = false; im.sprite = hourglass; im.raycastTarget = false; im.color = new Color(t.color.r, t.color.g, t.color.b, 0.9f);   // le sablier est dessiné en blanc : il prend la couleur du texte
            }
            w.Tick();
            if (w._glass != null) { t.ForceMeshUpdate(); w.PlaceGlass(); }
            return w;
        }

        private void Update() => Tick();
        private void LateUpdate() => PlaceGlass();

        /// <summary>
        /// Le sablier se pose à gauche de la première lettre dessinée. Avant, sa place venait d'une largeur calculée à l'avance, fausse
        /// quand le texte ajuste sa taille : il tombait au milieu de « En attente des autres » (capture de Loïc, 21 décembre).
        /// </summary>
        private void PlaceGlass()
        {
            if (_t == null || _glass == null) return;
            TMP_TextInfo info = _t.textInfo;
            float left = float.MaxValue, top = 0f, bottom = 0f;
            for (int i = 0; info != null && i < info.characterCount && i < info.characterInfo.Length; i++)
            {
                TMP_CharacterInfo c = info.characterInfo[i];
                if (c.character == ' ' || c.character == '\n') continue;
                if (left < float.MaxValue && c.lineNumber != 0) break;   // un texte sur deux lignes : à côté de la première
                if (c.origin < left) { left = c.origin; top = c.ascender; bottom = c.descender; }
            }
            _glassImg.enabled = left < float.MaxValue;
            if (!_glassImg.enabled) return;
            float size = _t.fontSize;
            Vector2 mid = _t.rectTransform.rect.center;
            _glass.sizeDelta = new Vector2(size * 0.75f, size);
            _glass.anchoredPosition = new Vector2(left - size * 0.75f - 4f - mid.x, (top + bottom) * 0.5f - mid.y);
        }

        /// <summary>Tests (à chaque capture) : le texte d'une attente dont le sablier touche une lettre dessinée, sinon null.</summary>
        public static string DebugTouching()
        {
            foreach (WaitDots w in FindObjectsByType<WaitDots>(FindObjectsSortMode.None))
            {
                if (w._t == null || w._glass == null || !w._glassImg.enabled || !w._t.isActiveAndEnabled) continue;
                Vector2 at = w._glass.anchoredPosition + w._t.rectTransform.rect.center, half = w._glass.sizeDelta * 0.5f;
                TMP_TextInfo info = w._t.textInfo;
                for (int i = 0; info != null && i < info.characterCount && i < info.characterInfo.Length; i++)
                {
                    TMP_CharacterInfo c = info.characterInfo[i];
                    if (!c.isVisible) continue;
                    if (c.topRight.x > at.x - half.x && c.bottomLeft.x < at.x + half.x && c.topRight.y > at.y - half.y && c.bottomLeft.y < at.y + half.y) return w._base;
                }
            }
            return null;
        }

        private void Tick()
        {
            if (_t == null) return;
            float t = Time.unscaledTime - _t0;
            int n = Mathf.FloorToInt(t / 0.38f) % 4;
            if (n != _shown)
            {
                _shown = n;
                string dots = "";
                for (int i = 0; i < 3; i++) dots += i == n ? "<alpha=#00>." : ".";   // une fois transparents, les points restants le restent (« </alpha> » n'existe pas : écrit en transparent, il poussait la phrase à gauche)
                // la phrase est traduite entière, avec ses points de suspension : les points animés empêchaient de la reconnaître
                if (_t is LocText l && !Loc.IsFrench) l.Put(_base + dots, Loc.T(_base + "…").TrimEnd('…', ' ') + dots);
                else _t.text = _base + dots;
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
