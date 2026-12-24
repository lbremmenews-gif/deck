using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    // Confort (21 décembre) : les touches 1 à 0 jouent les cartes de la main, mais personne ne le devine. Au-dessus de la carte
    // survolée, en petit, à l'encre : « touche 3 ». Seulement si le clavier en combat est allumé (Réglages), pendant mon tour,
    // sans fenêtre ouverte ni visée. L'étiquette est une enfant de la carte : elle monte, grossit et passe devant avec elle.
    public sealed partial class CombatScreen
    {
        private TextMeshProUGUI _keyHint;
        private RectTransform _keyHintBox;   // le petit papier : à même le dessin, le mot se perdait sur la carte de l'ange derrière (24 décembre)
        private CardW _keyHintOn;

        /// <summary>Tests : le mot montré au-dessus de la carte survolée (vide sinon).</summary>
        public string DebugKeyHint => _keyHint != null && _keyHint.gameObject.activeInHierarchy ? _keyHint.text : "";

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
                if (_keyHintBox != null) _keyHintBox.gameObject.SetActive(false);
                _keyHintOn = null;
                return;
            }
            if (_keyHint == null || _keyHintOn != h)
            {
                if (_keyHintBox != null) Destroy(_keyHintBox.gameObject);
                var box = new GameObject("Touche", typeof(RectTransform), typeof(Image), typeof(Outline));
                _keyHintBox = (RectTransform)box.transform;
                _keyHintBox.SetParent(h.root, false);
                Image paper = box.GetComponent<Image>();
                paper.color = UiKit.Cream;
                paper.raycastTarget = false;
                Outline edge = box.GetComponent<Outline>();
                edge.effectColor = UiKit.Ink;
                edge.effectDistance = new Vector2(1.5f, -1.5f);
                _keyHintBox.anchorMin = _keyHintBox.anchorMax = new Vector2(0.5f, 1f);
                _keyHintBox.pivot = new Vector2(0.5f, 0f);
                _keyHint = Txt(_keyHintBox, "", 18, UiKit.Ink, false, TextAlignmentOptions.Center);
                _keyHint.fontStyle = FontStyles.Italic;
                _keyHint.raycastTarget = false;
                _keyHint.textWrappingMode = TextWrappingModes.NoWrap;
                RectTransform r = _keyHint.rectTransform;
                r.anchorMin = Vector2.zero;
                r.anchorMax = Vector2.one;
                r.offsetMin = r.offsetMax = Vector2.zero;
                _keyHintOn = h;
            }
            _keyHintBox.gameObject.SetActive(true);
            string word = "touche " + ((slot + 1) % 10);
            if (_keyHint.text != word) _keyHint.text = word;
            // l'étiquette garde la même taille à l'écran quelle que soit l'échelle de la carte (main, survol)
            float s = Mathf.Max(0.05f, Mathf.Abs(h.root.localScale.x));
            RectTransform rt = _keyHintBox;
            rt.localScale = new Vector3(1f / s, 1f / s, 1f);
            rt.sizeDelta = new Vector2(Mathf.Max(84f, _keyHint.preferredWidth + 18f), 26f);
            rt.anchoredPosition = new Vector2(0f, 5f / s);
            rt.SetAsLastSibling();
        }
    }
}
