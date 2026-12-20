using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    // La mouche du titre (20 décembre, polir : les bêta-testeurs trouvent le jeu « parfois un peu trop austère »).
    // Quand la souris ne bouge plus depuis 7 s sur la page de titre, une mouche à la plume (Resources/Ui/mouche_a, _b ;
    // Docs/maquette-vfx/mouche.js) arrive de la droite et tourne autour du grand œil, qui la suit au lieu de la souris.
    // La souris bouge ou clique la mouche : elle repart par le haut. Rien ne change d'autre.
    public partial class TitleMenu
    {
        private Image _fly;
        private Sprite _flyA, _flyB;
        private Vector2 _flyPos, _flyLastPointer;
        private float _flyIdleSince, _flyStart = -1f, _flyLeaveAt = -1f;
        private Vector2 _flyLeaveFrom;
        private static readonly Vector2 EyeCenter = new Vector2(1470f, 214f);
        /// <summary>Pour l'essai : la mouche est là (et pas en train de partir) ; forcer son arrivée.</summary>
        public bool DebugFlyHere => _fly != null && _fly.gameObject.activeSelf && _flyLeaveAt < 0f;
        public void DebugCallFly() { _flyIdleSince = Time.time - 60f; }

        private void BuildFly(Transform host)
        {
            _flyA = _art != null ? _art.Ui("mouche_a") : null;
            _flyB = _art != null ? _art.Ui("mouche_b") : null;
            if (_flyA == null || _flyB == null) return;
            _fly = Img(host, "mouche_a", "Mouche");
            _fly.gameObject.SetActive(false);
            _flyIdleSince = Time.time;
        }

        /// <summary>Chaque image, page de titre : fait vivre la mouche ; rend le point que l'œil doit regarder (la mouche, sinon la souris).</summary>
        private Vector2 TickFly(Vector2 pm, bool click)
        {
            if (_fly == null) return pm;
            bool title = _current == Page.Title;
            bool moved = (pm - _flyLastPointer).sqrMagnitude > 9f;
            _flyLastPointer = pm;
            if (moved || !title) _flyIdleSince = Time.time;
            bool here = _fly.gameObject.activeSelf;

            if (!title) { if (here) { _fly.gameObject.SetActive(false); _flyStart = -1f; _flyLeaveAt = -1f; } return pm; }
            if (!here)
            {
                if (Time.time - _flyIdleSince < 7f) return pm;
                _fly.gameObject.SetActive(true);
                _flyStart = Time.time; _flyLeaveAt = -1f;
                _flyPos = new Vector2(2000f, 120f);
            }
            bool hit = click && (pm - _flyPos).sqrMagnitude < 40f * 40f;
            if (_flyLeaveAt < 0f && (moved || hit)) { _flyLeaveAt = Time.time; _flyLeaveFrom = _flyPos; if (hit) Sfx.Varied("survol", 0.35f, 0.15f); }

            Vector2 before = _flyPos;
            if (_flyLeaveAt >= 0f)
            {
                // elle file vers le haut et sort de l'image
                float k = (Time.time - _flyLeaveAt) / 0.8f;
                _flyPos = Vector2.Lerp(_flyLeaveFrom, _flyLeaveFrom + new Vector2(260f, -520f), k * k) + new Vector2(Mathf.Sin(Time.time * 31f) * 6f, 0f);
                if (k >= 1f) { _fly.gameObject.SetActive(false); _flyLeaveAt = -1f; _flyStart = -1f; _flyIdleSince = Time.time; return pm; }
            }
            else
            {
                // un tour d'œil en boucle (deux fréquences : jamais deux fois le même chemin), avec de petits zigzags
                float t = Time.time - _flyStart;
                Vector2 orbit = EyeCenter + new Vector2(Mathf.Cos(t * 1.3f) * 190f + Mathf.Sin(t * 3.1f) * 30f, Mathf.Sin(t * 1.7f) * 120f + Mathf.Cos(t * 2.3f) * 22f);
                orbit += new Vector2(Mathf.Sin(t * 23f) * 4f, Mathf.Cos(t * 19f) * 4f);
                float arrive = Mathf.Clamp01(t / 2f);
                _flyPos = Vector2.Lerp(new Vector2(2000f, 120f), orbit, 1f - (1f - arrive) * (1f - arrive));
            }
            _fly.sprite = Mathf.Repeat(Time.time * 24f, 2f) < 1f ? _flyA : _flyB;
            float vx = _flyPos.x - before.x;
            if (Mathf.Abs(vx) > 0.3f) _fly.rectTransform.localScale = new Vector3(vx >= 0f ? 1f : -1f, 1f, 1f);
            Place(_fly.rectTransform, _flyPos.x, _flyPos.y, 34f, 28f);
            return _flyLeaveAt < 0f ? _flyPos : pm;
        }
    }
}
