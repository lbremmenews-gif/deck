using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    // La carte gagnée file dans le deck (20 décembre, polir : « que le jeu sorte de son aspect beta, amateur ») : quand on prend un
    // souvenir après un combat, une copie de la carte s'envole de sa place vers l'icône du deck en haut à droite, en rapetissant et en
    // tournant, puis l'icône fait un petit bond. L'écran, lui, se redessine tout de suite dessous comme avant.
    public partial class CombatScreen
    {
        private RectTransform _flyLayer;
        public int DebugDeckFlights;
        private float _deckBumpAt = -10f;   // lu par TickTopIcons : l'icône du deck fait un bond quand la carte y entre
        private float DeckBump { get { float k = (Time.unscaledTime - _deckBumpAt) / 0.25f; return k >= 0f && k < 1f ? 1f + 0.22f * Mathf.Sin(k * Mathf.PI) : 1f; } }

        private void FlyToDeck(RectTransform face) => FlyToDeck(face, 0f);

        /// <summary>Les cartes d'un paquet pris (paquets de 3 des premiers combats) filent au deck l'une après l'autre.</summary>
        private void FlyPack(int index)
        {
            if (_phase == null) return;
            string pre = "Paquet " + index + " carte ";
            int k = 0;
            foreach (Transform t in _phase)
                if (t.name.StartsWith(pre)) FlyToDeck((RectTransform)t, 0.09f * k++);
        }

        private void FlyToDeck(RectTransform face, float delay)
        {
            if (face == null || _stage == null || !Application.isPlaying) return;
            if (_flyLayer == null) { _flyLayer = Layer("Vol vers le deck"); }
            _flyLayer.SetAsLastSibling();
            GameObject copy = Instantiate(face.gameObject, _flyLayer, false);
            foreach (Selectable s in copy.GetComponentsInChildren<Selectable>(true)) s.enabled = false;
            foreach (Graphic g in copy.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
            var rt = (RectTransform)copy.transform;
            rt.anchorMin = rt.anchorMax = face.anchorMin; rt.pivot = face.pivot;
            rt.anchoredPosition = face.anchoredPosition; rt.localScale = face.localScale; rt.localEulerAngles = face.localEulerAngles;
            var fly = copy.AddComponent<DeckFlight>();
            fly.Begin(rt, new Vector2(1856f, -30f), delay, 0.12f, () => { Sfx.Play("carte_prise", 0.5f); _deckBumpAt = Time.unscaledTime; });
            DebugDeckFlights++;
        }

        /// <summary>Essai : fait voler le premier souvenir à l'écran (sans le prendre) et des pièces ; rend faux s'il n'y en a pas.</summary>
        public bool DebugFlyFirstReward()
        {
            if (_phase == null) return false;
            foreach (Transform t in _phase)
                if (t.name.StartsWith("Souvenir ")) { FlyToDeck((RectTransform)t); FlyCoins(960f, 500f, 20); return true; }
            // écran des paquets de 3 : le premier paquet s'envole (sans être pris)
            foreach (Transform t in _phase)
                if (t.name.StartsWith("Paquet 0 carte ")) { FlyPack(0); FlyCoins(960f, 500f, 20); return true; }
            return false;
        }
        /// <summary>Essai : ce qui reste dans le calque des vols (0 une fois tout arrivé).</summary>
        public int DebugFlyLeft => _flyLayer != null ? _flyLayer.childCount : 0;

        /// <summary>
        /// Confettis de victoire (20 décembre ; bêta-testeurs : « parfois un peu trop austère ») : des petits bouts de papier aux couleurs
        /// du Tarot (rouge, ocre, bleu, vert) tombent du haut en tournoyant, deux à trois secondes, puis disparaissent. Jamais de blanc.
        /// Une fois par victoire. Coupé pendant les essais « -deck- » sauf « -deck-confettis ».
        /// </summary>
        private void Confetti(bool force = false)
        {
            if (_stage == null || !Application.isPlaying) return;
            if (!force && TestArgs && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-deck-confettis") < 0) return;
            if (_flyLayer == null) { _flyLayer = Layer("Vol vers le deck"); }
            _flyLayer.SetAsLastSibling();
            Color[] cols = { UiKit.Red, UiKit.Ochre, UiKit.Hex(0x2f5596), UiKit.Green, UiKit.Hex(0xe2b13c) };
            for (int i = 0; i < 46; i++)
            {
                RectTransform rt = UiKit.Rect("Confetti", _flyLayer);
                Image im = rt.gameObject.AddComponent<Image>(); im.raycastTarget = false;
                im.color = cols[i % cols.Length];
                rt.gameObject.AddComponent<Confetto>().Begin(rt, i);
            }
            DebugConfetti++;
        }
        public int DebugConfetti;
        /// <summary>Essai : lance les confettis tout de suite, même pendant un essai « -deck- ».</summary>
        public void DebugConfettiNow() => Confetti(true);
        public int DebugConfettiLive { get { int n = 0; if (_flyLayer != null) foreach (Transform t in _flyLayer) if (t.name == "Confetti") n++; return n; } }

        private sealed class Confetto : MonoBehaviour
        {
            private RectTransform _rt; private float _t0, _life, _x, _sway, _spin, _flip, _fall, _delay;
            public void Begin(RectTransform rt, int i)
            {
                _rt = rt; _t0 = Time.unscaledTime;
                _delay = Random.Range(0f, 0.5f);
                _life = Random.Range(2.2f, 3.2f);
                _x = Random.Range(120f, 1800f); _sway = Random.Range(18f, 46f) * (Random.value < 0.5f ? -1f : 1f);
                _spin = Random.Range(-260f, 260f); _flip = Random.Range(5f, 11f); _fall = Random.Range(380f, 520f);
                float w = Random.Range(9f, 14f), h = Random.Range(14f, 22f);
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(w, h); rt.anchoredPosition = new Vector2(_x, 40f);
            }
            private void Update()
            {
                if (_rt == null) { Destroy(gameObject); return; }
                float k = Time.unscaledTime - _t0 - _delay;
                if (k < 0f) return;
                if (k > _life) { Destroy(gameObject); return; }
                float y = -40f - k * _fall;
                _rt.anchoredPosition = new Vector2(_x + Mathf.Sin(k * 2.2f + _x) * _sway, y);
                _rt.localEulerAngles = new Vector3(0f, 0f, k * _spin);
                _rt.localScale = new Vector3(1f, Mathf.Cos(k * _flip), 1f);   // le papier se retourne en tombant
                var g = GetComponent<Image>();
                if (g != null) { Color c = g.color; c.a = k > _life - 0.5f ? Mathf.Clamp01((_life - k) / 0.5f) : 1f; g.color = c; }
            }
        }

        private float _goldBumpAt = -10f;   // lu par TickTopIcons : le compteur de pièces fait un bond à chaque pièce qui arrive
        private float GoldBump { get { float k = (Time.unscaledTime - _goldBumpAt) / 0.18f; return k >= 0f && k < 1f ? 1f + 0.18f * Mathf.Sin(k * Mathf.PI) : 1f; } }
        public int DebugCoinFlights;

        /// <summary>Des pièces s'envolent de (x, y) vers le compteur de pièces de la barre du haut, l'une après l'autre (au plus 8).</summary>
        private void FlyCoins(float x, float y, int gold)
        {
            if (_stage == null || !Application.isPlaying || _art == null || gold <= 0) return;
            Sprite coin = _art.Ui("pastille_compte");
            if (coin == null) return;
            if (_flyLayer == null) { _flyLayer = Layer("Vol vers le deck"); }
            _flyLayer.SetAsLastSibling();
            int n = Mathf.Clamp(gold / 5, 3, 8);
            for (int i = 0; i < n; i++)
            {
                RectTransform rt = UiKit.Rect("Pièce volante", _flyLayer);
                Image im = rt.gameObject.AddComponent<Image>(); im.sprite = coin; im.color = new Color(0f, 0f, 0f, 0f); im.raycastTarget = false;
                Place(rt, x + (i % 3 - 1) * 10f, y + (i % 2) * 6f, 30, 30);
                Color c = TopGold;
                DeckFlight f = rt.gameObject.AddComponent<DeckFlight>();
                f.Begin(rt, new Vector2(262f, -32f), 0.25f + i * 0.07f, 0.8f, () => { Sfx.Varied("manchot_piece", 0.3f, 0.1f); _goldBumpAt = Time.unscaledTime; }, c);
            }
            DebugCoinFlights++;
        }

        private sealed class DeckFlight : MonoBehaviour
        {
            private RectTransform _rt;
            private System.Action _arrive;
            private Vector2 _from, _to, _mid;
            private float _s0, _t0, _end;
            private Color? _show;
            private const float Fly = 0.55f;

            /// <summary>Vol en arc de la place de rt vers to (repères de la toile), après delay secondes ; la taille finit à end fois celle du
            /// départ ; arrive est appelé à l'arrivée. show : la couleur à donner à l'image au départ (une pièce reste invisible avant).</summary>
            public void Begin(RectTransform rt, Vector2 to, float delay, float end, System.Action arrive, Color? show = null)
            {
                _rt = rt; _arrive = arrive; _from = rt.anchoredPosition; _to = to; _s0 = rt.localScale.x; _t0 = Time.unscaledTime + delay; _end = end; _show = show;
                _mid = Vector2.Lerp(_from, _to, 0.45f) + new Vector2(0f, 140f);   // un arc qui monte avant de plonger
            }

            private void Update()
            {
                float t = Time.unscaledTime - _t0;
                if (t < 0f) return;
                if (_show.HasValue) { Graphic g0 = _rt.GetComponent<Graphic>(); if (g0 != null) g0.color = _show.Value; _show = null; }
                if (t < Fly)
                {
                    float q = t / Fly, e = q * q * (3f - 2f * q);
                    Vector2 a = Vector2.Lerp(_from, _mid, e), b = Vector2.Lerp(_mid, _to, e);
                    _rt.anchoredPosition = Vector2.Lerp(a, b, e);
                    float s = Mathf.Lerp(_s0, _s0 * _end, e * e);
                    _rt.localScale = new Vector3(s, s, 1f);
                    _rt.localEulerAngles = new Vector3(0f, 0f, -18f * e);
                    return;
                }
                _arrive?.Invoke();
                Destroy(gameObject);
            }
        }
    }
}
