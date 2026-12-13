// L'icône du jeu : le soleil de la couverture du Livre (Docs/maquette-vfx/livremenu.js, coverArt) avec son œil vivant
// (la pupille rouge fendue de Ui/livre_pupille). Grandes tailles : 24 rayons or et rouge, l'anneau d'or, le disque de nuit, l'amande
// crème et ses cils, la pupille. Petites tailles (48 et moins) : redessinées plus simples et plus épaisses pour rester lisibles.
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;

public static class Icone
{
    static readonly Color GOLD = Plume.Hex("#e0ac35"), DEEP = Plume.Hex("#23407a"), RED = Plume.Hex("#c2412b");
    static readonly Color IRIS = Plume.Hex("#d8392b"), IRIS_DEEP = Plume.Hex("#7c1a12");
    static PointF P(float x, float y) { return new PointF(x, y); }

    static PointF[] Circ(float cx, float cy, float rad, int n)
    {
        var pts = new PointF[n];
        for (int i = 0; i < n; i++) { double a = Math.PI * 2 * i / n; pts[i] = P(cx + (float)Math.Cos(a) * rad, cy + (float)Math.Sin(a) * rad); }
        return pts;
    }

    /// <summary>Dessine l'emblème sur une toile carrée de côté s. simple : version des petites tailles.</summary>
    public static void Draw(Graphics g, float s, bool simple, bool tiny, int outPx)
    {
        var r = new Plume.Rnd(660);
        float c = s / 2f, k = s / 560f;              // rayons longs : 276 → la toile fait ~ 2 × 280
        float oldAmp = Plume.Amp; Plume.Amp = Plume.Amp * k * (simple ? 0.5f : 1f);
        float oldStep = Plume.Step; Plume.Step = Math.Max(6f, 26f * k);
        float lw = simple ? (tiny ? 1.05f : 1.35f) * s / outPx : 5f * k * 2.2f;    // petites tailles : un trait d'encre d'environ 1 px
        if (!tiny)
        {
            int n = simple ? 12 : 24;
            for (int i = 0; i < n; i++)
            {
                double a = Math.PI * 2 * i / n - Math.PI / 2, wv = simple ? 0.14 : 0.07;
                float l = (i % 2 == 1 ? 248 : 276) * k, r0 = 196 * k;
                if (simple) l = (i % 2 == 1 ? 256 : 278) * k;
                var tri = new[] { P(c + (float)Math.Cos(a - wv) * r0, c + (float)Math.Sin(a - wv) * r0), P(c + (float)Math.Cos(a) * l, c + (float)Math.Sin(a) * l), P(c + (float)Math.Cos(a + wv) * r0, c + (float)Math.Sin(a + wv) * r0) };
                Plume.Shape(g, r, tri, i % 2 == 1 ? RED : GOLD, lw * 0.8f);
            }
        }
        float ring = (tiny ? 272 : simple ? 216 : 200) * k, disc = (tiny ? 200 : simple ? 174 : 172) * k;
        Plume.Shape(g, r, Circ(c, c, ring, 24), GOLD, lw);
        Plume.Shape(g, r, Circ(c, c, disc, 24), DEEP, lw * 0.9f);
        // l'amande crème et ses cils
        float sc = tiny ? 1.42f : simple ? 1.1f : 1f;
        float ew = 128 * k * sc, eh = 70 * k * sc;
        var top = new PointF[13]; var bot = new PointF[11];
        for (int i = 0; i <= 12; i++) { float t = i / 12f; double a = Math.PI * t; top[i] = P(c - ew + 2 * ew * t, c - (float)Math.Sin(a) * eh); }
        for (int i = 1; i <= 11; i++) { float t = i / 12f; double a = Math.PI * t; bot[i - 1] = P(c + ew - 2 * ew * t, c + (float)Math.Sin(a) * eh * 0.9f); }
        if (!simple)
            for (int i = 1; i < 8; i++)
            {
                float t = i / 8f; double a = Math.PI * t; float px = c - ew + 2 * ew * t, py = c - (float)Math.Sin(a) * eh, nx = (t - 0.5f) * 0.9f, l = (20 + (float)Math.Sin(a) * 12) * k;
                Plume.Line(g, r, new[] { P(px, py - 3 * k), P(px + nx * l, py - l) }, 4.5f * k * 2.2f, Plume.INK, 0.5f);
            }
        var almond = new PointF[24];
        Array.Copy(top, almond, 13); Array.Copy(bot, 0, almond, 13, 11);
        Plume.Shape(g, r, almond, Plume.CREAM, lw * (simple ? 1f : 1.1f));
        // la pupille vivante : iris rouge, anneau sombre, fente, reflet (coupée par l'amande)
        Region old = g.Clip.Clone();
        using (GraphicsPath ap = new GraphicsPath()) { ap.AddPolygon(almond); g.SetClip(ap, CombineMode.Intersect); }
        float ir = 54 * k * sc * (simple ? 1.1f : 1f);
        Plume.Blob(g, r, c, c, ir, ir * 1.04f, IRIS, simple ? 0f : lw * 0.6f);
        if (!simple) using (var pen = new Pen(Color.FromArgb(90, IRIS_DEEP), 3f * k * 2.2f)) g.DrawEllipse(pen, c - ir * 0.74f, c - ir * 0.77f, ir * 1.48f, ir * 1.54f);
        float hw = ir * (simple ? 0.3f : 0.24f), hh = ir * 0.92f;
        using (var b = new SolidBrush(Plume.INK)) g.FillPolygon(b, new[] { P(c, c - hh), P(c + hw, c), P(c, c + hh), P(c - hw, c) });
        if (!tiny) using (var b = new SolidBrush(Color.FromArgb(225, Plume.CREAM))) g.FillEllipse(b, c - ir * 0.52f, c - ir * 0.62f, ir * 0.3f, ir * 0.3f);
        g.Clip = old;
        // le contour de l'amande repassé par-dessus la pupille
        using (GraphicsPath ap = Plume.PathOf(almond, new Plume.Rnd(7), true, 0f))
        using (Pen pen = Plume.InkPen(Plume.INK, lw * (simple ? 1f : 1.1f))) g.DrawPath(pen, ap);
        Plume.Amp = oldAmp; Plume.Step = oldStep;
    }

    /// <summary>Une taille : dessinée 4 à 8 fois plus grande, puis réduite proprement.</summary>
    public static Bitmap Make(int size)
    {
        bool simple = size <= 64, tiny = size <= 32;
        int big = Math.Max(1024, size * 8);
        Bitmap b = Plume.NewBmp(big, big);
        using (Graphics g = Plume.G(b)) Draw(g, big, simple, tiny, size);
        if (big == size) return b;
        Bitmap d = Plume.Down(b, size, size);
        b.Dispose();
        return d;
    }

    public static void All(string dir)
    {
        Directory.CreateDirectory(dir);
        foreach (int s in new[] { 1024, 512, 256, 128, 64, 48, 32, 16 })
            using (Bitmap b = Make(s)) Plume.Save(b, Path.Combine(dir, "icone_" + s + ".png"));
    }

    /// <summary>Planche pour juger : toutes les tailles en vrai, sur fond clair puis sombre (et agrandies × 4 sans lissage).</summary>
    public static void Sheet(string dir, string outPath)
    {
        int[] sizes = { 256, 128, 64, 48, 32, 16 };
        using (var sheet = new Bitmap(1400, 700))
        {
            using (Graphics g = Graphics.FromImage(sheet))
            {
                g.Clear(Plume.Hex("#f3f3f3"));
                using (var dark = new SolidBrush(Plume.Hex("#202020"))) g.FillRectangle(dark, 0, 350, 1400, 350);
                for (int row = 0; row < 2; row++)
                {
                    float x = 20;
                    foreach (int s in sizes)
                    {
                        using (var img = (Bitmap)Image.FromFile(Path.Combine(dir, "icone_" + s + ".png")))
                        {
                            g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                            g.DrawImage(img, x, row * 350 + 30, s, s);
                            if (s <= 48) g.DrawImage(img, x, row * 350 + 30 + s + 20, s * 4, s * 4);
                        }
                        x += Math.Max(s, s <= 48 ? s * 4 : s) + 30;
                    }
                }
            }
            sheet.Save(outPath);
        }
    }
}
