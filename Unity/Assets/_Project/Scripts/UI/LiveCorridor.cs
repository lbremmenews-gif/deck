using System;
using System.Collections.Generic;
using UnityEngine;

namespace Deck.UI
{
    /// <summary>
    /// Des éventails de triangles avec leur image, posés à plat : LiveCorridor les remplit, LiveSheet les dessine. Repère : depuis le coin haut gauche de la
    /// feuille, y vers le bas ; u, v : la place dans l'image, v vers le haut.
    /// </summary>
    public sealed class LiveMesh
    {
        public struct Dot { public float x, y, u, v; public Color32 ink; }

        public readonly List<Dot> Dots = new List<Dot>();
        /// <summary>Où commence chaque éventail : son milieu, puis ses bords, dans l'ordre.</summary>
        public readonly List<int> Fans = new List<int>();

        public void Clear() { Dots.Clear(); Fans.Clear(); }
        public void Open() => Fans.Add(Dots.Count);
        public void Add(float x, float y, float u, float v, Color32 ink) => Dots.Add(new Dot { x = x, y = y, u = u, v = v, ink = ink });
        public int End(int fan) => fan + 1 < Fans.Count ? Fans[fan + 1] : Dots.Count;

        /// <summary>Une image droite, ou tournée autour de son milieu (en radians, dans le sens de la montre).</summary>
        public void Quad(float cx, float cy, float w, float h, float turn, Rect uv, Color32 ink)
        {
            float c = (float)Math.Cos(turn), s = (float)Math.Sin(turn), a = w * 0.5f, b = h * 0.5f; Open(); Add(cx, cy, uv.x + uv.width * 0.5f, uv.y + uv.height * 0.5f, ink);
            Add(cx - a * c + b * s, cy - a * s - b * c, uv.x, uv.y + uv.height, ink); Add(cx + a * c + b * s, cy + a * s - b * c, uv.x + uv.width, uv.y + uv.height, ink);
            Add(cx + a * c - b * s, cy + a * s + b * c, uv.x + uv.width, uv.y, ink); Add(cx - a * c - b * s, cy - a * s + b * c, uv.x, uv.y, ink);
        }
    }

    /// <summary>
    /// Les couloirs de Pas Très Brillant, en vraie perspective, avec les triangles plats de l'interface. L'interface ne sait pas étirer une image « de loin en
    /// près » : chaque mur et chaque sol est donc coupé en petits carreaux, assez petits pour que l'écart reste d'environ un point.
    /// Même calcul que Docs/maquette-vfx/tricycle3d.js (le film) : si l'un change, l'autre aussi.
    /// Le repère d'un couloir : x en travers (-1 à 1), z dans sa longueur ; z = 0 au milieu du carrefour d'où il part, z = Len au milieu du carrefour où il arrive.
    /// Rien d'Unity ici, à part les couleurs : ce fichier se laisse essayer tout seul.
    /// </summary>
    public sealed class LiveCorridor
    {
        public const float F = 960f, Eye = 0.62f, High = 2.3f, Margin = 1020f;
        /// <summary>Les images des murs : à gauche, à droite, au fond, au fond du couloir d'avant, l'ascenseur ; et leur largeur, en mètres.</summary>
        public const int LeftWall = 0, RightWall = 1, EndWall = 2, OldWall = 3, Lift = 4;
        public static readonly float[] Wide = { 4f, 4f, 2f, 2f, 2f };
        private static readonly Color32 BrassInk = new Color32(216, 164, 55, 255);

        // ---- où est l'œil, et ce qui l'entoure
        public float X, Z, Turn, Horizon = 430f;        // Turn : où on regarde, en radians ; 0 droit devant, dans le sens de la montre
        public float Len = 17f, Old = 17f, Lamp;        // la longueur de ce couloir et de celui d'avant ; la lampe, de 0 à 1
        public int From;                                // de quel côté est le couloir d'où on vient (-1, 1) ; 0 : on part de l'ascenseur
        public bool Last, Wax;                          // le dernier couloir ; celui-ci est ciré
        public float Fade = 1f;                         // la clarté devient une transparence, à cette puissance : 1 dans le film ; plus si l'écran mélange les couleurs en lumière vraie (Unity)
        public readonly Color32[] Tint = { new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255) };   // les murs : avant, ici, après

        private struct Wall { public bool across; public float at, a, b, u0, s, qa, qb; public int pic, room; }
        private struct Span { public float from, to; public int wall; }   // wall -1 : rien, le noir du bout

        private readonly Wall[] _wall = new Wall[16]; private int _walls;
        private readonly List<Span> _spans = new List<Span>();
        private float _cos = 1f, _sin;
        private float[] _a = new float[64], _b = new float[64], _c = new float[64], _d = new float[64];

        private void Build(bool across, float at, float a, float b, int pic, float u0, float s, int room)
        {
            // l'inverse de la profondeur, le long de l'écran : une droite (qa + qb * X)
            float k = 1f / (at - (across ? Z : X)); _wall[_walls++] = new Wall { across = across, at = at, a = a, b = b, pic = pic, u0 = u0, s = s, room = room, qa = (across ? _cos : _sin) * k, qb = (across ? -_sin : _cos) / F * k };
        }

        /// <summary>Le premier mur que rencontre cette colonne de l'écran (X, depuis le milieu) ; -1 : aucun.</summary>
        private int Hit(float x)
        {
            float dx = _cos * x / F + _sin, dz = _cos - _sin * x / F, best = 0f; int hit = -1;
            for (int i = 0; i < _walls; i++)
            {
                Wall w = _wall[i]; float q = w.qa + w.qb * x; if (q <= best || q > 50f) continue; float p = w.across ? X + dx / q : Z + dz / q; if (p < w.a || p > w.b) continue; best = q; hit = i;
            }
            return hit;
        }

        /// <summary>À appeler quand l'œil a bougé : quels murs on voit, et de quelle colonne à quelle colonne.</summary>
        public void Look()
        {
            _cos = (float)Math.Cos(Turn); _sin = (float)Math.Sin(Turn); _walls = 0; float g = From, start = From != 0 ? 1f : -1f, stop = Last ? Len + 1f : Len - 1f;
            Build(false, -1f, start, stop, LeftWall, 0f, 1f, 0); Build(false, 1f, start, stop, RightWall, 0f, -1f, 0); Build(true, Len + 1f, -1f, 1f, EndWall, 1f, 1f, 0);
            if (!Last)
            {
                Build(true, Len - 1f, 1f, Len + 30f, RightWall, 0f, -1f, 1); Build(true, Len + 1f, 1f, Len + 30f, LeftWall, 0f, 1f, 1);
                Build(true, Len - 1f, -Len - 30f, -1f, LeftWall, 0f, -1f, 1); Build(true, Len + 1f, -Len - 30f, -1f, RightWall, 0f, 1f, 1);
            }
            if (From == 0) Build(true, -1f, -1f, 1f, Lift, 1f, -1f, 0);
            else
            {
                Build(false, -g, -1f, 1f, OldWall, 1f, g, -1); float a = g > 0f ? 1f : 1f - Old, b = g > 0f ? Old - 1f : -1f; Build(true, -g, a, b, LeftWall, Old, -g, -1); Build(true, g, a, b, RightWall, -Old, g, -1);
                Build(false, g, -Old - 30f, -1f, g > 0f ? LeftWall : RightWall, 0f, g > 0f ? -1f : 1f, 0); Build(false, -g, -Old - 30f, -1f, g > 0f ? RightWall : LeftWall, 0f, g > 0f ? 1f : -1f, 0);
            }
            _spans.Clear(); const float Step = 6f; float x0 = -Margin; int was = Hit(x0);
            for (float x = -Margin + Step; ; x += Step)
            {
                bool end = x >= Margin; if (end) x = Margin; int now = Hit(x); if (now == was && !end) continue;
                float cut = x; if (now != was) { float lo = x - Step, hi = x; for (int k = 0; k < 9; k++) { float m = (lo + hi) * 0.5f; if (Hit(m) == was) lo = m; else hi = m; } cut = hi; }
                if (cut > x0) _spans.Add(new Span { from = x0, to = cut, wall = was }); x0 = cut; was = now; if (end) return;
            }
        }

        /// <summary>La clarté à cette distance, dans cette colonne. Plus loin que la lampe, on ne voit presque rien.</summary>
        public float Light(float far, float x)
        {
            float b = Math.Max(1.14f - far / 16f, Lamp <= 0f ? 0f : Lamp * (1.25f - far / 34f) * (float)Math.Exp(-x * x / 217800f)); return b < 0.07f ? 0.07f : b > 1f ? 1f : b;
        }

        /// <summary>La même clarté, en transparence sur le noir du couloir.</summary>
        public float Veil(float far, float x) { float b = Light(far, x); return Fade == 1f || b >= 1f ? b : (float)Math.Pow(b, Fade); }

        private static float Slant(float x) => (float)Math.Sqrt(1f + x * x / (F * F));
        private static byte Byte(float a) => (byte)(a <= 0f ? 0f : a >= 1f ? 255f : a * 255f + 0.5f);

        /// <summary>Où tombe un point du couloir : x, y sur la feuille ; size : la taille d'un mètre, là-bas ; depth : sa profondeur (sous 0,05, il est derrière nous) ; far : sa distance.</summary>
        public void Spot(float x, float z, float up, out float sx, out float sy, out float size, out float depth, out float far)
        {
            float dx = x - X, dz = z - Z; depth = dx * _sin + dz * _cos; float side = dx * _cos - dz * _sin, t = Math.Max(0.05f, depth); size = F / t; sx = Margin + side * size; sy = Horizon + (Eye - up) * size; far = (float)Math.Sqrt(dx * dx + dz * dz);
        }

        // ------------------------------------------------------------------ le sol et le plafond

        /// <summary>
        /// Le sol (ou le plafond) : ici, dans le couloir qu'on quitte, dans celui qui vient. here, old, next : la feuille de chacun (la moquette ou le parquet).
        /// Le dessin de chaque sol suit son couloir ; il est symétrique, il ne saute pas quand un couloir devient « ici ».
        /// </summary>
        public void Ground(bool floor, LiveMesh here, LiveMesh old, LiveMesh next)
        {
            const float E = 0.05f; float l1 = Last ? Len + 1f + E : Len - 1f;
            Patch(floor, here, 1, -1f - E, 1f + E, From == 0 ? -1f - E : -40f, l1); if (!Last) Patch(floor, next, 2, -32f, 32f, Len - 1f, Len + 1f + E);
            if (From > 0) Patch(floor, old, 0, 1f, 32f, -1f - E, 1f + E); else if (From < 0) Patch(floor, old, 0, -32f, -1f, -1f - E, 1f + E);
        }

        /// <summary>Les barres de seuil, en laiton, entre la moquette et le parquet.</summary>
        public void Brass(LiveMesh to)
        {
            const float H = 0.045f; if (!Last) Patch(true, to, 3, -1f, 1f, Len - 1f - H, Len - 1f + H); if (From != 0) Patch(true, to, 3, From - H, From + H, -1f, 1f);
        }

        /// <summary>Un rectangle du sol, vu d'ici : coupé à ce qu'on voit, puis en bandes couchées et en colonnes. kind : 0 le couloir d'avant, 1 ici, 2 celui d'après, 3 le laiton.</summary>
        private void Patch(bool floor, LiveMesh to, int kind, float xa, float xb, float za, float zb)
        {
            float rise = floor ? Eye : High - Eye, near = F * rise / (floor ? 690f : 500f), way = floor ? 1f : -1f; int n = 0; if (za >= zb) return;
            for (int i = 0; i < 4; i++) { float dx = (i == 0 || i == 3 ? xa : xb) - X, dz = (i < 2 ? za : zb) - Z; _a[n++] = dx * _cos - dz * _sin; _a[n++] = dx * _sin + dz * _cos; }   // en travers, en profondeur
            n /= 2; n = Cut(_a, n, _b, 0f, 1f, -near); n = Cut(_b, n, _a, 0f, -1f, 45f); n = Cut(_a, n, _b, F, Margin, 0f); n = Cut(_b, n, _a, -F, Margin, 0f); if (n < 3) return;
            float lo = 1e9f, hi = 0f; for (int i = 0; i < n; i++) { float q = 1f / _a[2 * i + 1]; _a[2 * i] *= F * q; _a[2 * i + 1] = q; if (q < lo) lo = q; if (q > hi) hi = q; }   // la colonne, et l'inverse de la profondeur : les droites restent droites
            float top = 1f / near; const float Ratio = 0.915f;
            for (int k = 0; k < 64 && top > lo; k++)
            {
                float low = top * Ratio; if (low < hi)
                {
                    int m = Cut(_a, n, _b, 0f, 1f, -low); m = Cut(_b, m, _c, 0f, -1f, top); if (m >= 3)
                    {
                        float left = 1e9f, right = -1e9f; for (int i = 0; i < m; i++) { left = Math.Min(left, _c[2 * i]); right = Math.Max(right, _c[2 * i]); }
                        const float Col = 136f; for (float x = -Margin + (float)Math.Floor((left + Margin) / Col) * Col; x < right; x += Col) { int p = Cut(_c, m, _b, 1f, 0f, -x); p = Cut(_b, p, _d, -1f, 0f, x + Col); if (p >= 3) Tile(to, _d, p, kind, floor, rise * way); }
                    }
                }
                top = low;
            }
        }

        private void Tile(LiveMesh to, float[] p, int n, int kind, bool floor, float rise)
        {
            float mx = 0f, mq = 0f; for (int i = 0; i < n; i++) { mx += p[2 * i]; mq += p[2 * i + 1]; } to.Open(); Corner(to, mx / n, mq / n, kind, floor, rise); for (int i = 0; i < n; i++) Corner(to, p[2 * i], p[2 * i + 1], kind, floor, rise);
        }

        private void Corner(LiveMesh to, float sx, float q, int kind, bool floor, float rise)
        {
            float t = 1f / q, side = sx * t / F, x = X + side * _cos + t * _sin, z = Z - side * _sin + t * _cos, u = x, v = z; Color32 ink = kind == 3 ? BrassInk : new Color32(255, 255, 255, 255); ink.a = Byte(Veil(t * Slant(sx), sx));
            if (kind == 2) { u = z - Len; v = -x; } else if (kind == 0) { u = From * z; v = Old - From * x; }
            to.Add(Margin + sx, Horizon + F * rise * q, (u + 1f) * 0.5f, floor ? v * 0.5f : v * 0.25f, ink);
        }

        /// <summary>Garde le côté a * x + b * y + c ≥ 0 d'une forme sans creux.</summary>
        private static int Cut(float[] p, int n, float[] to, float a, float b, float c)
        {
            int m = 0; if (n < 3) return 0;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n; float ax = p[2 * i], ay = p[2 * i + 1], bx = p[2 * j], by = p[2 * j + 1], da = a * ax + b * ay + c, db = a * bx + b * by + c;
                if (da >= 0f) { to[2 * m] = ax; to[2 * m + 1] = ay; m++; }
                if (da >= 0f != db >= 0f) { float k = da / (da - db); to[2 * m] = ax + (bx - ax) * k; to[2 * m + 1] = ay + (by - ay) * k; m++; }
            }
            return m;
        }

        // ------------------------------------------------------------------ les murs

        /// <summary>Le noir plein sous les murs. Un mur lointain est à demi transparent : sans ce noir, on verrait à travers lui le plafond et le sol du carrefour.</summary>
        public void Backs(LiveMesh to, Color32 ink)
        {
            foreach (Span s in _spans)
            {
                if (s.wall < 0) continue; Wall w = _wall[s.wall]; float a = F * (w.qa + w.qb * s.from), b = F * (w.qa + w.qb * s.to), up = Eye - High, x0 = Margin + s.from, x1 = Margin + s.to;
                to.Open(); to.Add((x0 + x1) * 0.5f, Horizon + (a + b) * (Eye + up) * 0.25f, 0f, 0f, ink); to.Add(x0, Horizon + a * Eye, 0f, 0f, ink); to.Add(x0, Horizon + a * up, 0f, 0f, ink); to.Add(x1, Horizon + b * up, 0f, 0f, ink); to.Add(x1, Horizon + b * Eye, 0f, 0f, ink);
            }
        }

        /// <summary>Tous les murs qu'on voit, chacun sur la feuille de son image ; et, dans un couloir ciré, leur reflet dans le parquet.</summary>
        public void Walls(LiveMesh[] to)
        {
            foreach (Span s in _spans)
            {
                if (s.wall < 0) continue; Wall w = _wall[s.wall]; float k = 1f / Wide[w.pic]; Slab(to[w.pic], w, s.from, s.to, 0f, High, 0f, 1f, k, 0f, Tint[w.room + 1], 1f); if (!Wax || w.room != 0 || w.pic == Lift) continue;
                float from = 0f; if (w.pic == EndWall) { float q = w.qa + w.qb * (s.from + s.to) * 0.5f, t = 1f / q, d = t - 2f / Math.Max(0.2f, Math.Abs(_cos)); from = d < 0.05f ? High : Eye * (t / d - 1f); }   // devant le mur du fond, le carrefour n'est pas ciré
                if (from < 0.55f * High) Slab(to[w.pic], w, s.from, s.to, -from, -0.55f * High, from / High, 0.55f, k, 0f, new Color32(255, 255, 255, 255), 0.2f);
            }
        }

        /// <summary>Une image collée sur un mur : de u à u + w le long du mur, de up à up + h en hauteur. uv : le bout d'image.</summary>
        public void Decal(LiveMesh to, int pic, float u, float w, float up, float h, Rect uv, float alpha = 1f)
        {
            if (w <= 0f) return;
            foreach (Span s in _spans)
            {
                if (s.wall < 0) continue; Wall m = _wall[s.wall]; if (m.pic != pic || m.room != 0) continue; float a = Math.Max(s.from, Column(m, u, -1e9f)), b = Math.Min(s.to, Column(m, u + w, 1e9f)); if (a >= b) continue;
                Slab(to, m, a, b, up, up + h, uv.y, uv.y + uv.height, uv.width / w, uv.x - u * uv.width / w, new Color32(255, 255, 255, 255), alpha);
            }
        }

        /// <summary>La colonne où tombe cette place du mur ; behind : ce qu'on répond quand elle est derrière nous.</summary>
        private float Column(Wall w, float u, float behind)
        {
            float p = (u - w.u0) / w.s, dx = (w.across ? p : w.at) - X, dz = (w.across ? w.at : p) - Z, t = dx * _sin + dz * _cos; return t < 0.05f ? behind : F * (dx * _cos - dz * _sin) / t;
        }

        /// <summary>Un morceau de mur, de la colonne from à la colonne to, de la hauteur low à la hauteur top (négatives : dans le reflet). L'image : u * ku + cu en large, de v0 à v1 en haut.</summary>
        private void Slab(LiveMesh to, Wall w, float from, float until, float low, float top, float v0, float v1, float ku, float cu, Color32 tint, float alpha)
        {
            // autant de rangées d'un bout à l'autre du mur : deux carreaux voisins ont les mêmes coins, et aucun point noir ne passe entre eux
            float x0 = from, slope = Math.Abs(w.qb), span = top - low, near = Math.Max(w.qa + w.qb * from, w.qa + w.qb * until); int rows = Math.Max(1, Math.Min(8, (int)Math.Ceiling(F * Math.Abs(span) * slope * Tile1(near, slope) / 16f)));
            while (x0 < until - 0.01f)
            {
                float q0 = w.qa + w.qb * x0, step = Tile1(q0, slope), x1 = x0 + step; if (x1 > until - step * 0.4f) x1 = until;
                float q1 = w.qa + w.qb * x1, xm = (x0 + x1) * 0.5f, qm = (q0 + q1) * 0.5f;
                float u0 = Along(w, x0, q0) * ku + cu, u1 = Along(w, x1, q1) * ku + cu, um = Along(w, xm, qm) * ku + cu; Color32 c0 = tint, c1 = tint, cm = tint; c0.a = Shade(x0, q0, alpha); c1.a = Shade(x1, q1, alpha); cm.a = Shade(xm, qm, alpha);
                for (int r = 0; r < rows; r++)
                {
                    float ha = low + span * r / rows, hb = low + span * (r + 1) / rows, va = v0 + (v1 - v0) * r / rows, vb = v0 + (v1 - v0) * (r + 1) / rows, a0 = Horizon + F * (Eye - ha) * q0, a1 = Horizon + F * (Eye - ha) * q1, b0 = Horizon + F * (Eye - hb) * q0, b1 = Horizon + F * (Eye - hb) * q1;
                    if (Math.Max(Math.Max(a0, a1), Math.Max(b0, b1)) < -70f || Math.Min(Math.Min(a0, a1), Math.Min(b0, b1)) > 1120f) continue;
                    to.Open(); to.Add(Margin + xm, (a0 + a1 + b0 + b1) * 0.25f, um, (va + vb) * 0.5f, cm); to.Add(Margin + x0, a0, u0, va, c0); to.Add(Margin + x0, b0, u0, vb, c0); to.Add(Margin + x1, b1, u1, vb, c1); to.Add(Margin + x1, a1, u1, va, c1);
                }
                x0 = x1;
            }
        }

        /// <summary>La largeur d'un carreau, à cette profondeur (inverse) et pour cette pente : assez petite pour que l'image ne se torde pas.</summary>
        private static float Tile1(float q, float slope) => slope < 1e-7f ? 150f : Math.Min(150f, Math.Max(7f, (float)Math.Sqrt(5f * q / slope)));
        private float Along(Wall w, float x, float q) => w.u0 + w.s * (w.across ? X + (_cos * x / F + _sin) / q : Z + (_cos - _sin * x / F) / q);
        private byte Shade(float x, float q, float alpha) => Byte(alpha * Veil(Slant(x) / q, x));

        // ------------------------------------------------------------------ ce qui se tient dans le couloir

        /// <summary>
        /// Une image debout face à nous, posée en (x, z) à la hauteur up, de w sur h mètres. Les murs plus proches la coupent. turn : tournée (en radians), et alors plus
        /// rien ne la coupe : elle vole. Rend faux si on ne la voit pas.
        /// </summary>
        public bool Stand(LiveMesh to, float x, float z, float up, float w, float h, Rect uv, Color32 ink, float turn = 0f)
        {
            Spot(x, z, up, out float cx, out float cy, out float size, out float depth, out _); if (depth < 0.25f || w == 0f) return false; w *= size; h *= size;
            if (turn != 0f) { to.Quad(cx, cy - h * 0.5f, w, h, turn, uv, ink); return true; }
            bool seen = false; float mid = cx - Margin, half = Math.Abs(w) * 0.5f, q = 1f / Math.Max(0.02f, depth - 0.03f), run = 1e9f, end = 0f;
            foreach (Span s in _spans)
            {
                float a = Math.Max(s.from, mid - half), b = Math.Min(s.to, mid + half); if (a >= b) continue;
                if (s.wall >= 0)
                {
                    Wall m = _wall[s.wall]; float qa = m.qa + m.qb * a, qb = m.qa + m.qb * b; if (qa >= q && qb >= q) continue;   // le mur passe devant
                    if (qa > q) a = (q - m.qa) / m.qb; if (qb > q) b = (q - m.qa) / m.qb; if (a >= b) continue;
                }
                if (run < 1e8f && a > end + 0.01f) { Slice(run, end); run = a; } else if (run > 1e8f) run = a; end = b; seen = true;
            }
            if (seen) Slice(run, end); return seen;
            void Slice(float a, float b)
            {
                float ka = (a - mid + half) / (2f * half), kb = (b - mid + half) / (2f * half); if (w < 0f) { ka = 1f - ka; kb = 1f - kb; }
                to.Quad(Margin + (a + b) * 0.5f, cy - h * 0.5f, b - a, h, 0f, new Rect(uv.x + uv.width * ka, uv.y, uv.width * (kb - ka), uv.height), ink);
            }
        }
    }
}
