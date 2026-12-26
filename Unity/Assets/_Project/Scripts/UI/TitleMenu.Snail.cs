using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    // L'escargot des marges (20 décembre, polir : les bêta-testeurs trouvent le jeu « parfois un peu trop austère »).
    // Clin d'œil aux escargots des manuscrits médiévaux : sur la page de titre, un petit escargot à la plume rampe sur la ligne
    // d'horizon de la page de gauche, entre le menu et le pli (x 620 à 920 dans l'image du titre, sol à y 897), fait demi-tour au bout,
    // et rentre dans sa coquille trois secondes quand on clique dessus. Dessins Resources/Ui/escargot_a, _b, _cache (Docs/maquette-vfx/escargot.js).
    public partial class TitleMenu
    {
        private Image _snail;
        private Sprite _snailA, _snailB, _snailHide;
        private float _snailX = 700f, _snailDir = 1f, _snailHideUntil = -10f, _snailAcc;
        private const float SnailMin = 620f, SnailMax = 920f, SnailGround = 897f, SnailW = 66f, SnailH = 40f, SnailSpeed = 5f;
        /// <summary>Pour l'essai : l'escargot est posé, sa place (x), et s'il est rentré dans sa coquille.</summary>
        public bool DebugSnail => _snail != null && _snail.gameObject.activeSelf;
        public float DebugSnailX => _snailX;
        public bool DebugSnailHidden => Time.time < _snailHideUntil;

        private void BuildSnail(Transform host)
        {
            _snailA = _art != null ? _art.Ui("escargot_a") : null;
            _snailB = _art != null ? _art.Ui("escargot_b") : null;
            _snailHide = _art != null ? _art.Ui("escargot_cache") : null;
            if (_snailA == null || _snailB == null || _snailHide == null) return;
            _snail = Img(host, "escargot_a", "Escargot des marges");
            _snail.preserveAspect = true;
            _snailX = Mathf.Lerp(SnailMin, SnailMax, Random.value);
            _snailDir = Random.value < 0.5f ? -1f : 1f;
            PlaceSnail();
        }

        private void PlaceSnail() => Place(_snail.rectTransform, Mathf.Round(_snailX), SnailGround - SnailH * 0.5f + 1f, SnailW, SnailH);

        /// <summary>Chaque image, page de titre : l'escargot avance à 12 images/s (deux images de reptation), cliqué il se cache.</summary>
        private void TickSnail(Vector2 pm, bool click)
        {
            if (_snail == null) return;
            bool on = _current == Page.Title;
            if (_snail.gameObject.activeSelf != on) _snail.gameObject.SetActive(on);
            if (!on) return;
            if (click && Mathf.Abs(pm.x - _snailX) < SnailW * 0.6f && Mathf.Abs(pm.y - (SnailGround - SnailH * 0.5f)) < SnailH * 0.8f)
            {
                if (Time.time >= _snailHideUntil) Sfx.Varied("paupiere", 0.5f, 0.12f);
                _snailHideUntil = Time.time + 3f;
            }
            if (Time.time < _snailHideUntil) { _snail.sprite = _snailHide; return; }
            // il rampe par à-coups : tendu (il avance), ramassé (il tire sa coquille), une demi-seconde chacun
            bool stretch = Mathf.Repeat(Time.time, 1f) < 0.5f;
            _snail.sprite = stretch ? _snailA : _snailB;
            _snailAcc += Time.deltaTime;
            while (_snailAcc >= 1f / 12f)
            {
                _snailAcc -= 1f / 12f;
                if (!stretch) continue;
                _snailX += _snailDir * SnailSpeed * 2f / 12f; // il n'avance que la moitié du temps : 5 px/s en moyenne
                if (_snailX > SnailMax) { _snailX = SnailMax; _snailDir = -1f; }
                if (_snailX < SnailMin) { _snailX = SnailMin; _snailDir = 1f; }
            }
            _snail.rectTransform.localScale = new Vector3(_snailDir, 1f, 1f);
            PlaceSnail();
        }

        /// <summary>Essai : clique l'escargot (il rentre dans sa coquille) ; faux s'il n'est pas posé.</summary>
        public bool DebugPokeSnail()
        {
            if (!DebugSnail) return false;
            _snailHideUntil = Time.time + 3f;
            _snail.sprite = _snailHide;
            return true;
        }
    }
}
