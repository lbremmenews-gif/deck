using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// La vie d'un fond de combat peint (CombatScreen.Backdrop.cs) : quelques grains qui passent dans la lumière du lieu.
    /// Du pollen sur les blés, des étoiles qui clignent au Firmament, des éclats sur la Mer de Verre, de la poussière d'or à la Douane,
    /// des pelures de gomme à Salem, des braises à la Révélation. Tout reste derrière les cartes, petit et pâle : rien n'y gêne la lecture.
    /// La place de chaque grain ne dépend que de l'heure : aucune mémoire, aucun hasard à tirer.
    /// </summary>
    public sealed class BackdropLife : MonoBehaviour
    {
        /// <summary>0 : grains qui dérivent ; 1 : éclats qui clignent sur place.</summary>
        public int mode;
        public Color tint = Color.white;
        public Vector2 drift = new Vector2(18f, -4f);
        public Rect zone = new Rect(0f, 120f, 1920f, 560f); // en pixels de la scène, y vers le bas
        public float size = 5f, alpha = 0.4f, flat = 1f;
        private Image[] _dots;

        public int Count => _dots != null ? _dots.Length : 0;

        public static BackdropLife Make(Transform parent, Sprite grain, Sprite glint, string key)
        {
            if (grain == null && glint == null) return null;
            var go = new GameObject("Vie du fond", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var life = go.AddComponent<BackdropLife>();
            int n = 14;
            Sprite s = grain != null ? grain : glint;
            char place = key.Length > 2 && key[0] == 'c' && key[1] == 'h' ? key[2] : ' ';
            if (place == '1') { life.tint = new Color(1f, 0.93f, 0.6f); life.drift = new Vector2(22f, -3f); life.zone = new Rect(0f, 360f, 1920f, 340f); life.alpha = 0.5f; }
            else if (place == '2') { life.mode = 1; n = 16; s = glint != null ? glint : grain; life.tint = new Color(1f, 0.98f, 0.9f); life.zone = new Rect(0f, 130f, 1920f, 400f); life.size = 20f; life.alpha = 0.8f; }
            else if (place == '3') { life.tint = new Color(1f, 1f, 0.92f); life.drift = new Vector2(-9f, 7f); life.zone = new Rect(0f, 110f, 1920f, 590f); life.alpha = 0.55f; }
            else if (place == '4') { life.mode = 1; n = 16; s = glint != null ? glint : grain; life.tint = Color.white; life.zone = new Rect(0f, 420f, 1920f, 270f); life.size = 26f; life.flat = 0.3f; life.alpha = 0.75f; }
            else if (place == '5') { life.tint = new Color(1f, 0.9f, 0.55f); life.drift = new Vector2(5f, -9f); life.zone = new Rect(0f, 100f, 1920f, 540f); life.alpha = 0.5f; }
            else if (key == "revelation") { life.tint = new Color(1f, 0.5f, 0.25f); life.drift = new Vector2(8f, -26f); life.zone = new Rect(0f, 100f, 1920f, 600f); life.size = 6f; life.alpha = 0.7f; n = 18; }
            else { n = 10; life.tint = new Color(0.3f, 0.28f, 0.33f); life.drift = new Vector2(4f, -7f); life.zone = new Rect(0f, 100f, 1920f, 600f); life.alpha = 0.22f; }
            life._dots = new Image[n];
            for (int i = 0; i < n; i++)
            {
                var d = new GameObject("Grain", typeof(RectTransform), typeof(Image));
                d.transform.SetParent(go.transform, false);
                var img = d.GetComponent<Image>();
                img.sprite = s; img.raycastTarget = false;
                var r = (RectTransform)d.transform;
                r.anchorMin = r.anchorMax = new Vector2(0f, 1f); r.pivot = new Vector2(0.5f, 0.5f);
                life._dots[i] = img;
            }
            life.Pose(Time.realtimeSinceStartup);
            return life;
        }

        private static float Frac(float x) => x - Mathf.Floor(x);

        private void Update() => Pose(Time.realtimeSinceStartup);

        private void Pose(float now)
        {
            if (_dots == null) return;
            for (int i = 0; i < _dots.Length; i++)
            {
                Image d = _dots[i];
                if (d == null) continue;
                float a = Frac(Mathf.Sin(i * 12.9898f + 1.3f) * 43758.5f), b = Frac(Mathf.Sin(i * 78.233f + 2.1f) * 24634.6f), c = Frac(Mathf.Sin(i * 39.425f + 0.7f) * 12543.1f);
                float ph = a * 6.283f, x, y, s, al;
                if (mode == 1)
                {
                    // un éclat reste à sa place et cligne ; à chaque battement il se déplace à peine, comme un reflet
                    float beat = 0.35f + 0.5f * c, t = now * beat + ph;
                    float k = Mathf.Max(0f, Mathf.Sin(t));
                    float hop = Mathf.Floor(t / 6.283f);
                    x = zone.x + Frac(a + hop * 0.37f) * zone.width;
                    y = zone.y + Frac(b + hop * 0.61f) * zone.height;
                    s = size * (0.6f + 0.6f * c);
                    al = alpha * k * k * k;
                }
                else
                {
                    x = zone.x + Mathf.Repeat(a * zone.width + drift.x * (0.6f + 0.8f * b) * now + 22f * Mathf.Sin(now * 0.4f + ph), zone.width);
                    y = zone.y + Mathf.Repeat(b * zone.height + drift.y * (0.6f + 0.8f * c) * now + 12f * Mathf.Sin(now * 0.6f + ph * 2f), zone.height);
                    s = size * (0.6f + 0.8f * c);
                    // le grain s'efface près des bords de sa zone : il n'apparaît ni ne disparaît d'un coup
                    float edge = Mathf.Min(Mathf.Min(x - zone.x, zone.xMax - x) / 60f, Mathf.Min(y - zone.y, zone.yMax - y) / 40f);
                    al = alpha * Mathf.Clamp01(edge) * (0.45f + 0.55f * (0.5f + 0.5f * Mathf.Sin(now * 0.9f + ph * 3f)));
                }
                if (x < 540f && y < 300f) al = 0f; // jamais sur la feuille des autres joueurs
                var r = d.rectTransform;
                r.anchoredPosition = new Vector2(x, -y);
                r.sizeDelta = new Vector2(s, s * flat);
                d.color = new Color(tint.r, tint.g, tint.b, al);
            }
        }
    }
}
