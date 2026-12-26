using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    // Confort (21 décembre) : les touches 1 à 0 jouent les cartes de la main, mais personne ne le devine. Au-dessus de la carte
    // survolée, en petit, à l'encre : « touche 3 ». Seulement si le clavier en combat est allumé (Réglages), pendant mon tour,
    // sans fenêtre ouverte ni visée. L'étiquette est une enfant de la carte : elle monte, grossit et passe devant avec elle.
    // La même étiquette, en rouge, dit deux secondes pourquoi une carte qu'on vient de cliquer ne se joue pas (26 décembre) : « Pas assez
    // d'énergie : il t'en manque 1. », « Aucun héros n'est tombé. » Avant, elle secouait la tête sans un mot.
    public sealed partial class CombatScreen
    {
        private TextMeshProUGUI _keyHint;
        private RectTransform _keyHintBox;   // le petit papier : à même le dessin, le mot se perdait sur la carte de l'ange derrière (24 décembre)
        private CardW _keyHintOn;
        private CardW _refused;          // la carte refusée, quand, et la raison dite par les règles (CardV.whyNot)
        private float _refusedAt = -10f;
        private string _refusedWhy = "";
        private const float RefusalLife = 2.2f, RefusalWide = 340f;
        private string _keyHintWord = "";
        private Vector2 _keyHintSize = new Vector2(84f, 26f);

        /// <summary>Tests : le mot montré au-dessus de la carte survolée (vide sinon).</summary>
        public string DebugKeyHint => _keyHint != null && _keyHint.gameObject.activeInHierarchy ? _keyHint.text : "";

        private void TickKeyHint()
        {
            // refusée au clavier, la souris ailleurs : la raison se lit quand même au-dessus d'elle ; une autre carte survolée l'efface
            bool refusal = _refused != null && _refused.root != null && _refusedWhy.Length > 0 && Now - _refusedAt < RefusalLife && (_hover == null || _hover == _refused);
            CardW h = refusal ? _refused : _hover;
            bool show = h != null && h.root != null && h.state == 0 && _drag == null && _aimCard == null && _aimPower < 0
                && !_popupOpen && _v != null && _v.phase == "Combat" && !_v.endedTurn && !_v.downed;
            string why = show && refusal ? _refusedWhy : "";
            if (why.Length == 0) show = show && KeysOn;
            int slot = -1;
            if (show && why.Length == 0)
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
                _keyHintWord = "";
            }
            _keyHintBox.gameObject.SetActive(true);
            bool no = why.Length > 0;
            string word = no ? why : "touche " + ((slot + 1) % 10);
            if (_keyHintWord != word)
            {
                _keyHintWord = word;
                _keyHint.fontStyle = no ? FontStyles.Bold : FontStyles.Italic;
                _keyHint.fontSize = no ? 21f : 18f;
                _keyHint.color = no ? UiKit.Red : UiKit.Ink;
                if (no)
                {
                    // coupée à la fin d'un membre de phrase : « Pas assez d'énergie : / il t'en manque 1. »
                    _keyHint.fontSizeMax = 21f;
                    Typo.PutVerses(_keyHint, word, RefusalWide, 21f, 3);
                    Vector2 need = _keyHint.GetPreferredValues(_keyHint is LocText said ? said.Shown : _keyHint.text, 9999f, 0f);
                    _keyHintSize = new Vector2(Mathf.Max(84f, need.x + 30f), need.y + 14f);
                }
                else
                {
                    _keyHint.text = word;
                    _keyHintSize = new Vector2(Mathf.Max(84f, _keyHint.Measure(word).x + 18f), 26f);
                }
            }
            // l'étiquette garde la même taille à l'écran quelle que soit l'échelle de la carte (main, survol)
            float s = Mathf.Max(0.05f, Mathf.Abs(h.root.localScale.x));
            RectTransform rt = _keyHintBox;
            rt.localScale = new Vector3(1f / s, 1f / s, 1f);
            rt.sizeDelta = _keyHintSize;
            rt.anchoredPosition = new Vector2(0f, 5f / s);
            rt.SetAsLastSibling();
        }
    }
}
