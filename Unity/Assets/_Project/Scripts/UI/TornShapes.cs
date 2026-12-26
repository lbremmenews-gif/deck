using System;
using System.Collections.Generic;
using Deck.Rules.Arcana;
using UnityEngine;

namespace Deck.UI
{
    /// <summary>
    /// Où se déchire la carte de chaque héros caché, dans quel ordre ses morceaux reviennent, et ce qu'on lit devant chacun (demande de Loïc du
    /// 26 décembre : « on gagne à l'écran un morceau déchiré de la carte du héros »). Repère : la carte, 512 x 800, y vers le bas.
    /// Une déchirure coupe en deux le morceau où elle passe : quatre déchirures font cinq morceaux. Si Unlocks.Pieces change, rien n'est à refaire :
    /// moins de morceaux, les dernières déchirures ne servent pas ; plus, les plus grands morceaux se déchirent encore.
    /// </summary>
    public static class TornShapes
    {
        public const float W = 512f, H = 800f;

        /// <summary>La carte déchirée : ses morceaux, dans l'ordre où ils reviennent, et les lignes de déchirure.</summary>
        public sealed class Sheet { public Shape[] bits; public List<Vector2[]> rips = new List<Vector2[]>(); }

        /// <summary>Un morceau : son tour (dans le sens de la montre), quels bords sont déchirés, et de quoi le remplir.</summary>
        public sealed class Shape
        {
            public Vector2[] edge;
            public int[] rip;          // rip[i] : la déchirure qui va de edge[i] au point suivant, comptée depuis 1 ; 0 : le bord droit de la carte
            public int[] triangles;
            public Vector2 centre;
            public float area;
            public string says = "";
            public Vector3[] tapes = new Vector3[0];   // les bouts d'adhésif qui le tiennent : x, y, angle
        }

        private sealed class Bit { public float x, y; public string says; public Vector3[] tapes; }
        private sealed class Plan { public float[][] rips; public Bit[] bits; }

        // bits : dans l'ordre où ils reviennent, le nom en dernier. x, y : un point au cœur du morceau, qui dit lequel c'est.
        private static readonly Dictionary<string, Plan> Plans = new Dictionary<string, Plan>
        {
            { ArcanaContent.Poisson, new Plan
            {
                rips = new[]
                {
                    new[] { 196f, -12f, 184f, 90f, 176f, 200f, 98f, 292f, -12f, 322f },                // le coin de l'étoile
                    new[] { 140f, 150f, 256f, 190f, 348f, 226f, 368f, 292f, 412f, 366f, 524f, 404f },  // le ciel de droite et ses bulles
                    new[] { -12f, 470f, 96f, 516f, 210f, 538f, 330f, 528f, 426f, 500f, 524f, 516f },   // au ras du tabouret
                    new[] { -12f, 672f, 110f, 664f, 236f, 676f, 372f, 654f, 524f, 618f }               // le nom
                },
                bits = new[]
                {
                    new Bit { x = 90f, y = 150f, says = "Un bout de ciel.\nIl est encore humide.", tapes = new[] { new Vector3(182f, 104f, 6f), new Vector3(134f, 256f, 50f) } },
                    new Bit { x = 256f, y = 600f, says = "Des pieds de tabouret.\nRien ne dit qui est assis dessus.", tapes = new[] { new Vector3(92f, 516f, -72f), new Vector3(384f, 516f, 78f) } },
                    new Bit { x = 440f, y = 230f, says = "Des bulles.\nQuelqu'un respire là-dessous.", tapes = new[] { new Vector3(270f, 196f, -64f), new Vector3(446f, 382f, 74f) } },
                    new Bit { x = 256f, y = 400f, says = "Un œil.\nIl n'a jamais cligné.", tapes = new[] { new Vector3(38f, 314f, 78f), new Vector3(462f, 506f, -80f) } },
                    new Bit { x = 256f, y = 740f, says = "Il manquait son nom." }
                }
            } },
            { ArcanaContent.Chien, new Plan
            {
                rips = new[]
                {
                    new[] { 524f, 528f, 432f, 552f, 350f, 588f, 346f, 640f, 398f, 684f, 426f, 740f, 432f, 812f },   // le coin de l'os
                    new[] { -12f, 226f, 92f, 178f, 184f, 140f, 262f, 126f, 352f, 120f, 440f, 134f, 524f, 116f },    // sous l'hélice
                    new[] { -12f, 456f, 106f, 432f, 204f, 448f, 306f, 426f, 392f, 414f, 524f, 380f },               // sous le collier
                    new[] { -12f, 636f, 110f, 668f, 230f, 652f, 330f, 668f, 470f, 660f }                            // le nom
                },
                bits = new[]
                {
                    new Bit { x = 440f, y = 690f, says = "Un os.\nQuelqu'un l'a déjà commencé.", tapes = new[] { new Vector3(436f, 552f, 78f), new Vector3(414f, 712f, 12f) } },
                    new Bit { x = 256f, y = 540f, says = "Deux pattes.\nElles ont l'air d'attendre quelqu'un.", tapes = new[] { new Vector3(72f, 438f, -80f), new Vector3(456f, 400f, 70f) } },
                    new Bit { x = 256f, y = 60f, says = "Une hélice.\nElle tourne encore.", tapes = new[] { new Vector3(50f, 198f, 66f), new Vector3(440f, 132f, -86f) } },
                    new Bit { x = 256f, y = 300f, says = "Deux yeux.\nIls te suivent.", tapes = new[] { new Vector3(132f, 160f, 58f), new Vector3(136f, 440f, -84f) } },
                    new Bit { x = 200f, y = 730f, says = "Il manquait son nom." }
                }
            } }
        };

        private static Dictionary<string, HeroClass> _classes;

        /// <summary>Comment gagner un morceau de la carte de ce héros : la phrase des règles (HeroClass.UnlockText).</summary>
        public static string How(string classId)
        {
            if (_classes == null) _classes = ArcanaContent.Build().Classes;
            return _classes.TryGetValue(classId ?? "", out HeroClass c) ? c.UnlockText ?? "" : "";
        }

        /// <summary>Ce qu'il reste à faire pour ce héros, avec « have » morceaux déjà gagnés (la scène de fin, le choix des héros).</summary>
        public static string Left(string classId, int have)
        {
            int left = Unlocks.Pieces - have;
            bool against = classId == ArcanaContent.Poisson;
            if (left == 1) return against ? "Encore une victoire contre Melchisedec,\net ce héros est à toi." : "Encore une victoire du côté de Melchisedec,\net ce héros est à toi.";
            return "Encore " + left + (against ? " victoires contre Melchisedec,\net ce héros est à toi." : " victoires du côté de Melchisedec,\net ce héros est à toi.");
        }

        private static readonly Dictionary<string, Sheet> Known = new Dictionary<string, Sheet>();

        /// <summary>La carte déchirée de ce héros.</summary>
        public static Sheet Of(string classId)
        {
            if (!Known.TryGetValue(classId ?? "", out Sheet sheet)) Known[classId ?? ""] = sheet = Tear(classId, Unlocks.Pieces);
            return sheet;
        }

        /// <summary>La carte de ce héros déchirée en « count » morceaux.</summary>
        public static Sheet Tear(string classId, int count)
        {
            var sheet = new Sheet();
            if (!Plans.TryGetValue(classId ?? "", out Plan plan)) plan = Plans[ArcanaContent.Poisson];
            var left = new List<Shape> { new Shape { edge = new[] { new Vector2(0f, 0f), new Vector2(W, 0f), new Vector2(W, H), new Vector2(0f, H) }, rip = new int[4] } };
            for (int k = 0; left.Count < count && k < 60; k++)
            {
                List<Vector2> rip = Jagged(k < plan.rips.Length ? plan.rips[k] : Across(Largest(left)), k + 1);
                Shape cut = left.Find(s => Inside(s.edge, rip[rip.Count / 2]));
                if (cut == null || !Split(cut, rip, sheet.rips.Count + 1, out List<Vector2> path, out Shape a, out Shape b)) continue;
                left.Remove(cut); left.Add(a); left.Add(b);
                sheet.rips.Add(path.ToArray());
            }
            foreach (Shape s in left) { s.triangles = Triangles(s.edge); s.area = Mathf.Abs(Area(s.edge)); s.centre = Centre(s.edge); }

            // l'ordre : celui des cœurs ; un morceau en plus se glisse avant le nom
            var order = new List<Shape>();
            Shape last = null;
            for (int i = 0; i < plan.bits.Length; i++)
            {
                Bit bit = plan.bits[i];
                Shape s = left.Find(o => Inside(o.edge, new Vector2(bit.x, bit.y)));
                if (s == null) continue;
                left.Remove(s);
                s.says = bit.says; s.tapes = bit.tapes ?? s.tapes;
                if (i == plan.bits.Length - 1) last = s; else order.Add(s);
            }
            foreach (Shape s in left) { s.says = "Encore un bout de la même carte."; order.Add(s); }
            if (last != null) order.Add(last);
            sheet.bits = order.ToArray();
            return sheet;
        }

        // ---------------------------------------------------------------- les déchirures

        /// <summary>Un hasard toujours le même : une déchirure ne change ni d'une partie à l'autre, ni d'un côté à l'autre.</summary>
        public static float Chance(int i, int seed)
        {
            uint h = (uint)(i * 374761393 + seed * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xffff) / 65535f;
        }

        private static float Wave(float x, int seed)
        {
            int i = Mathf.FloorToInt(x); float f = x - i;
            return Mathf.Lerp(Chance(i, seed), Chance(i + 1, seed), f * f * (3f - 2f * f)) * 2f - 1f;
        }

        /// <summary>Le papier ne se déchire pas droit : une ligne souple par les points donnés, puis de grandes vagues, de petites, et des dents.</summary>
        private static List<Vector2> Jagged(float[] p, int seed)
        {
            const float step = 6.5f;
            int n = p.Length / 2;
            Vector2 At(int i) { i = Mathf.Clamp(i, 0, n - 1); return new Vector2(p[i * 2], p[i * 2 + 1]); }
            var line = new List<Vector2>();
            for (int i = 0; i < n - 1; i++)
            {
                Vector2 a = At(i - 1), b = At(i), c = At(i + 1), d = At(i + 2);
                int steps = Mathf.Max(1, Mathf.RoundToInt((c - b).magnitude / step));
                for (int k = 0; k < steps; k++)
                {
                    float t = k / (float)steps;
                    line.Add(0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t));
                }
            }
            line.Add(At(n - 1));
            var rip = new List<Vector2>(line.Count);
            for (int i = 0; i < line.Count; i++)
            {
                Vector2 way = (line[Mathf.Min(line.Count - 1, i + 1)] - line[Mathf.Max(0, i - 1)]).normalized;
                float off = Wave(i / 11f, seed) * 7f + Wave(i / 3.2f, seed + 50) * 4f + (Chance(i, seed + 90) * 2f - 1f) * 1.9f;
                rip.Add(line[i] + new Vector2(-way.y, way.x) * off);
            }
            return rip;
        }

        /// <summary>Une déchirure de plus, en travers d'un morceau : par son milieu, dans sa largeur s'il est haut, dans sa hauteur s'il est large.</summary>
        private static float[] Across(Shape s)
        {
            Vector2 min = s.edge[0], max = s.edge[0], c = Centre(s.edge);
            foreach (Vector2 p in s.edge) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
            Vector2 size = max - min;
            return size.y > size.x
                ? new[] { min.x - 12f, c.y + size.x * 0.14f, c.x, c.y, max.x + 12f, c.y - size.x * 0.10f }
                : new[] { c.x + size.y * 0.14f, min.y - 12f, c.x, c.y, c.x - size.y * 0.10f, max.y + 12f };
        }

        private static Shape Largest(List<Shape> all)
        {
            Shape best = all[0];
            foreach (Shape s in all) if (Mathf.Abs(Area(s.edge)) > Mathf.Abs(Area(best.edge))) best = s;
            return best;
        }

        // ---------------------------------------------------------------- la géométrie

        /// <summary>Coupe un morceau le long d'une déchirure : on part de son milieu, et on s'arrête de chaque côté au premier bord rencontré.</summary>
        private static bool Split(Shape s, List<Vector2> rip, int id, out List<Vector2> path, out Shape a, out Shape b)
        {
            a = b = null; path = null;
            int mid = rip.Count / 2;
            if (!Meets(s.edge, rip, mid, 1, out int endAt, out int endEdge, out Vector2 end)) return false;
            if (!Meets(s.edge, rip, mid, -1, out int startAt, out int startEdge, out Vector2 start)) return false;
            path = new List<Vector2> { start };
            for (int i = startAt; i <= endAt; i++) path.Add(rip[i]);
            path.Add(end);
            a = Side(s, path, id, endEdge, startEdge);
            path.Reverse();
            b = Side(s, path, id, startEdge, endEdge);
            return true;
        }

        /// <summary>D'un point de la déchirure, en avant ou en arrière, jusqu'au bord : le dernier point gardé, le bord touché, et où.</summary>
        private static bool Meets(Vector2[] edge, List<Vector2> rip, int from, int dir, out int kept, out int touched, out Vector2 where)
        {
            kept = from; touched = -1; where = Vector2.zero;
            for (int i = from; i + dir >= 0 && i + dir < rip.Count; i += dir)
            {
                Vector2 p = rip[i], r = rip[i + dir] - p;
                float best = 2f;
                for (int e = 0; e < edge.Length; e++)
                {
                    Vector2 q = edge[e], w = edge[(e + 1) % edge.Length] - q;
                    float det = r.x * w.y - r.y * w.x;
                    if (Mathf.Abs(det) < 1e-6f) continue;
                    float t = ((q.x - p.x) * w.y - (q.y - p.y) * w.x) / det, u = ((q.x - p.x) * r.y - (q.y - p.y) * r.x) / det;
                    if (t < 0f || t > 1f || u < 0f || u > 1f || t >= best) continue;
                    best = t; touched = e; where = p + r * t;
                }
                kept = i;
                if (best <= 1f) return true;
            }
            return false;
        }

        /// <summary>Un des deux côtés : la déchirure, puis le tour du morceau, du bord où elle sort jusqu'à celui où elle entre.</summary>
        private static Shape Side(Shape s, List<Vector2> path, int id, int from, int to)
        {
            var edge = new List<Vector2>(path);
            var rip = new List<int>();
            for (int i = 0; i < path.Count - 1; i++) rip.Add(id);
            rip.Add(s.rip[from]);
            int n = s.edge.Length;
            for (int e = (from + 1) % n, guard = 0; guard <= n; e = (e + 1) % n, guard++)
            {
                if (guard == 0 && from == to && Along(s, from, path[path.Count - 1]) < Along(s, from, path[0])) break;   // entrée et sortie sur le même bord, sans en faire le tour
                edge.Add(s.edge[e]); rip.Add(s.rip[e]);
                if (e == to) break;
            }
            return new Shape { edge = edge.ToArray(), rip = rip.ToArray() };
        }

        private static float Along(Shape s, int e, Vector2 p) => (p - s.edge[e]).sqrMagnitude;

        public static float Area(Vector2[] p)
        {
            float a = 0f;
            for (int i = 0; i < p.Length; i++) { Vector2 q = p[(i + 1) % p.Length]; a += p[i].x * q.y - q.x * p[i].y; }
            return a * 0.5f;
        }

        private static Vector2 Centre(Vector2[] p)
        {
            float a = 0f; Vector2 c = Vector2.zero;
            for (int i = 0; i < p.Length; i++)
            {
                Vector2 q = p[(i + 1) % p.Length];
                float k = p[i].x * q.y - q.x * p[i].y;
                a += k; c += (p[i] + q) * k;
            }
            return c / (3f * a);
        }

        public static bool Inside(Vector2[] p, Vector2 at)
        {
            bool inside = false;
            for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
                if (p[i].y > at.y != p[j].y > at.y && at.x < (p[j].x - p[i].x) * (at.y - p[i].y) / (p[j].y - p[i].y) + p[i].x) inside = !inside;
            return inside;
        }

        /// <summary>À la verticale d'un point du morceau : du premier bord au-dessus au premier bord en dessous.</summary>
        public static (float top, float low) Span(Vector2[] p, Vector2 at)
        {
            float top = 0f, low = H;
            for (int i = 0; i < p.Length; i++)
            {
                Vector2 a = p[i], b = p[(i + 1) % p.Length];
                if (a.x > at.x == b.x > at.x) continue;
                float y = Mathf.Lerp(a.y, b.y, (at.x - a.x) / (b.x - a.x));
                if (y <= at.y) top = Mathf.Max(top, y); else low = Mathf.Min(low, y);
            }
            return (top, low);
        }

        private static float Cross(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);

        /// <summary>Remplit un contour quelconque : on enlève une oreille après l'autre (un coin sortant sans aucun point dedans).</summary>
        private static int[] Triangles(Vector2[] p)
        {
            var left = new List<int>();
            for (int i = 0; i < p.Length; i++) left.Add(i);
            float turn = Mathf.Sign(Area(p));
            var tris = new List<int>();
            for (int guard = 0, i = 0; left.Count > 3 && guard < left.Count; i++)
            {
                int n = left.Count, a = left[(i + n - 1) % n], b = left[i % n], c = left[(i + 1) % n];
                float corner = Cross(p[a], p[b], p[c]) * turn;
                if (Mathf.Abs(corner) < 1e-3f) { left.RemoveAt(i % n); i--; guard = 0; continue; }   // un point sur une ligne droite : rien à remplir
                bool ear = corner > 0f;
                for (int k = 0; ear && k < n; k++)
                {
                    int o = left[k];
                    if (o == a || o == b || o == c) continue;
                    if (Cross(p[a], p[b], p[o]) * turn >= 0f && Cross(p[b], p[c], p[o]) * turn >= 0f && Cross(p[c], p[a], p[o]) * turn >= 0f) ear = false;
                }
                if (!ear) { guard++; continue; }
                tris.Add(a); tris.Add(b); tris.Add(c);
                left.RemoveAt(i % n); i--; guard = 0;
            }
            if (left.Count == 3) tris.AddRange(left);
            return tris.ToArray();
        }
    }
}
