// Kit de dessin à l'encre (même esprit que Docs/maquette-vfx/cards.js) en C# 5 / System.Drawing,
// pour dessiner le curseur et l'icône du jeu sur ce PC sans Node ni Python.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

public static class Plume
{
    public static readonly Color INK = Hex("#15131a"), CREAM = Hex("#efe4c8"), RED = Hex("#c2412b"), BLUE = Hex("#2b4f8f"),
        YELLOW = Hex("#e0ac35"), FLESH = Hex("#eac39a"), GREEN = Hex("#4f7d55"), FLESH_DK = Hex("#cf9a6c"), PAPER = Hex("#f1e7cf"),
        HOT = Hex("#c2412b"), GREY = Hex("#45424d");
    public static Color Hex(string h) { return ColorTranslator.FromHtml(h); }

    public sealed class Rnd
    {
        int s;
        public Rnd(int seed) { s = Math.Abs(seed) % 2147483646 + 1; }
        public float N() { s = (int)((long)s * 16807 % 2147483647); return s / 2147483647f; }
    }

    /// <summary>Tremblement du trait (unités de dessin) et pas entre deux points tremblés.</summary>
    public static float Amp = 6f, Step = 26f, Tension = 0.35f;

    public static PointF P(float x, float y) { return new PointF(x, y); }

    public static PointF[] Wob(PointF[] pts, Rnd r, bool closed, float amp)
    {
        var o = new List<PointF>();
        int n = pts.Length, segs = closed ? n : n - 1;
        for (int i = 0; i < segs; i++)
        {
            PointF a = pts[i], b = pts[(i + 1) % n];
            float len = (float)Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y));
            int steps = Math.Max(1, (int)Math.Round(len / Step));
            for (int k = 0; k <= steps; k++)
            {
                if (k == steps && (closed || i < segs - 1)) continue;
                float t = k / (float)steps;
                float j = (k == 0 && i == 0 && !closed) || (k == steps && !closed) ? 0.35f : 1f; // bouts d'un trait ouvert : moins de tremblement
                o.Add(new PointF(a.X + (b.X - a.X) * t + (r.N() - 0.5f) * amp * j, a.Y + (b.Y - a.Y) * t + (r.N() - 0.5f) * amp * j));
            }
        }
        if (o.Count < 2) o.AddRange(pts);
        return o.ToArray();
    }

    public static GraphicsPath PathOf(PointF[] pts, Rnd r, bool closed, float amp)
    {
        PointF[] w = Wob(pts, r, closed, amp);
        var p = new GraphicsPath();
        if (closed) p.AddClosedCurve(w, Tension); else p.AddCurve(w, Tension);
        return p;
    }

    public static Pen InkPen(Color c, float lw)
    {
        var pen = new Pen(c, lw);
        pen.LineJoin = LineJoin.Round; pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
        return pen;
    }

    public static void Shape(Graphics g, Rnd r, PointF[] pts, Color? fill, float lw)
    {
        Shape(g, r, pts, fill, lw, true, Amp);
    }

    public static void Shape(Graphics g, Rnd r, PointF[] pts, Color? fill, float lw, bool closed, float amp)
    {
        using (GraphicsPath p = PathOf(pts, r, closed, amp))
        {
            if (fill.HasValue) using (var b = new SolidBrush(fill.Value)) g.FillPath(b, p);
            if (lw > 0) using (Pen pen = InkPen(INK, lw)) g.DrawPath(pen, p);
        }
    }

    public static void Line(Graphics g, Rnd r, PointF[] pts, float lw, Color c, float amp)
    {
        using (GraphicsPath p = PathOf(pts, r, false, amp))
        using (Pen pen = InkPen(c, lw)) g.DrawPath(pen, p);
    }

    public static PointF[] Ell(float cx, float cy, float rx, float ry, int n, float a0, float a1)
    {
        var pts = new PointF[n];
        for (int i = 0; i < n; i++)
        {
            double a = a0 + (a1 - a0) * i / n;
            pts[i] = new PointF(cx + (float)Math.Cos(a) * rx, cy + (float)Math.Sin(a) * ry);
        }
        return pts;
    }

    public static PointF[] Ell(float cx, float cy, float rx, float ry, int n) { return Ell(cx, cy, rx, ry, n, 0f, (float)(Math.PI * 2)); }

    public static void Blob(Graphics g, Rnd r, float cx, float cy, float rx, float ry, Color? fill, float lw)
    {
        Shape(g, r, Ell(cx, cy, rx, ry, Math.Max(10, (int)((rx + ry) / 6))), fill, lw);
    }

    /// <summary>Un membre : trait d'encre épais, puis la couleur par-dessus (comme limb() des cartes).</summary>
    public static void Limb(Graphics g, Rnd r, PointF[] pts, float lw, float ink, Color c)
    {
        Rnd r2 = new Rnd((int)(r.N() * 100000));
        Line(g, r2, pts, lw + 2 * ink, INK, Amp * 0.5f);
        r2 = new Rnd((int)(r.N() * 100000));
        Line(g, r2, pts, lw, c, Amp * 0.3f);
    }

    /// <summary>Les points d'une amande (œil) de demi-largeur w, demi-hauteur h, ouverture k.</summary>
    public static PointF[] AlmondPts(float w, float h, float k)
    {
        return new[] { P(-w, 0), P(-w * 0.55f, -h * 0.8f * k), P(0, -h * k), P(w * 0.55f, -h * 0.8f * k), P(w, 0), P(w * 0.55f, h * 0.8f * k), P(0, h * k), P(-w * 0.55f, h * 0.8f * k) };
    }

    public static Bitmap NewBmp(int w, int h)
    {
        var b = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
        using (Graphics g = Graphics.FromImage(b)) g.Clear(Color.Transparent);
        return b;
    }

    public static Graphics G(Bitmap b)
    {
        Graphics g = Graphics.FromImage(b);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.CompositingQuality = CompositingQuality.HighQuality;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        return g;
    }

    /// <summary>Réduit une image (dessinée en grand) à la taille voulue, proprement.</summary>
    public static Bitmap Down(Bitmap src, int w, int h)
    {
        // en deux fois si le rapport est grand : le bicubique de GDI+ lisse mieux
        Bitmap cur = src;
        while (cur.Width / 2 >= w * 1.0f && cur.Width > w * 2)
        {
            Bitmap half = NewBmp(cur.Width / 2, cur.Height / 2);
            using (Graphics g = G(half)) { g.CompositingMode = CompositingMode.SourceCopy; g.DrawImage(cur, new Rectangle(0, 0, half.Width, half.Height), 0, 0, cur.Width, cur.Height, GraphicsUnit.Pixel, Wrap()); }
            if (cur != src) cur.Dispose();
            cur = half;
        }
        Bitmap o = NewBmp(w, h);
        using (Graphics g = G(o)) { g.CompositingMode = CompositingMode.SourceCopy; g.DrawImage(cur, new Rectangle(0, 0, w, h), 0, 0, cur.Width, cur.Height, GraphicsUnit.Pixel, Wrap()); }
        if (cur != src) cur.Dispose();
        return o;
    }

    static ImageAttributes Wrap() { var ia = new ImageAttributes(); ia.SetWrapMode(WrapMode.TileFlipXY); return ia; }

    public static void Save(Bitmap b, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        // repasse en ARGB non prémultiplié pour le PNG
        using (var o = new Bitmap(b.Width, b.Height, PixelFormat.Format32bppArgb))
        {
            using (Graphics g = Graphics.FromImage(o)) { g.Clear(Color.Transparent); g.CompositingMode = CompositingMode.SourceCopy; g.DrawImageUnscaled(b, 0, 0); }
            o.Save(path, ImageFormat.Png);
        }
    }
}
