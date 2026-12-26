using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// Un trait épais, rond aux bouts, posé point par point : le doigt dans l'eau, un arc de jauge, une croix. Les points sont donnés dans le repère de la
    /// pièce (depuis son coin haut gauche, y vers le bas), chacun avec sa transparence : le début d'un trait peut s'effacer avant sa fin.
    /// Un ruban continu, coupé aux angles vifs : un trait à demi transparent ne fait pas de perles là où deux morceaux se touchent.
    /// </summary>
    public sealed class LiveStroke : MaskableGraphic
    {
        private const float Soft = 0.8f;        // le bord fond sur moins de deux pixels : pas d'escalier
        private const int Round = 7;            // les pas d'un demi-cercle, au bout d'un trait

        public float Width = 12f;
        private readonly List<Vector3> _at = new List<Vector3>();   // x, y, transparence
        private readonly List<bool> _first = new List<bool>();
        private float _left, _top;
        private Color _ink;

        /// <summary>On recommence : plus aucun trait.</summary>
        public LiveStroke Clear() { _at.Clear(); _first.Clear(); return this; }

        /// <summary>Un point de plus. first : la plume vient de se poser, il n'est pas relié au point d'avant.</summary>
        public LiveStroke Dot(float x, float y, bool first, float alpha = 1f) { _at.Add(new Vector3(x, y, alpha)); _first.Add(first || _at.Count == 1); return this; }

        /// <summary>Un arc de cercle, en degrés depuis le haut, dans le sens de la montre.</summary>
        public LiveStroke Arc(float cx, float cy, float radius, float from, float to)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(to - from) / 9f));
            for (int i = 0; i <= n; i++) { float a = Mathf.Lerp(from, to, i / (float)n) * Mathf.Deg2Rad; Dot(cx + radius * Mathf.Sin(a), cy - radius * Mathf.Cos(a), i == 0); }
            return this;
        }

        /// <summary>À appeler une fois tous les points donnés.</summary>
        public void Done() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect; _left = r.xMin; _top = r.yMax; _ink = color;
            for (int i = 0; i < _at.Count;)
            {
                int end = i + 1; while (end < _at.Count && !_first[end]) end++;
                if (end - i == 1) { Cap(vh, i, Vector2.right, 1.24f); Cap(vh, i, Vector2.left, 1.24f); }   // un seul point : une goutte
                else for (int a = i, k = i + 1; k < end; k++) if (k == end - 1 || Sharp(k)) { Ribbon(vh, a, k); a = k; }
                i = end;
            }
        }

        private Vector2 Way(int a, int b) { Vector2 d = new Vector2(_at[b].x - _at[a].x, _at[b].y - _at[a].y); float n = d.magnitude; return n < 0.001f ? Vector2.right : d / n; }
        private bool Sharp(int k) => Vector2.Dot(Way(k - 1, k), Way(k, k + 1)) < 0.6f;

        private void Put(VertexHelper vh, float x, float y, float alpha)
        {
            Color c = _ink; c.a *= alpha;
            vh.AddVert(new Vector3(_left + x, _top - y, 0f), c, new Vector2(0.5f, 0.5f));
        }

        private void Ribbon(VertexHelper vh, int a, int b)
        {
            int start = vh.currentVertCount; float h = Width * 0.5f;
            for (int k = a; k <= b; k++)
            {
                Vector2 d = k == a ? Way(a, a + 1) : k == b ? Way(b - 1, b) : (Way(k - 1, k) + Way(k, k + 1)).normalized, n = new Vector2(-d.y, d.x);
                float half = k == a || k == b ? h : h / Mathf.Max(0.75f, Vector2.Dot(d, Way(k, k + 1)));   // dans un tournant, le ruban garde sa largeur
                Vector3 p = _at[k]; float o = half + Soft, i = half - Soft;
                Put(vh, p.x - n.x * o, p.y - n.y * o, 0f); Put(vh, p.x - n.x * i, p.y - n.y * i, p.z); Put(vh, p.x + n.x * i, p.y + n.y * i, p.z); Put(vh, p.x + n.x * o, p.y + n.y * o, 0f);
            }
            for (int k = 0; k < b - a; k++)
                for (int e = 0; e < 3; e++) { int v = start + k * 4 + e; vh.AddTriangle(v, v + 1, v + 5); vh.AddTriangle(v, v + 5, v + 4); }
            Cap(vh, a, -Way(a, a + 1), 1f); Cap(vh, b, Way(b - 1, b), 1f);
        }

        /// <summary>Un demi-disque au bout d'un trait, tourné vers « to ».</summary>
        private void Cap(VertexHelper vh, int k, Vector2 to, float size)
        {
            int c = vh.currentVertCount; Vector3 p = _at[k]; float h = Width * 0.5f * size, from = Mathf.Atan2(to.y, to.x) - Mathf.PI * 0.5f;
            Put(vh, p.x, p.y, p.z);
            for (int i = 0; i <= Round; i++)
            {
                float a = from + Mathf.PI * i / Round, x = Mathf.Cos(a), y = Mathf.Sin(a);
                Put(vh, p.x + x * (h - Soft), p.y + y * (h - Soft), p.z); Put(vh, p.x + x * (h + Soft), p.y + y * (h + Soft), 0f);
            }
            for (int i = 0; i < Round; i++) { int v = c + 1 + i * 2; vh.AddTriangle(c, v, v + 2); vh.AddTriangle(v, v + 1, v + 3); vh.AddTriangle(v, v + 3, v + 2); }
        }
    }
}
