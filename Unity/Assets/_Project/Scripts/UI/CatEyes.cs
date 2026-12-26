using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Les yeux vivants d'une carte en chat (« La Boîte de Schrödinger », Docs/CHATS.md) : ils suivent la souris, s'arrondissent quand elle approche, clignent
    /// chacun à son heure, et se ferment de contentement quand on s'attarde sur la carte (un clignement lent : un chat qui vous aime bien, et il ronronne).
    /// Le dessin de la carte (Resources/CardChats/(id)) est complet sans eux : cette pièce peint seulement l'iris et la pupille par-dessus les siens.
    /// Où sont les yeux : Resources/CardChats/yeux.txt, écrit par Docs/maquette-vfx/chatsexport.js. Une ligne par carte, dans le repère du dessin
    /// (324 × 224, y vers le bas) : (id) TAB (œil);(œil)…, un œil = x y rayon iris poil trait pupille tête [x1 y1 x2 y2 épaisseur du sourcil].
    /// </summary>
    public sealed class CatEyes : MaskableGraphic
    {
        private struct Eye
        {
            public Vector2 at, browFrom, browTo;
            public float r, wide, brow;      // wide : la taille de la pupille ronde (1 : celle du modèle), 0 : une fente
            public Color32 iris, fur, line;
            public int head;
        }

        private const float ArtW = 324f, ArtH = 224f;
        private const float Reach = 90f;     // à cette distance de la tête (repère du dessin), le regard est déjà tout au bout de l'œil
        private const float Near = 120f;     // plus près que ça, la pupille s'arrondit : il a vu une proie

        /// <summary>La souris, dans le monde (posée à chaque image par l'écran). Sans souris, les chats regardent où ils veulent.</summary>
        public static Vector3 Pointer;
        public static bool HasPointer;
        /// <summary>Depuis quand la souris n'a pas bougé : au bout de quelques secondes, les chats s'ennuient et regardent ailleurs.</summary>
        public static float PointerStill;

        /// <summary>La carte levée de ma main (null : aucune). Elle reste levée quand la souris est encore sur sa place au repos, plus bas qu'elle : c'est donc la main qui dit qui l'on caresse.</summary>
        public static RawImage Held;

        /// <summary>Pour l'essai : le dernier regard calculé (-1 à 1 sur chaque axe), les clignements, les chats contents, les ronrons.</summary>
        public static Vector2 DebugLook;
        public static int DebugBlinks, DebugPets, DebugPurrs;

        private static Dictionary<string, Eye[]> _table;
        private static CatEyes _touched, _nearest;   // la carte que la souris touche, à l'image d'avant et à celle-ci (la plus proche, s'il y en a deux)
        private static float _nearestAt, _purrAt = -100f;
        private static int _frame = -1;

        private Eye[] _eyes;
        private Vector2[] _look, _drawnLook;
        private float[] _lid, _drawnLid, _open, _drawnOpen;
        private bool _placed;
        private float _petSince = -1f;
        private bool _content;
        private int _seed;
        /// <summary>Où la souris « touche » cette carte, dans le repère du dessin (la carte entière en main, le dessin seul ailleurs).</summary>
        private Rect _zone;

        // ------------------------------------------------------------------ poser, changer, retirer

        /// <summary>
        /// Pose les yeux de la carte « id » sur son dessin (null : ce n'est plus un chat, les retire). face : le dessin est sur une carte entière.
        /// Un chat qui dort ou qui tourne le dos n'a pas d'yeux à peindre, mais il ronronne comme les autres.
        /// </summary>
        public static void On(RawImage art, string id, bool face)
        {
            if (art == null) return;
            Transform had = art.transform.Find(Name);
            if (string.IsNullOrEmpty(id)) { if (had != null) had.gameObject.SetActive(false); return; }
            CatEyes me;
            if (had != null) { had.gameObject.SetActive(true); me = had.GetComponent<CatEyes>(); }
            else
            {
                RectTransform rt = UiKit.Rect(Name, art.transform);
                UiKit.Stretch(rt);
                rt.SetAsFirstSibling();   // sous l'ancien dessin qui se dissout, s'il y en a un
                me = rt.gameObject.AddComponent<CatEyes>();
                me.raycastTarget = false;
            }
            me._zone = face ? new Rect(-30f, -80f, 384f, 600f) : new Rect(0f, 0f, ArtW, ArtH);
            me.Set(id, Of(id));
        }

        public const string Name = "Yeux de chat";

        private void Set(string id, Eye[] eyes)
        {
            _eyes = eyes; _placed = false;
            _seed = 17; foreach (char c in id) _seed = unchecked(_seed * 31 + c);
            _look = new Vector2[eyes.Length]; _drawnLook = new Vector2[eyes.Length];
            _lid = new float[eyes.Length]; _drawnLid = new float[eyes.Length];
            _open = new float[eyes.Length]; _drawnOpen = new float[eyes.Length];
            SetVerticesDirty();
        }

        private static readonly Eye[] Shut = new Eye[0];

        /// <summary>Les yeux ouverts d'une carte (aucun : il dort, il est de dos…).</summary>
        private static Eye[] Of(string id)
        {
            if (_table == null) Read();
            return _table.TryGetValue(id, out Eye[] e) ? e : Shut;
        }

        /// <summary>Pour l'essai : combien de cartes ont des yeux vivants.</summary>
        public static int DebugCount { get { if (_table == null) Read(); return _table.Count; } }

        private static void Read()
        {
            _table = new Dictionary<string, Eye[]>();
            var file = Resources.Load<TextAsset>("CardChats/yeux");
            if (file == null) return;
            foreach (string raw in file.text.Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                int tab = line.IndexOf('\t');
                if (tab <= 0) continue;
                string[] all = line.Substring(tab + 1).Split(';');
                var eyes = new Eye[all.Length];
                for (int i = 0; i < all.Length; i++)
                {
                    string[] f = all[i].Split(' ');
                    float N(int k) => float.Parse(f[k], NumberStyles.Float, CultureInfo.InvariantCulture);
                    eyes[i] = new Eye { at = new Vector2(N(0), N(1)), r = N(2), iris = Hex(f[3]), fur = Hex(f[4]), line = Hex(f[5]), wide = N(6), head = (int)N(7) };
                    if (f.Length >= 13) { eyes[i].browFrom = new Vector2(N(8), N(9)); eyes[i].browTo = new Vector2(N(10), N(11)); eyes[i].brow = N(12); }
                }
                _table[line.Substring(0, tab)] = eyes;
            }
        }

        private static Color32 Hex(string s) => UiKit.Hex(int.Parse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture));

        // ------------------------------------------------------------------ la vie : le regard, les paupières

        private void LateUpdate()
        {
            if (_eyes == null) return;
            float now = Juice.Now, dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            Rect box = rectTransform.rect;
            float scale = box.width / ArtW;
            if (scale <= 0f) return;
            Vector3 local = rectTransform.InverseTransformPoint(Pointer);
            Vector2 mouse = new Vector2((local.x - box.xMin) / scale, (box.yMax - local.y) / scale);
            bool bored = !HasPointer || PointerStill > 6f;
            float closed = Petted(mouse, now);

            bool moved = !_placed;
            for (int i = 0; i < _eyes.Length; i++)
            {
                if (i > 0 && _eyes[i].head == _eyes[i - 1].head) { _look[i] = _look[i - 1]; _lid[i] = _lid[i - 1]; _open[i] = _open[i - 1]; }   // les deux yeux d'une tête vont ensemble
                else
                {
                    Vector2 middle = Middle(i), to = mouse - middle;
                    float far = to.magnitude, open = 0f;
                    Vector2 want = far < 0.01f ? Vector2.zero : to / Mathf.Max(far, Reach);
                    if (bored) want = Wander(_eyes[i].head, now); else open = 1f - Mathf.Clamp01((far - 30f) / Near);
                    _look[i] = _placed ? Vector2.Lerp(_look[i], want, 1f - Mathf.Exp(-14f * dt)) : want;   // une carte refaite ne recommence pas son regard
                    _open[i] = _placed ? Mathf.MoveTowards(_open[i], open, dt * 5f) : open;
                    float blink = Blink(_eyes[i].head, now);
                    if (blink > 0.9f && _lid[i] <= 0.9f) DebugBlinks++;
                    _lid[i] = Mathf.Max(blink, closed);
                    if (!bored) DebugLook = _look[i];
                }
                if ((_look[i] - _drawnLook[i]).sqrMagnitude > 0.0002f || Mathf.Abs(_lid[i] - _drawnLid[i]) > 0.01f || Mathf.Abs(_open[i] - _drawnOpen[i]) > 0.02f) moved = true;
            }
            _placed = true;
            if (moved) SetVerticesDirty();
        }

        private Vector2 Middle(int i) => i + 1 < _eyes.Length && _eyes[i + 1].head == _eyes[i].head ? (_eyes[i].at + _eyes[i + 1].at) * 0.5f : _eyes[i].at;

        /// <summary>La souris est restée sur cette carte : l'œil se ferme lentement, reste clos un moment, se rouvre. Rend la paupière (0 ouverte, 1 close).</summary>
        private float Petted(Vector2 mouse, float now)
        {
            if (_frame != Time.frameCount) { _frame = Time.frameCount; _touched = _nearest; _nearest = null; }
            if (Held != null ? transform.parent == Held.transform : HasPointer && _zone.Contains(mouse))
            {
                float d = Held != null ? 0f : (mouse - _zone.center).sqrMagnitude;
                if (_nearest == null || d < _nearestAt) { _nearest = this; _nearestAt = d; }
            }
            if (_touched != this) { _petSince = -1f; _content = false; return 0f; }
            if (_petSince < 0f) _petSince = now;
            float t = now - _petSince - 1.3f;
            if (t < 0f) return 0f;
            if (!_content) { _content = true; DebugPets++; }
            if (now - _purrAt > 20f) { _purrAt = now; DebugPurrs++; Sfx.Play("mini_passager_ronron", 0.32f); }
            t %= 6.5f;
            return Mathf.Clamp01(t < 1.6f ? t / 0.4f : 1f - (t - 1.6f) / 0.35f);
        }

        // Un hasard qui ne dépend que de la carte, de la tête et de l'heure : une carte refaite en plein combat (un texte change) continue où elle en était.
        private float Dice(int head, int turn, int what) => Dice(_seed, head, turn, what);

        /// <summary>Le même tirage pour les oreilles (CatEars.cs) : de 0 à 1.</summary>
        internal static float Dice(int seed, int head, int turn, int what)
        {
            uint h = unchecked((uint)(seed * 73856093) ^ (uint)(head * 19349663) ^ (uint)(turn * 83492791) ^ (uint)(what * 2654435));
            h ^= h >> 13; h = unchecked(h * 0x5bd1e995u); h ^= h >> 15;
            return (h & 0xffff) / 65536f;
        }

        /// <summary>Un clignement toutes les trois à six secondes, un sur quatre redoublé.</summary>
        private float Blink(int head, float now)
        {
            float every = 3.2f + 2.6f * Dice(head, 0, 1), t = now + every * Dice(head, 0, 2);
            int turn = Mathf.FloorToInt(t / every);
            t -= turn * every + (every - 0.6f) * Dice(head, turn, 3);
            float Lid(float s) => s < 0f ? 0f : Mathf.Clamp01(Mathf.Min(s / 0.05f, (0.17f - s) / 0.06f));
            return Mathf.Max(Lid(t), Dice(head, turn, 4) < 0.25f ? Lid(t - 0.24f) : 0f);
        }

        /// <summary>Personne à regarder : il fixe un point, puis un autre (parfois droit devant lui).</summary>
        private Vector2 Wander(int head, float now)
        {
            float every = 1.3f + 1.4f * Dice(head, 0, 5);
            int turn = Mathf.FloorToInt(now / every + 10f * Dice(head, 0, 6));
            if (Dice(head, turn, 7) < 0.3f) return Vector2.zero;
            float a = Dice(head, turn, 8) * Mathf.PI * 2f;
            return new Vector2(Mathf.Cos(a), 0.6f * Mathf.Sin(a)) * 0.85f;
        }

        // ------------------------------------------------------------------ le dessin

        private float _left, _top, _k, _soft;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_eyes == null) return;
            Rect box = rectTransform.rect; _left = box.xMin; _top = box.yMax; _k = box.width / ArtW;
            // le bord fond sur un peu moins d'un point de l'écran, quelle que soit la taille de la carte
            Canvas c = canvas; float shown = c != null ? Mathf.Abs(transform.lossyScale.x / Mathf.Max(0.0001f, c.transform.lossyScale.x)) * _k : _k;
            _soft = Mathf.Clamp(0.5f / Mathf.Max(shown, 0.05f), 0.3f, 1.4f);
            for (int i = 0; i < _eyes.Length; i++)
            {
                Eye e = _eyes[i];
                _drawnLook[i] = _look[i]; _drawnLid[i] = _lid[i]; _drawnOpen[i] = _open[i];
                float rad = e.r * 1.157f;   // le rayon de l'œil avec la moitié de son contour (12,5 pour 10,8 dans le modèle)
                Disc(vh, e.at, e.r, e.r, e.iris, e.at, e.r + 1f);
                if (_lid[i] < 0.97f)
                {
                    bool slit = e.wide <= 0f;
                    float px = slit ? rad * Mathf.Lerp(0.2f, 0.42f, _open[i]) : Mathf.Min(rad * 0.56f * e.wide * Mathf.Lerp(1f, 1.22f, _open[i]), rad * 0.74f), py = slit ? rad * 0.74f : px * 1.06f;
                    if (!slit) { px *= 0.92f; py *= 0.92f; }
                    // la pupille va jusqu'au bord de l'œil et s'y écrase un peu : le regard en coin d'un dessin animé, il se lit même en tout petit
                    Vector2 room = new Vector2(Mathf.Max(0f, e.r * 0.98f - px * 0.72f), Mathf.Max(0f, e.r * 0.98f - py * (slit ? 0.92f : 0.72f)));
                    Vector2 p = e.at + new Vector2(_look[i].x * room.x, _look[i].y * room.y);
                    Disc(vh, p, px, py, UiKit.Ink, e.at, e.r - 0.1f);
                    float glint = rad * 0.17f;
                    Vector2 g = p + new Vector2(-rad * 0.2f, -rad * 0.24f);
                    Disc(vh, g, glint, glint, UiKit.Cream, e.at, e.r - 0.1f);
                }
                if (_lid[i] > 0.01f) Lid(vh, e, _lid[i]);
                if (e.brow > 0f) Line(vh, e.browFrom, e.browTo, e.brow, e.line);
            }
        }

        private void Put(VertexHelper vh, Vector2 p, Color32 ink, float alpha)
        {
            Color c = ink; c *= color; c.a *= alpha;
            vh.AddVert(new Vector3(_left + p.x * _k, _top - p.y * _k, 0f), c, new Vector2(0.5f, 0.5f));
        }

        /// <summary>Un disque au bord fondu ; ce qui sortirait de l'œil (centre in, rayon most) est ramené sur son bord.</summary>
        private void Disc(VertexHelper vh, Vector2 at, float rx, float ry, Color32 ink, Vector2 inside, float most)
        {
            int n = Mathf.Clamp(Mathf.CeilToInt(8f + Mathf.Max(rx, ry) * 1.2f), 10, 30), c = vh.currentVertCount;
            Put(vh, at, ink, 1f);
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n; Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Put(vh, Keep(at + new Vector2(d.x * Mathf.Max(0f, rx - _soft), d.y * Mathf.Max(0f, ry - _soft)), inside, most), ink, 1f);
                Put(vh, Keep(at + new Vector2(d.x * (rx + _soft), d.y * (ry + _soft)), inside, most), ink, 0f);
            }
            for (int i = 0; i < n; i++)
            {
                int v = c + 1 + i * 2, w = c + 1 + (i + 1) % n * 2;
                vh.AddTriangle(c, v, w); vh.AddTriangle(v, v + 1, w + 1); vh.AddTriangle(v, w + 1, w);
            }
        }

        private static Vector2 Keep(Vector2 p, Vector2 at, float most)
        {
            Vector2 d = p - at; float m = d.magnitude;
            return m <= most ? p : at + d * (most / m);
        }

        /// <summary>La paupière, de la couleur du poil : elle descend du haut de l'œil ; close, elle le couvre et il reste un trait, comme sur un chat endormi.</summary>
        private void Lid(VertexHelper vh, Eye e, float shut)
        {
            const int n = 12;
            bool all = shut > 0.97f;
            float r = e.r, edge = Mathf.Lerp(-r, r * 0.34f, shut);
            if (all) Disc(vh, e.at, r, r, e.fur, e.at, r + 1f);
            else
            {
                int c = vh.currentVertCount;
                for (int i = 0; i <= n; i++)
                {
                    float x = Mathf.Lerp(-r, r, i / (float)n), half = Mathf.Sqrt(Mathf.Max(0f, r * r - x * x));
                    float low = Mathf.Clamp(edge + Dip(x / r) * r * 0.3f * shut, -half, half);
                    Put(vh, e.at + new Vector2(x, -half), e.fur, 1f); Put(vh, e.at + new Vector2(x, low), e.fur, 1f);
                }
                for (int i = 0; i < n; i++) { int v = c + i * 2; vh.AddTriangle(v, v + 1, v + 3); vh.AddTriangle(v, v + 3, v + 2); }
            }
            // le bord de la paupière, à l'encre (clair sur un chat noir quand l'œil est clos)
            Color32 ink = all ? e.line : UiKit.Ink;
            float w = Mathf.Max(1.2f, r * 0.24f), span = all ? 0.72f : 0.94f;
            Vector2 before = default;
            for (int i = 0; i <= 8; i++)
            {
                float u = Mathf.Lerp(-span, span, i / 8f), half = Mathf.Sqrt(Mathf.Max(0f, 1f - u * u)) * r;
                Vector2 p = e.at + new Vector2(u * r, Mathf.Clamp(edge + Dip(u) * r * 0.3f * shut, -half, half));
                if (i > 0) Line(vh, before, p, w, ink);
                before = p;
            }
        }

        private static float Dip(float u) => 1f - u * u;   // le creux du trait, au milieu

        /// <summary>Un trait rond aux deux bouts.</summary>
        private void Line(VertexHelper vh, Vector2 a, Vector2 b, float width, Color32 ink)
        {
            Vector2 d = b - a; float m = d.magnitude;
            d = m < 0.001f ? Vector2.right : d / m;
            Vector2 s = new Vector2(-d.y, d.x); float h = width * 0.5f; int v = vh.currentVertCount;
            Put(vh, a - s * (h + _soft), ink, 0f); Put(vh, a - s * (h - _soft * 0.5f), ink, 1f); Put(vh, a + s * (h - _soft * 0.5f), ink, 1f); Put(vh, a + s * (h + _soft), ink, 0f);
            Put(vh, b - s * (h + _soft), ink, 0f); Put(vh, b - s * (h - _soft * 0.5f), ink, 1f); Put(vh, b + s * (h - _soft * 0.5f), ink, 1f); Put(vh, b + s * (h + _soft), ink, 0f);
            for (int i = 0; i < 3; i++) { vh.AddTriangle(v + i, v + i + 1, v + i + 5); vh.AddTriangle(v + i, v + i + 5, v + i + 4); }
            Disc(vh, a, h, h, ink, a, width); Disc(vh, b, h, h, ink, b, width);
        }
    }
}
