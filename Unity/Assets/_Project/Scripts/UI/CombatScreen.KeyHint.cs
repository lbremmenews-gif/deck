using TMPro;
using UnityEngine;

namespace Deck.UI
{
    // Confort (21 décembre) : les touches 1 à 0 jouent les cartes de la main, mais personne ne le devine. Au-dessus de la carte
    // survolée, en petit, à l'encre : « touche 3 ». Seulement si le clavier en combat est allumé (Réglages), pendant mon tour,
    // sans fenêtre ouverte ni visée. L'étiquette est une enfant de la carte : elle monte, grossit et passe devant avec elle.
    public sealed partial class CombatScreen
    {
        private TextMeshProUGUI _keyHint;
        private CardW _keyHintOn;

        /// <summary>Tests : le mot montré au-dessus de la carte survolée (vide sinon).</summary>
        public string DebugKeyHint => _keyHint != null && _keyHint.gameObject.activeSelf ? _keyHint.text : "";

        private void TickKeyHint()
        {
            CardW h = _hover;
            bool show = KeysOn && h != null && h.root != null && h.state == 0 && _drag == null && _aimCard == null && _aimPower < 0
                && !_popupOpen && _v != null && _v.phase == "Combat" && !_v.endedTurn && !_v.downed;
            int slot = -1;
            if (show)
            {
                int n = 0;
                foreach (CardW c in _handOrder)
                {
                    if (c == null || c.state != 0) continue;
                    if (c == h) { slot = n; break; }
                    n++;
                }
                show = slot >= 0 && slot < 10; // dix touches : 1 à 9 puis 0
            }
            if (!show)
            {
                if (_keyHint != null) _keyHint.gameObject.SetActive(false);
                _keyHintOn = null;
                return;
            }
            if (_keyHint == null || _keyHintOn != h)
            {
                if (_keyHint != null) Destroy(_keyHint.gameObject);
                _keyHint = Txt(h.root, "", 19, UiKit.Ink, false, TextAlignmentOptions.Bottom);
                _keyHint.name = "Touche";
                _keyHint.fontStyle = FontStyles.Italic;
                _keyHint.raycastTarget = false;
                _keyHint.textWrappingMode = TextWrappingModes.NoWrap;
                try { _keyHint.outlineWidth = 0.2f; _keyHint.outlineColor = UiKit.Cream; } catch (System.NullReferenceException) { }
                RectTransform r = _keyHint.rectTransform;
                r.anchorMin = r.anchorMax = new Vector2(0.5f, 1f);
                r.pivot = new Vector2(0.5f, 0f);
                _keyHintOn = h;
            }
            _keyHint.gameObject.SetActive(true);
            _keyHint.text = "touche " + ((slot + 1) % 10);
            // l'étiquette garde la même taille à l'écran quelle que soit l'échelle de la carte (main, survol)
            float s = Mathf.Max(0.05f, Mathf.Abs(h.root.localScale.x));
            RectTransform rt = _keyHint.rectTransform;
            rt.localScale = new Vector3(1f / s, 1f / s, 1f);
            rt.sizeDelta = new Vector2(160f, 28f);
            rt.anchoredPosition = new Vector2(0f, 6f / s);
            rt.SetAsLastSibling();
        }
    }
}
