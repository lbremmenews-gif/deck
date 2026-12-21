using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    // L'œil pleure quand on veut partir (21 décembre, polir : jeu « parfois un peu trop austère »). Sur l'accueil, quand QUITTER est
    // choisi depuis un instant, une larme (emo_goutte, la goutte des réactions du combat) perle au coin gauche du grand œil, glisse
    // dans le ciel et s'efface, puis une autre. Le coin gauche de l'œil est vers x 1330, y 252 dans l'image du titre : la larme tombe
    // dans le ciel, loin de l'échelle et de l'écriteau.
    public partial class TitleMenu
    {
        private Image _tear;
        private float _tearSince = -1f;
        private const float TearX = 1330f, TearY = 252f, TearFall = 70f, TearCycle = 1.7f;
        /// <summary>Pour l'essai : la larme est à l'écran.</summary>
        public bool DebugTearShown => _tear != null && _tear.enabled && _tear.color.a > 0.05f;

        private void BuildTear(Transform host)
        {
            _tear = Img(host, "emo_goutte", "Larme de l'œil");
            if (_tear.sprite == null) { Destroy(_tear.gameObject); _tear = null; return; }
            _tear.raycastTarget = false;
            _tear.enabled = false;
        }

        private void TickTear()
        {
            if (_tear == null) return;
            bool sad = _current == Page.Title && _sel == TitleWords.Length - 1;
            if (!sad) { _tearSince = -1f; _tear.enabled = false; return; }
            if (_tearSince < 0f) _tearSince = Time.time;
            float t = Time.time - _tearSince - 0.35f; // un souffle avant la première larme
            if (t < 0f) { _tear.enabled = false; return; }
            float u = Mathf.Repeat(t, TearCycle) / TearCycle;
            // elle perle (grossit sur place), puis glisse en accélérant et s'efface
            float grow = Mathf.Clamp01(u / 0.25f), fall = Mathf.Clamp01((u - 0.25f) / 0.75f);
            float s = 0.4f + 0.6f * grow;
            _tear.enabled = true;
            Place(_tear.rectTransform, TearX, TearY + TearFall * fall * fall, 28f * s, 39f * s);
            _tear.color = new Color(1f, 1f, 1f, 1f - Mathf.Clamp01((fall - 0.6f) / 0.4f));
        }
    }
}
