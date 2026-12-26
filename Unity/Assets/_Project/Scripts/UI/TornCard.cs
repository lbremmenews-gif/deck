using System.Collections.Generic;
using Deck.Vfx;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Deck.UI
{
    /// <summary>
    /// La carte déchirée d'un héros caché, à l'écran : une carte vide où chaque morceau a sa place, en pointillé, avec son « ? » ; et dessus les morceaux
    /// gagnés, un peu de travers, tenus par de l'adhésif. Chaque morceau montre l'image du moment de la vraie planche animée du héros (Resources/CardFlips) : il vit déjà, et il n'y a pas
    /// d'image de plus. Repère : la carte, 512 x 800 ; à l'appelant de la placer et de la mettre à sa taille (localScale).
    /// Les formes et leurs phrases : TornShapes.cs. La scène de fin de partie : CombatScreen.Unlock.cs ; le choix du héros : TitleMenu.DrawLockedHero.
    /// </summary>
    public sealed class TornCard : MonoBehaviour
    {
        /// <summary>Un morceau posé : son ombre, puis le papier (le dessin, le bord déchiré, l'adhésif), qui bougent ensemble (Pose).</summary>
        public sealed class Bit
        {
            public TornShapes.Shape shape;
            public RectTransform shade, paper;
            public TornLayer picture, rim;
            public readonly List<RectTransform> tapes = new List<RectTransform>();
            /// <summary>Son écart et sa pente une fois posé : les morceaux ne se touchent pas tout à fait, on voit le noir entre eux.</summary>
            public Vector2 rest;
            public float tilt;

            /// <summary>at : son écart à sa place exacte (y vers le bas) ; height : à quelle hauteur il plane (l'ombre s'éloigne).</summary>
            public void Pose(Vector2 at, float angle, float size, float height)
            {
                Put(paper, at, angle, size);
                Put(shade, at + new Vector2(3f + height * 0.55f, 5f + height), angle, size);
                shade.gameObject.SetActive(paper.gameObject.activeSelf);
            }

            public void Rest() => Pose(rest, tilt, 1f, 0f);

            private void Put(RectTransform rt, Vector2 at, float angle, float size)
            {
                rt.anchoredPosition = new Vector2(shape.centre.x - TornShapes.W * 0.5f + at.x, TornShapes.H * 0.5f - shape.centre.y - at.y);
                rt.localEulerAngles = new Vector3(0f, 0f, -angle);
                rt.localScale = new Vector3(size, size, 1f);
            }
        }

        public readonly List<Bit> Bits = new List<Bit>();
        private int _columns = 1, _frames = 1;

        /// <summary>La carte de ce héros avec ses « found » premiers morceaux, posés. Sans planche animée, l'image fixe du héros.</summary>
        public static TornCard Make(Transform parent, GreyboxArt art, string classId, int found)
        {
            RectTransform root = UiKit.Rect("Carte déchirée", parent);
            root.sizeDelta = new Vector2(TornShapes.W, TornShapes.H);
            var card = root.gameObject.AddComponent<TornCard>();
            TornShapes.Sheet torn = TornShapes.Of(classId);
            card.DrawBack(art, torn);
            Texture2D still = art != null ? art.HeroCard(classId, out _) : null, flip = art != null ? art.FlipFor(still) : null;
            if (flip != null) { card._columns = CardFlipbook.Columns; card._frames = CardFlipbook.IdleFrames; }
            int rows = flip != null ? CardFlipbook.Rows : 1;
            for (int i = 0; i < found && i < torn.bits.Length; i++) card.Add(torn.bits[i], i, flip != null ? flip : still, rows);
            card.Update();
            return card;
        }

        private void Add(TornShapes.Shape s, int index, Texture sheet, int rows)
        {
            var b = new Bit { shape = s };
            RectTransform Layer(string name)
            {
                RectTransform rt = UiKit.Rect(name, transform);
                rt.pivot = new Vector2(s.centre.x / TornShapes.W, 1f - s.centre.y / TornShapes.H);   // il tourne autour de son milieu à lui
                rt.sizeDelta = new Vector2(TornShapes.W, TornShapes.H);
                return rt;
            }
            b.shade = Layer("Ombre du morceau " + (index + 1));
            TornLayer.Make(b.shade, "Ombre", TornLayer.Kind.Shade, s, null, 1, 1);
            b.paper = Layer("Morceau " + (index + 1));
            b.picture = TornLayer.Make(b.paper, "Dessin", TornLayer.Kind.Picture, s, sheet, _columns, rows);
            b.rim = TornLayer.Make(b.paper, "Bord", TornLayer.Kind.Rim, s, null, 1, 1);
            foreach (Vector3 t in s.tapes)
            {
                TornLayer tape = TornLayer.Make(b.paper, "Adhésif", TornLayer.Kind.Tape, s, null, 1, 1);
                tape.rectTransform.anchorMin = tape.rectTransform.anchorMax = new Vector2(0f, 1f);
                tape.rectTransform.sizeDelta = new Vector2(TornLayer.TapeW, TornLayer.TapeH);
                tape.rectTransform.anchoredPosition = new Vector2(t.x, -t.y);
                tape.rectTransform.localEulerAngles = new Vector3(0f, 0f, -t.z);
                b.tapes.Add(tape.rectTransform);
            }
            Vector2 away = (s.centre - new Vector2(TornShapes.W, TornShapes.H) * 0.5f).normalized;
            b.rest = away * 5f;
            b.tilt = (TornShapes.Chance(index, 7) - 0.5f) * 2.4f;
            b.Rest();
            Bits.Add(b);
        }

        /// <summary>Même horloge que les autres cartes animées (SheetPlayer) : la carte entière prend la suite sans saut.</summary>
        private void Update()
        {
            int frame = _frames > 1 ? Mathf.FloorToInt(Time.realtimeSinceStartup * CardFlipbook.Fps) % _frames : 0;
            foreach (Bit b in Bits) b.picture.Frame = frame;
        }

        /// <summary>Le fond : la carte retournée du choix des héros (9 décembre ; bord crème, dos sombre, filet ocre), et la place de chaque morceau.</summary>
        private void DrawBack(GreyboxArt art, TornShapes.Sheet torn)
        {
            const float w = TornShapes.W, h = TornShapes.H;
            RectTransform back = UiKit.Rect("Carte vide", transform);
            back.sizeDelta = new Vector2(w, h);
            void Flat(Color c, float x, float y, float fw, float fh)
            {
                RectTransform rt = UiKit.Rect("Aplat", back);
                rt.anchoredPosition = new Vector2(x, -y); rt.sizeDelta = new Vector2(fw, fh);
                var im = rt.gameObject.AddComponent<Image>(); im.color = c; im.raycastTarget = false;
            }
            Flat(UiKit.Cream, 0f, 0f, w, h);
            Flat(UiKit.Hex(0x211a2e), 0f, 0f, w - 15f, h - 15f);
            const float lw = w - 60f, lh = h - 60f;
            foreach ((float x, float y, float fw, float fh) in new[] { (0f, -lh * 0.5f, lw, 4f), (0f, lh * 0.5f, lw, 4f), (-lw * 0.5f, 0f, 4f, lh), (lw * 0.5f, 0f, 4f, lh) })
                Flat(UiKit.Ochre, x, y, fw, fh);
            TornLayer.Make(back, "Pointillés", TornLayer.Kind.Trace, null, null, 1, 1).Rips = torn.rips;
            TMP_FontAsset font = art == null ? null : art.fontBold != null ? art.fontBold : art.font;
            foreach (TornShapes.Shape s in torn.bits)
            {
                (float top, float low) = TornShapes.Span(s.edge, s.centre);   // la hauteur libre à cet endroit, sans le filet
                top = Mathf.Max(top, 36f); low = Mathf.Min(low, h - 36f);
                float size = Mathf.Clamp(Mathf.Min(Mathf.Sqrt(s.area) * 0.38f, (low - top) * 0.86f), 40f, 140f), y = Mathf.Clamp(s.centre.y, top + size * 0.5f, low - size * 0.5f);
                TextMeshProUGUI q = UiKit.Text(back, "?", size, UiKit.Ochre);
                if (font != null) q.font = font;
                q.alignment = TextAlignmentOptions.Center; q.raycastTarget = false;
                q.rectTransform.sizeDelta = new Vector2(size * 1.4f, size * 1.4f);
                q.rectTransform.anchoredPosition = new Vector2(s.centre.x - w * 0.5f, h * 0.5f - y);
            }
        }
    }

    /// <summary>
    /// Une couche d'un morceau de carte déchirée, dessinée par ses triangles : son ombre, son dessin (une fenêtre sur la planche animée), son bord (le papier
    /// mis à nu par la déchirure et le trait d'encre du tour), ou un bout d'adhésif. Les bords fondent sur un pixel et demi : pas d'escalier.
    /// </summary>
    public sealed class TornLayer : MaskableGraphic
    {
        public enum Kind { Shade, Picture, Rim, Tape, Trace }

        public const float TapeW = 104f, TapeH = 34f;
        private const float Soft = 0.8f, Ink = 4.4f;

        private Kind _kind;
        private TornShapes.Shape _shape;
        private Texture _sheet;
        private int _columns = 1, _rows = 1, _frame;
        private float _heal;
        private Vector2 _corner;

        public override Texture mainTexture => _kind == Kind.Picture && _sheet != null ? _sheet : s_WhiteTexture;

        public static TornLayer Make(Transform parent, string name, Kind kind, TornShapes.Shape shape, Texture sheet, int columns, int rows)
        {
            RectTransform rt = UiKit.Rect(name, parent);
            if (kind != Kind.Tape) UiKit.Stretch(rt);
            var l = rt.gameObject.AddComponent<TornLayer>();
            l._kind = kind; l._shape = shape; l._sheet = sheet; l._columns = columns; l._rows = rows;
            l.raycastTarget = false;
            return l;
        }

        /// <summary>Pour les pointillés : les lignes à suivre.</summary>
        public List<Vector2[]> Rips { set { _rips = value; SetVerticesDirty(); } }
        private List<Vector2[]> _rips;

        /// <summary>L'image de la planche à montrer.</summary>
        public int Frame { set { if (value == _frame) return; _frame = value; SetVerticesDirty(); } }

        /// <summary>0 : déchiré. Vers 1, la déchirure se referme : le papier nu disparaît, l'encre devient un trait d'or, puis plus rien.</summary>
        public float Heal { set { if (value == _heal) return; _heal = value; SetVerticesDirty(); } }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            _corner = new Vector2(r.xMin, r.yMax);
            if (_kind == Kind.Trace) { if (_rips != null) foreach (Vector2[] rip in _rips) Dashes(vh, rip); return; }
            if (_shape == null) return;
            if (_kind == Kind.Tape) { DrawTape(vh); return; }
            Vector2[] p = _shape.edge;
            if (_kind == Kind.Shade)
            {
                Color c = UiKit.Ink; c.a = 0.34f;
                Fill(vh, p, _shape.triangles, c);
                Fade(vh, p, 7f, c);
            }
            else if (_kind == Kind.Picture)
            {
                float w = 1f / _columns, h = 1f / _rows, ex = _sheet != null ? 0.5f / _sheet.width : 0f, ey = _sheet != null ? 0.5f / _sheet.height : 0f;   // un demi-point de marge : l'image d'à côté ne bave pas
                float u0 = _frame % _columns * w + ex, v1 = 1f - _frame / _columns * h - ey;
                Color c = _sheet != null ? color : UiKit.Cream;
                foreach (Vector2 q in p) Put(vh, q, c, new Vector2(u0 + q.x / TornShapes.W * (w - 2f * ex), v1 - q.y / TornShapes.H * (h - 2f * ey)));
                for (int i = 0; i < _shape.triangles.Length; i += 3) vh.AddTriangle(_shape.triangles[i], _shape.triangles[i + 1], _shape.triangles[i + 2]);
            }
            else DrawRim(vh);
        }

        // ---------------------------------------------------------------- le bord déchiré

        private static readonly Color Paper = UiKit.Hex(0xfdf8ea), PrintEdge = UiKit.Hex(0x8a7a5c);

        /// <summary>Le long de chaque déchirure, le papier nu, plus clair, d'une largeur qui change ; puis le trait d'encre, tout autour.</summary>
        private void DrawRim(VertexHelper vh)
        {
            Vector2[] p = _shape.edge; int[] rip = _shape.rip; int n = p.Length;
            float band = Mathf.Clamp01(1f - _heal * 2.5f);   // la déchirure se referme d'abord
            // le bord droit de la carte garde son encre ; la déchirure, elle, se dore en se refermant
            Color ink = UiKit.Ink, gold = Color.Lerp(UiKit.Ink, UiKit.Ochre, Mathf.Clamp01(_heal * 3f));
            ink.a = gold.a = Mathf.Clamp01((1f - _heal) * 2.2f);
            foreach (bool paper in new[] { true, false })
                for (int i = 0; i < n; i++)
                {
                    if (rip[i] == rip[(i + n - 1) % n]) continue;   // un bord commence ici : le bord de la carte, ou une déchirure
                    int count = 1;
                    while (rip[(i + count) % n] == rip[i]) count++;
                    if (!paper) Stroke(vh, p, i, count, rip[i] > 0 ? Ink * (1f + _heal * 1.6f) : Ink, rip[i] > 0 ? gold : ink);
                    else if (rip[i] > 0 && band > 0f) Band(vh, i, count, band);
                }
        }

        private void Band(VertexHelper vh, int first, int count, float k)
        {
            Vector2[] p = _shape.edge; int n = p.Length, start = vh.currentVertCount;
            for (int i = 0; i <= count; i++)
            {
                int at = (first + i) % n;
                float wide = (5f + 6.5f * TornShapes.Chance(at / 2, n) + 1.6f * TornShapes.Chance(at, n + 1)) * k;
                Vector2 inward;
                if (i == 0) inward = Skew(at, -1, wide);
                else if (i == count) inward = Skew(at, 1, wide);
                else
                {
                    int reach = Mathf.Min(2, Mathf.Min(i, count - i));   // jamais au-delà des bouts de cette déchirure
                    Vector2 way = (p[(at + reach) % n] - p[(at + n - reach) % n]).normalized; inward = new Vector2(-way.y, way.x) * wide;
                    for (int tries = 0; tries < 5 && !TornShapes.Inside(p, p[at] + inward * 1.2f); tries++) inward *= 0.55f;   // près d'une pointe, la bande s'amincit
                }
                float len = Mathf.Max(0.01f, inward.magnitude);
                Put(vh, p[at], Paper, Middle); Put(vh, p[at] + inward, Paper, Middle);
                Put(vh, p[at] + inward * (1f + 1.5f / len), new Color(PrintEdge.r, PrintEdge.g, PrintEdge.b, 0.85f), Middle);   // le bord de l'image imprimée : un filet plus sombre
                Put(vh, p[at] + inward * (1f + 3.2f / len), new Color(PrintEdge.r, PrintEdge.g, PrintEdge.b, 0f), Middle);
            }
            Strip(vh, start, count, 4);
        }

        /// <summary>Au bout d'une déchirure, la bande de papier s'arrête le long du bord voisin, sans dépasser. dir : de quel côté est ce voisin.</summary>
        private Vector2 Skew(int at, int dir, float wide)
        {
            Vector2[] p = _shape.edge; int n = p.Length;
            Vector2 along = (p[(at - dir * 4 + n * 4) % n] - p[at]).normalized, beside = Vector2.zero;
            for (int k = 1; k <= 4 && beside.magnitude < 18f; k++) beside = p[(at + dir * k + n * 4) % n] - p[at];
            beside = beside.normalized;
            float sin = Mathf.Abs(along.x * beside.y - along.y * beside.x);
            return beside * Mathf.Min(wide / Mathf.Max(0.3f, sin), wide * 2.4f);
        }

        // ---------------------------------------------------------------- l'adhésif

        private void DrawTape(VertexHelper vh)
        {
            // les deux bouts sont coupés en dents, comme sur le dévidoir
            const int teeth = 5; const float bite = 6f;
            var p = new List<Vector2>();
            for (int i = 0; i <= teeth * 2; i++) p.Add(new Vector2(i % 2 == 0 ? 0f : bite, TapeH * (1f - i / (teeth * 2f))));
            for (int i = 0; i <= teeth * 2; i++) p.Add(new Vector2(TapeW - (i % 2 == 0 ? 0f : bite), TapeH * i / (teeth * 2f)));
            Vector2[] edge = p.ToArray();
            Color glue = UiKit.Hex(0xeed489); glue.a = 0.86f * color.a;
            int half = teeth * 2 + 1, start = vh.currentVertCount;
            foreach (Vector2 q in edge) Put(vh, q, glue, Middle);
            for (int i = 0; i < half - 1; i++)   // d'un bout à l'autre, bande par bande
            {
                int a = start + i, b = start + i + 1, c = start + half * 2 - 1 - i, d = c - 1;
                vh.AddTriangle(a, b, d); vh.AddTriangle(a, d, c);
            }
            Color shine = UiKit.Hex(0xfff3c4); shine.a = 0.75f * color.a;
            Line(vh, new Vector2(bite + 5f, 9f), new Vector2(TapeW - bite - 5f, 9f), 4f, shine);
            Color ink = UiKit.Ink; ink.a = color.a;
            Stroke(vh, edge, 0, edge.Length, 3f, ink);
        }

        // ---------------------------------------------------------------- les outils

        private static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);

        private void Put(VertexHelper vh, Vector2 p, Color c, Vector2 uv) => vh.AddVert(new Vector3(_corner.x + p.x, _corner.y - p.y, 0f), c, uv);

        private void Fill(VertexHelper vh, Vector2[] p, int[] triangles, Color c)
        {
            int start = vh.currentVertCount;
            foreach (Vector2 q in p) Put(vh, q, c, Middle);
            for (int i = 0; i < triangles.Length; i += 3) vh.AddTriangle(start + triangles[i], start + triangles[i + 1], start + triangles[i + 2]);
        }

        private static void Strip(VertexHelper vh, int start, int steps, int across)
        {
            for (int k = 0; k < steps; k++)
                for (int e = 0; e < across - 1; e++)
                {
                    int v = start + k * across + e;
                    vh.AddTriangle(v, v + 1, v + across + 1); vh.AddTriangle(v, v + across + 1, v + across);
                }
        }

        /// <summary>La normale vers le dehors, à un point du tour ; dans un angle, assez longue pour que le trait garde sa largeur.</summary>
        private static Vector2 Out(Vector2[] p, int i)
        {
            int n = p.Length;
            Vector2 a = (p[i] - p[(i + n - 1) % n]).normalized, b = (p[(i + 1) % n] - p[i]).normalized, d = (a + b).normalized;
            if (d == Vector2.zero) d = b;
            return new Vector2(d.y, -d.x) / Mathf.Max(0.6f, Vector2.Dot(d, b));
        }

        /// <summary>Des pointillés cousus le long d'une ligne.</summary>
        private void Dashes(VertexHelper vh, Vector2[] p)
        {
            const float dash = 15f, gap = 11f;
            var inside = new Rect(8f, 8f, TornShapes.W - 16f, TornShapes.H - 16f);   // pas sur le bord crème
            Color c = UiKit.Ochre; c.a = 0.6f;
            float at = 0f;
            for (int i = 0; i + 1 < p.Length; i++)
            {
                float len = (p[i + 1] - p[i]).magnitude, k = at % (dash + gap);
                if (k < dash && inside.Contains(p[i]) && inside.Contains(p[i + 1])) Line(vh, p[i], Vector2.Lerp(p[i], p[i + 1], Mathf.Min(1f, (dash - k) / Mathf.Max(0.01f, len))), 3.4f, c);
                at += len;
            }
        }

        /// <summary>Un trait centré sur le contour, sur « count » bords à partir de « first » (tous : un trait fermé).</summary>
        private void Stroke(VertexHelper vh, Vector2[] p, int first, int count, float width, Color c)
        {
            int start = vh.currentVertCount, n = p.Length;
            Color clear = c; clear.a = 0f;
            float o = width * 0.5f + Soft, h = Mathf.Max(0f, width * 0.5f - Soft);
            for (int k = 0; k <= count; k++)
            {
                int i = (first + k) % n; Vector2 m = Out(p, i);
                Put(vh, p[i] + m * o, clear, Middle); Put(vh, p[i] + m * h, c, Middle); Put(vh, p[i] - m * h, c, Middle); Put(vh, p[i] - m * o, clear, Middle);
            }
            Strip(vh, start, count, 4);
        }

        /// <summary>Tout autour, la couleur fond vers le dehors sur « wide » points.</summary>
        private void Fade(VertexHelper vh, Vector2[] p, float wide, Color c)
        {
            int start = vh.currentVertCount, n = p.Length;
            Color clear = c; clear.a = 0f;
            for (int k = 0; k <= n; k++) { int i = k % n; Put(vh, p[i], c, Middle); Put(vh, p[i] + Out(p, i) * wide, clear, Middle); }
            Strip(vh, start, n, 2);
        }

        private void Line(VertexHelper vh, Vector2 a, Vector2 b, float width, Color c)
        {
            int start = vh.currentVertCount;
            Vector2 d = (b - a).normalized, m = new Vector2(d.y, -d.x); Color clear = c; clear.a = 0f;
            float o = width * 0.5f + Soft, h = Mathf.Max(0f, width * 0.5f - Soft);
            foreach (Vector2 q in new[] { a, b }) { Put(vh, q + m * o, clear, Middle); Put(vh, q + m * h, c, Middle); Put(vh, q - m * h, c, Middle); Put(vh, q - m * o, clear, Middle); }
            Strip(vh, start, 1, 4);
        }
    }
}
