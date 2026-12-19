// Le curseur du jeu : la main d'un ange, l'index tendu, un œil rouge d'ange sur le dos de la main, qui sort d'un petit nuage
// (comme les As du tarot). Dessinée en couches séparées, pour l'animer dans Unity : main (le trait bout sur 3 variantes),
// iris (9 regards × 2 : normal / fixe), paupières (ouvert, mi-clos, fermé), rayons du survol, tache du clic.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;

public static class Curseur
{
    // Toile de dessin d'une image : 512 × 512, réduite à 128 × 128 (affichée vers 48 px en 1080p).
    public const int C = 512, Cell = 128, Cols = 8;
    public static float Rot = -24f;                 // le doigt pointe en haut à gauche
    public static float Scale = 0.94f;
    public static PointF Tip = new PointF(62, 34);  // la pointe (le point chaud) dans la toile
    public static float LW = 25f;                   // trait d'encre principal (≈ 2,3 px à l'écran)

    static PointF P(float x, float y) { return new PointF(x, y); }

    static Graphics Begin(Bitmap b, bool centered)
    {
        Graphics g = Plume.G(b);
        if (centered) g.TranslateTransform(C / 2f, C / 2f); else g.TranslateTransform(Tip.X, Tip.Y);
        g.RotateTransform(Rot);
        g.ScaleTransform(Scale, Scale);
        return g;
    }

    // ---------------------------------------------------------------- la main (repère local : pointe en (0, 0), doigt vers le haut)
    public static PointF EyeC = new PointF(66, 292);
    public static float EyeW = 56f, EyeH = 34f;

    /// <summary>La main sans l'iris : doigts repliés, pouce, main et index d'un seul trait, ongle, plis, blanc de l'œil, nuage du poignet.</summary>
    public static void Hand(Graphics g, int seed)
    {
        var r = new Plume.Rnd(seed);
        float lw = LW;
        // les trois doigts repliés et le pouce : des bosses qui dépassent de la main (dessinées d'abord, la main passe devant)
        Plume.Shape(g, r, Plume.Ell(72, 194, 29, 41, 14), Plume.FLESH, lw);
        Plume.Shape(g, r, Plume.Ell(112, 204, 27, 38, 14), Plume.FLESH, lw);
        Plume.Shape(g, r, Plume.Ell(146, 226, 22, 31, 12), Plume.FLESH, lw);
        Plume.Shape(g, r, Plume.Ell(-50, 268, 30, 40, 14), Plume.FLESH, lw);
        // la main et l'index, d'un seul trait
        PointF[] hand = {
            P(0, -2), P(22, 4), P(35, 22), P(39, 50), P(39, 120), P(41, 184),
            P(74, 196), P(112, 206), P(142, 222), P(156, 254), P(157, 298), P(146, 338),
            P(126, 364), P(112, 388), P(106, 420), P(16, 420), P(10, 388), P(-14, 348), P(-34, 300), P(-42, 248),
            P(-40, 184), P(-39, 120), P(-39, 50), P(-35, 22), P(-22, 4) };
        Plume.Shape(g, r, hand, Plume.FLESH, lw);
        // l'ongle de l'index
        Plume.Shape(g, r, new[] { P(-20, 52), P(-22, 26), P(-12, 12), P(0, 9), P(12, 12), P(22, 26), P(20, 52), P(0, 58) }, Plume.CREAM, 11f);
        // les plis des phalanges
        Plume.Line(g, r, new[] { P(-16, 114), P(-2, 108), P(14, 114) }, 9f, Plume.INK, 2f);
        Plume.Line(g, r, new[] { P(-18, 162), P(0, 156), P(16, 162) }, 9f, Plume.INK, 2f);
        // le blanc de l'œil (contour, iris et paupières sont des couches à part)
        using (GraphicsPath eye = EyePath(seed, 1f))
        using (var b = new SolidBrush(Plume.CREAM)) g.FillPath(b, eye);
        // le nuage du poignet : la main sort du ciel, comme les As du tarot
        var rc = new Plume.Rnd(seed + 77);
        PointF[] cloud = { P(-52, 446), P(-44, 414), P(-18, 400), P(8, 408), P(28, 388), P(62, 382), P(90, 396), P(116, 392), P(146, 406), P(160, 432),
                           P(150, 460), P(124, 470), P(104, 488), P(72, 492), P(46, 482), P(18, 490), P(-12, 484), P(-36, 474) };
        Plume.Shape(g, rc, cloud, Plume.CREAM, lw * 0.9f);
        Plume.Line(g, rc, new[] { P(-18, 452), P(10, 446), P(38, 452) }, 8f, Plume.INK, 2f);
        Plume.Line(g, rc, new[] { P(70, 458), P(98, 452), P(124, 458) }, 8f, Plume.INK, 2f);
    }

    public static GraphicsPath EyePath(int seed, float open)
    {
        var r = new Plume.Rnd(seed * 3 + 11);
        PointF[] a = Plume.AlmondPts(EyeW, EyeH, open);
        for (int i = 0; i < a.Length; i++) a[i] = new PointF(a[i].X + EyeC.X, a[i].Y + EyeC.Y);
        float oldStep = Plume.Step; Plume.Step = 18f;
        GraphicsPath p = Plume.PathOf(a, r, true, 3f);
        Plume.Step = oldStep;
        return p;
    }

    /// <summary>L'iris rouge et la pupille fendue, comme la pupille vivante de la couverture du Livre (Ui/livre_pupille) ;
    /// dx, dy : où il regarde (repère local) ; focus 1 : il fixe (fente plus fine, plus longue).</summary>
    public static readonly Color IrisRed = Plume.Hex("#d8392b"), IrisDeep = Plume.Hex("#7c1a12");
    public static void Iris(Graphics g, int seed, float dx, float dy, float focus)
    {
        Region old = g.Clip.Clone();
        using (GraphicsPath eye = EyePath(seed, 1f)) g.SetClip(eye, CombineMode.Intersect);
        var r = new Plume.Rnd(seed + 5);
        float ir = EyeH * 0.86f, cx = EyeC.X + dx, cy = EyeC.Y + dy;
        Plume.Blob(g, r, cx, cy, ir, ir * 1.03f, IrisRed, 8f);
        using (var pen = new Pen(Color.FromArgb(90, IrisDeep), 5f)) g.DrawEllipse(pen, cx - ir * 0.74f, cy - ir * 0.77f, ir * 1.48f, ir * 1.54f);
        // la fente : un losange noir (plus fin quand il fixe)
        float hw = ir * (0.25f - 0.11f * focus), hh = ir * (0.9f + 0.04f * focus);
        using (var b = new SolidBrush(Plume.INK)) g.FillPolygon(b, new[] { P(cx, cy - hh), P(cx + hw, cy), P(cx, cy + hh), P(cx - hw, cy) });
        using (var b = new SolidBrush(Color.FromArgb(225, Plume.CREAM))) g.FillEllipse(b, cx - ir * 0.52f, cy - ir * 0.6f, ir * 0.3f, ir * 0.3f);
        g.Clip = old;
    }

    /// <summary>Le contour de l'œil et la paupière : lid 0 ouvert, 1 mi-clos, 2 fermé.</summary>
    public static void Lid(Graphics g, int seed, int lid)
    {
        var r = new Plume.Rnd(seed + 9);
        using (GraphicsPath eye = EyePath(seed, 1f))
        {
            if (lid == 2)
            {
                // fermé, comme les yeux clos des cartes : l'amande disparaît sous la chair, il reste la paupière (un arc) et ses cils vers le bas
                using (var b = new SolidBrush(Plume.FLESH)) g.FillPath(b, eye);
                using (var pen = new Pen(Plume.FLESH, 16f)) g.DrawPath(pen, eye);
                PointF[] arc = { P(EyeC.X - EyeW * 0.95f, EyeC.Y - EyeH * 0.12f), P(EyeC.X - EyeW * 0.5f, EyeC.Y + EyeH * 0.32f), P(EyeC.X, EyeC.Y + EyeH * 0.44f),
                                 P(EyeC.X + EyeW * 0.5f, EyeC.Y + EyeH * 0.32f), P(EyeC.X + EyeW * 0.95f, EyeC.Y - EyeH * 0.12f) };
                Plume.Line(g, r, arc, 14f, Plume.INK, 1.5f);
                for (int i = 0; i < 4; i++)
                {
                    float t = 0.24f + i * 0.17f;
                    float px = EyeC.X - EyeW * 0.95f + 1.9f * EyeW * t, py = EyeC.Y - EyeH * 0.12f + EyeH * 0.56f * (float)Math.Sin(Math.PI * t);
                    float nx = (t - 0.5f) * 0.8f;
                    Plume.Line(g, r, new[] { P(px, py + 5), P(px + nx * 14f, py + 21f) }, 8f, Plume.INK, 1f);
                }
                return;
            }
            if (lid >= 1)
            {
                float y = lid == 1 ? EyeC.Y - EyeH * 0.12f : EyeC.Y + EyeH * 0.42f;
                Region old = g.Clip.Clone();
                g.SetClip(eye, CombineMode.Intersect);
                using (var b = new SolidBrush(Plume.FLESH))
                    g.FillPolygon(b, new[] { P(EyeC.X - EyeW * 1.3f, EyeC.Y - EyeH * 1.8f), P(EyeC.X + EyeW * 1.3f, EyeC.Y - EyeH * 1.8f),
                        P(EyeC.X + EyeW * 1.3f, y - EyeH * 0.12f), P(EyeC.X, y + EyeH * 0.2f), P(EyeC.X - EyeW * 1.3f, y - EyeH * 0.12f) });
                g.Clip = old;
                Plume.Line(g, r, new[] { P(EyeC.X - EyeW * 0.92f, y - EyeH * 0.06f), P(EyeC.X - EyeW * 0.45f, y + EyeH * 0.16f), P(EyeC.X + EyeW * 0.45f, y + EyeH * 0.16f), P(EyeC.X + EyeW * 0.92f, y - EyeH * 0.06f) }, 11f, Plume.INK, 2f);
            }
            using (Pen pen = Plume.InkPen(Plume.INK, 14f)) g.DrawPath(pen, eye);
            // les cils, comme l'œil de la couverture du Livre (quand l'œil est ouvert ou mi-clos)
            for (int i = 0; i < 5; i++)
            {
                float t = 0.2f + i * 0.15f;
                float px = EyeC.X - EyeW + 2 * EyeW * t, py = EyeC.Y - EyeH * (float)Math.Sin(Math.PI * t) * 0.92f;
                float nx = (t - 0.5f) * 0.9f, l = 15f + (float)Math.Sin(Math.PI * t) * 9f;
                Plume.Line(g, r, new[] { P(px, py - 4), P(px + nx * l, py - 4 - l) }, 8f, Plume.INK, 1f);
            }
        }
    }

    /// <summary>Survol d'une chose qu'on peut cliquer : des traits qui rayonnent du bout du doigt (cellule centrée sur la pointe).</summary>
    public static void Rays(Graphics g, int seed, bool red)
    {
        var r = new Plume.Rnd(seed + 31);
        for (int i = 0; i < 5; i++)
        {
            double a = (-90 - 70 + i * 35) * Math.PI / 180;
            float r0 = 72, r1 = 132 + (i % 2) * 26;
            Color c = red ? Plume.RED : (i % 2 == 0 ? Plume.INK : Plume.RED);
            Plume.Line(g, r, new[] { P((float)Math.Cos(a) * r0, 10 + (float)Math.Sin(a) * r0), P((float)Math.Cos(a) * r1, 10 + (float)Math.Sin(a) * r1) }, 19f, c, 3f);
        }
    }

    /// <summary>Clic : un anneau d'encre et des gouttes rouges qui éclatent autour du bout du doigt (k de 0 à 3).</summary>
    public static void Splash(Graphics g, int seed, int k)
    {
        var r = new Plume.Rnd(seed + 50 + k);
        float rad = 40 + k * 34;
        Plume.Shape(g, r, Plume.Ell(0, 6, rad, rad * 0.9f, 16), null, 20f - k * 4.5f);
        if (k <= 2)
            for (int i = 0; i < 7; i++)
            {
                double a = i * Math.PI * 2 / 7 + 0.4;
                float d = rad + 22 + k * 12;
                Plume.Blob(g, r, (float)Math.Cos(a) * d, 6 + (float)Math.Sin(a) * d, 12 - k * 3, 12 - k * 3, Plume.RED, 0f);
            }
    }

    // ---------------------------------------------------------------- couches et planches
    public static Bitmap Layer(Action<Graphics> draw, bool centered)
    {
        Bitmap b = Plume.NewBmp(C, C);
        using (Graphics g = Begin(b, centered)) draw(g);
        return b;
    }

    /// <summary>Les 8 directions du regard (écran : E, NE, N, NO, O, SO, S, SE) ramenées dans le repère de la main ; 0 : au centre.</summary>
    public static PointF Gaze(int d, float mag)
    {
        if (d == 0) return P(0, 0);
        double a = -(d - 1) * Math.PI / 4;              // écran : y vers le bas, E = 0, NE = -45°…
        double sx = Math.Cos(a), sy = Math.Sin(a);
        double t = -Rot * Math.PI / 180;               // repère écran → repère de la main (l'amande y est à plat)
        double lx = sx * Math.Cos(t) - sy * Math.Sin(t), ly = sx * Math.Sin(t) + sy * Math.Cos(t);
        return P((float)(lx * mag), (float)(ly * mag * 0.55f));
    }

    /// <summary>Toutes les cellules, dans l'ordre de la planche Resources/Ui/curseur_main.png (8 colonnes de 128 × 128).</summary>
    public static List<Bitmap> Cells(int seed)
    {
        var cells = new List<Bitmap>();
        for (int b = 0; b < 3; b++) { int s = seed + 1000 * b; cells.Add(Layer(g => Hand(g, s), false)); }                  // 0-2   main
        for (int f = 0; f < 2; f++)
            for (int d = 0; d < 9; d++) { PointF o = Gaze(d, 22f); float fo = f; cells.Add(Layer(g => Iris(g, seed, o.X, o.Y, fo), false)); } // 3-20 iris
        for (int lid = 0; lid < 3; lid++)
            for (int b = 0; b < 3; b++) { int s = seed + 1000 * b; int l = lid; cells.Add(Layer(g => Lid(g, s, l), false)); }        // 21-29 paupières
        for (int red = 0; red < 2; red++)
            for (int b = 0; b < 3; b++) { int s = seed + 1000 * b; bool rr = red == 1; cells.Add(Layer(g => Rays(g, s, rr), true)); } // 30-35 rayons
        for (int k = 0; k < 4; k++) { int kk = k; cells.Add(Layer(g => Splash(g, seed, kk), true)); }                                // 36-39 tache
        return cells;
    }

    public static void Atlas(string path, int seed)
    {
        List<Bitmap> cells = Cells(seed);
        int rows = (cells.Count + Cols - 1) / Cols;
        Bitmap sheet = Plume.NewBmp(Cols * Cell, rows * Cell);
        using (Graphics g = Graphics.FromImage(sheet))
        {
            g.CompositingMode = CompositingMode.SourceCopy;
            for (int i = 0; i < cells.Count; i++)
                using (Bitmap small = Plume.Down(cells[i], Cell, Cell)) g.DrawImageUnscaled(small, (i % Cols) * Cell, (i / Cols) * Cell);
        }
        Plume.Save(sheet, path);
        sheet.Dispose();
        foreach (Bitmap b in cells) b.Dispose();
    }

    /// <summary>Essai composé (toutes les couches) pour juger le dessin : regard d, paupière lid, rayons, tache.</summary>
    public static Bitmap Composite(int seed, int boil, int d, float focus, int lid, int rays, int splash)
    {
        Bitmap o = Layer(g => { Hand(g, seed + 1000 * boil); PointF q = Gaze(d, 22f); Iris(g, seed, q.X, q.Y, focus); Lid(g, seed + 1000 * boil, lid); }, false);
        if (rays >= 0 || splash >= 0)
        {
            Bitmap c = Layer(g => { if (rays >= 0) Rays(g, seed + 1000 * boil, rays == 1); if (splash >= 0) Splash(g, seed, splash); }, true);
            using (Graphics g = Graphics.FromImage(o)) g.DrawImage(c, Tip.X - C / 2f, Tip.Y - C / 2f, C, C);
            c.Dispose();
        }
        return o;
    }

    /// <summary>Planche d'essai : grand, puis à la taille réelle sur une capture du jeu (et agrandi × 3 sans lissage).</summary>
    public static void Sheet(string outDir, string shot, int seed)
    {
        Directory.CreateDirectory(outDir);
        var big = new List<Bitmap> {
            Composite(seed, 0, 0, 0, 0, -1, -1), Composite(seed, 1, 1, 0, 0, -1, -1), Composite(seed, 2, 3, 1, 0, 0, -1), Composite(seed, 0, 0, 1, 0, 1, -1),
            Composite(seed, 1, 0, 0, 1, -1, -1), Composite(seed, 2, 0, 0, 2, -1, -1), Composite(seed, 0, 5, 0, 0, -1, 0), Composite(seed, 1, 0, 0, 0, -1, 2) };
        using (var sheet = new Bitmap(4 * C, 2 * C))
        {
            using (Graphics g = Graphics.FromImage(sheet))
            {
                g.Clear(Plume.Hex("#cdc3ad"));
                for (int i = 0; i < big.Count; i++) g.DrawImage(big[i], (i % 4) * C, (i / 4) * C, C, C);
                using (var pen = new Pen(Color.FromArgb(160, 0, 120, 255), 2))
                    for (int i = 0; i < big.Count; i++) { float x = (i % 4) * C + Tip.X, y = (i / 4) * C + Tip.Y; g.DrawLine(pen, x - 10, y, x + 10, y); g.DrawLine(pen, x, y - 10, x, y + 10); }
            }
            sheet.Save(Path.Combine(outDir, "essai_grand.png"));
        }
        using (var bg = (Bitmap)Image.FromFile(shot))
        using (var crop = new Bitmap(640, 270))
        {
            using (Graphics g = Graphics.FromImage(crop))
            {
                g.DrawImage(bg, new Rectangle(0, 0, 640, 270), new Rectangle(1100, 330, 640, 270), GraphicsUnit.Pixel);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                for (int i = 0; i < big.Count; i++)
                    using (Bitmap small = Plume.Down(big[i], 128, 128))
                    {
                        g.DrawImage(small, 20 + i * 78, 40, 48, 48);
                        g.DrawImage(small, 20 + i * 78, 150, 64, 64);
                    }
            }
            crop.Save(Path.Combine(outDir, "essai_taille.png"));
            using (var zoom = new Bitmap(640 * 3, 270 * 3))
            {
                using (Graphics g = Graphics.FromImage(zoom)) { g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half; g.DrawImage(crop, 0, 0, 640 * 3, 270 * 3); }
                zoom.Save(Path.Combine(outDir, "essai_taille_x3.png"));
            }
        }
        foreach (Bitmap b in big) b.Dispose();
    }
}
