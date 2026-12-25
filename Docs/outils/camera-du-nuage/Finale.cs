// L'image finale du jeu (Resources/Shaders/LivreImage.shader) : lueur des couleurs vives, contraste, dent du papier, grain, bords assombris. Mêmes formules, calculées huit points à la fois.
using System; using System.Collections.Generic; using System.Numerics; using System.Runtime.CompilerServices; using SkiaSharp; using UnityEngine; using V = System.Numerics.Vector<float>; using Vector4 = UnityEngine.Vector4;
public static class Finale
{
    static readonly SKColorSpace Lin = SKColorSpace.CreateSrgbLinear(), Srgb = SKColorSpace.CreateSrgb(); static float[] brut, quart, A, B, dent, bord, bruit, halo; static byte[] courbe; static SKBitmap sortie; static SKSurface petit; static int W, H; const int w = 240, h = 135;
    static float S(float a, float b, float x) { float t = Math.Clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }
    static float Hash(float x, float y) { float a = F(x * 0.1031f), b = F(y * 0.1031f), c = a, d = a * (b + 33.33f) + b * (c + 33.33f) + c * (a + 33.33f); a += d; b += d; c += d; return F((a + b) * c); } static float F(float v) => v - MathF.Floor(v);
    static float Noise(float x, float y) { float ix = MathF.Floor(x), iy = MathF.Floor(y), fx = x - ix, fy = y - iy; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy); float a = Hash(ix, iy) + (Hash(ix + 1, iy) - Hash(ix, iy)) * fx, b = Hash(ix, iy + 1) + (Hash(ix + 1, iy + 1) - Hash(ix, iy + 1)) * fx; return a + (b - a) * fy; }
    static void Prepare(int nw, int nh)
    {
        W = nw; H = nh; brut = new float[W * H * 4]; A = new float[w * h * 4]; B = new float[w * h * 4]; quart = new float[(W / 4) * (H / 4) * 4]; dent = new float[W * H + 8]; bord = new float[W * H + 8]; bruit = new float[W * H + 65536]; halo = new float[(W + 8) * 4]; sortie = new SKBitmap(new SKImageInfo(W, H, SKColorType.Rgba8888, SKAlphaType.Opaque, Srgb)); petit = SKSurface.Create(new SKImageInfo(W / 4, H / 4, SKColorType.RgbaF16, SKAlphaType.Premul, Lin));
        var alea = new System.Random(7); for (int i = 0; i < bruit.Length; i++) bruit[i] = (float)alea.NextDouble() - 0.5f;
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { float px = (x + 0.5f) * 1920f / W, py = 1080f - (y + 0.5f) * 1080f / H, u = px / 1920f, v = py / 1080f; dent[y * W + x] = S(0.62f, 0.95f, Noise(px * 0.55f, py * 0.55f) * 0.6f + Noise(px * 0.13f, py * 0.9f) * 0.4f); float dx = (u - 0.5f) * 1.9f, dy = (v - 0.5f) * 2f; bord[y * W + x] = S(0.75f, 1.45f, MathF.Sqrt(dx * dx + dy * dy)); }
        courbe = new byte[16385]; for (int i = 0; i <= 16384; i++) { float g = i / 16384f, l = g * g; float s = l <= 0.0031308f ? l * 12.92f : 1.055f * MathF.Pow(l, 1 / 2.4f) - 0.055f; courbe[i] = (byte)(Math.Clamp(s, 0, 1) * 255 + 0.5f); } // de la racine de la lumière à l'octet sRVB
    }
    /// <summary>L'image linéaire de l'écran, passée par les réglages du moment : une image prête à enregistrer.</summary>
    public static unsafe SKBitmap Image(SKImage src, Vector4 a, Vector4 b, Vector4 c, Vector4 choc, Vector4 ombre, Vector4 clair)
    {
        if (W != src.Width || H != src.Height) Prepare(src.Width, src.Height); fixed (float* p = brut) src.ReadPixels(new SKImageInfo(W, H, SKColorType.RgbaF32, SKAlphaType.Premul, Lin), (IntPtr)p, W * 16, 0, 0);
        int qw = W / 4, qh = H / 4; for (int y = 0; y < qh; y++) for (int x = 0; x < qw; x++) { float r = 0, g = 0, bl = 0; for (int j = 1; j < 3; j++) { int o = ((y * 4 + j) * W + x * 4 + 1) * 4; r += brut[o] + brut[o + 4]; g += brut[o + 1] + brut[o + 5]; bl += brut[o + 2] + brut[o + 6]; } r = Math.Clamp(r * 0.25f, 0, 1); g = Math.Clamp(g * 0.25f, 0, 1); bl = Math.Clamp(bl * 0.25f, 0, 1); float l = MathF.Sqrt(0.2126f * r + 0.7152f * g + 0.0722f * bl), mx = MathF.Max(r, MathF.Max(g, bl)), s = (mx - MathF.Min(r, MathF.Min(g, bl))) / MathF.Max(mx, 1e-3f), k = S(0.40f, 0.80f, MathF.Sqrt(mx)) * S(0.30f, 0.75f, s); int q = (y * qw + x) * 4; quart[q] = r * k; quart[q + 1] = g * k; quart[q + 2] = bl * k; quart[q + 3] = l; }
        Flou(quart, qw, qh, A, 1.5f / w, 0); Flou(A, w, h, B, 0, 1.5f / h); Flou(B, w, h, A, 3f / w, 0); Flou(A, w, h, B, 0, 3f / h);
        System.Threading.Tasks.Parallel.For(0, 1, _ => { }); byte* sortieP = (byte*)sortie.GetPixels(); int graine = (int)(Math.Abs(c.w) * 7919f) % 65000; var R = new float[W + 8]; var G = new float[W + 8]; var L = new float[W + 8]; var hr = new float[W + 8]; var hg = new float[W + 8]; var hb = new float[W + 8]; var ha = new float[W + 8]; var zr = new float[W + 8]; var zg = new float[W + 8]; var zb = new float[W + 8];
        V un = V.One, zero = V.Zero, demi = new V(0.5f), f3 = new V(3f), f2 = new V(2f); V St(float e0, float e1, V x) { V t = Vector.Min(un, Vector.Max(zero, (x - new V(e0)) * new V(1f / (e1 - e0)))); return t * t * (f3 - f2 * t); }
        for (int y = 0; y < H; y++)
        {
            float uvy = 1f - (y + 0.5f) / H; int li = y * W; bool tord = choc.w > 0f;
            for (int x = 0; x < W; x++)
            {
                float px = x, py = y; if (tord) { float uvx = (x + 0.5f) / W, dx = (uvx - choc.x) * 1.7777778f, dy = uvy - choc.y, r = MathF.Sqrt(dx * dx + dy * dy), q = (r - choc.z) / 0.07f, e = MathF.Exp(-q * q) * -q * choc.w; if (e != 0) { float m = e / MathF.Max(r, 1e-3f); px = x - dx * m / 1.7777778f * W; py = y + dy * m * H; } }
                if (px == x && py == y) { int o = (li + x) * 4; R[x] = brut[o]; G[x] = brut[o + 1]; L[x] = brut[o + 2]; } else Prends(brut, W, H, px, py, out R[x], out G[x], out L[x], out float _);
                float hx = (px + 0.5f) / W * w - 0.5f, hy = (py + 0.5f) / H * h - 0.5f; Prends(B, w, h, hx, hy, out hr[x], out hg[x], out hb[x], out ha[x]);
            }
            for (int x = 0; x < W; x += V.Count)
            {
                V r = Vector.Min(un, Vector.Max(zero, new V(R, x))), g = Vector.Min(un, Vector.Max(zero, new V(G, x))), l = Vector.Min(un, Vector.Max(zero, new V(L, x))), er = new V(hr, x), eg = new V(hg, x), eb = new V(hb, x), ea = new V(ha, x), rr = new V(R, x), rg = new V(G, x), rb = new V(L, x);
                V k = new V(a.x) * (un - St(0.18f, 0.46f, ea)); r = un - (un - r) * (un - Vector.Min(un, Vector.Max(zero, er * k))); g = un - (un - g) * (un - Vector.Min(un, Vector.Max(zero, eg * k))); l = un - (un - l) * (un - Vector.Min(un, Vector.Max(zero, eb * k)));
                V cm = Vector.Max(r, Vector.Max(g, l)), cs = (cm - Vector.Min(r, Vector.Min(g, l))) / Vector.Max(cm, new V(1e-3f)), hm = Vector.Max(er, Vector.Max(eg, eb)), t = Vector.Min(demi, Vector.Max(zero, hm * new V(c.y) * St(0.30f, 0.62f, ea) * (un - cs))), hq = hm + new V(0.02f); r *= un + ((er + new V(0.02f)) / hq - un) * t; g *= un + ((eg + new V(0.02f)) / hq - un) * t; l *= un + ((eb + new V(0.02f)) / hq - un) * t;
                r = Vector.SquareRoot(r); g = Vector.SquareRoot(g); l = Vector.SquareRoot(l); V Gris(V x1, V y1, V z1) => x1 * new V(0.299f) + y1 * new V(0.587f) + z1 * new V(0.114f); V lu = Gris(r, g, l), mx = Vector.Max(r, Vector.Max(g, l)), sat = (mx - Vector.Min(r, Vector.Min(g, l))) / Vector.Max(mx, new V(1e-3f)), sk = un + new V(a.y - 1f) * (un - new V(0.6f) * sat);
                V Cl(V v) => Vector.Min(un, Vector.Max(zero, v)); r = Cl(lu + (r - lu) * sk); g = Cl(lu + (g - lu) * sk); l = Cl(lu + (l - lu) * sk); V ct = new V(a.z); r += (r * r * (f3 - f2 * r) - r) * ct; g += (g * g * (f3 - f2 * g) - g) * ct; l += (l * l * (f3 - f2 * l) - l) * ct; lu = Gris(r, g, l);
                V sh = new V(b.z) * (un - lu) * (un - lu) * St(0f, 0.25f, lu + new V(0.12f)), hi = new V(b.z) * lu; r += new V(ombre.x - 0.5f) * sh; g += new V(ombre.y - 0.5f) * sh; l += new V(ombre.z - 0.5f) * sh; r *= un + new V(clair.x - 1f) * hi; g *= un + new V(clair.y - 1f) * hi; l *= un + new V(clair.z - 1f) * hi;
                r.CopyTo(zr, x); g.CopyTo(zg, x); l.CopyTo(zb, x); lu.CopyTo(ha, x);
            }
            if (b.w > 0f)
            {
                float ox = b.w / 1920f * W, oy = -b.w * 0.45f / 1080f * H; for (int x = 0; x < W; x++)
                {
                    float uvx = (x + 0.5f) / W, dx = (uvx - choc.x) * 1.7777778f, dy = uvy - choc.y, zone = MathF.Exp(-(dx * dx + dy * dy) / 0.16f); if (zone < 0.01f) continue; float Gr(float r, float g, float bl) => MathF.Sqrt(Math.Clamp(r, 0, 1)) * 0.299f + MathF.Sqrt(Math.Clamp(g, 0, 1)) * 0.587f + MathF.Sqrt(Math.Clamp(bl, 0, 1)) * 0.114f; float ici = Gr(R[x], G[x], L[x]); Prends(brut, W, H, x + ox, y + oy, out float r1, out float g1, out float b1, out _); Prends(brut, W, H, x - ox, y - oy, out float r2, out float g2, out float b2, out _); float q = Math.Clamp((ici - Gr(r1, g1, b1)) * 1.6f, 0, 1) * zone * 0.85f, s = Math.Clamp((ici - Gr(r2, g2, b2)) * 1.6f, 0, 1) * zone; s *= 0.85f * (1 - q / 0.85f);
                    zr[x] += (0.80f - zr[x]) * q; zg[x] += (0.24f - zg[x]) * q; zb[x] += (0.16f - zb[x]) * q; zr[x] += (0.15f - zr[x]) * s; zg[x] += (0.29f - zg[x]) * s; zb[x] += (0.62f - zb[x]) * s;
                }
            }
            for (int x = 0; x < W; x += V.Count) // les tableaux débordent de 8 : une largeur qui n'est pas un multiple de 8 est traitée jusqu'au bord
            {
                V r = new V(zr, x), g = new V(zg, x), l = new V(zb, x), lu = new V(ha, x); if (c.x != 0f) { V q = new V(c.x); r += (lu * new V(1.02f) - r) * q; g += (lu - g) * q; l += (lu * new V(0.96f) - l) * q; }
                V d = new V(dent, li + x) * new V(b.x) * (un - St(0.70f, 0.95f, lu)), gr = new V(bruit, li + x + graine) * new V(b.y), v = new V(bord, li + x) * new V(a.w); r = (r + d + gr) * (un - v * new V(0.8f)); g = (g + d * new V(0.95f) + gr) * (un - v); l = (l + d * new V(0.85f) + gr) * (un - v * new V(1.25f));
                r = Vector.Min(un, Vector.Max(zero, r)); g = Vector.Min(un, Vector.Max(zero, g)); l = Vector.Min(un, Vector.Max(zero, l)); if (c.z < 0.999f) { V q = new V(c.z), rr = new V(R, x), rg = new V(G, x), rb = new V(L, x); r = Vector.SquareRoot(Vector.Max(zero, rr + (r * r - rr) * q)); g = Vector.SquareRoot(Vector.Max(zero, rg + (g * g - rg) * q)); l = Vector.SquareRoot(Vector.Max(zero, rb + (l * l - rb) * q)); } r.CopyTo(zr, x); g.CopyTo(zg, x); l.CopyTo(zb, x);
            }
            byte* o1 = sortieP + y * sortie.RowBytes; for (int x = 0; x < W; x++) { o1[x * 4] = courbe[(int)(Math.Clamp(zr[x], 0f, 1f) * 16384f)]; o1[x * 4 + 1] = courbe[(int)(Math.Clamp(zg[x], 0f, 1f) * 16384f)]; o1[x * 4 + 2] = courbe[(int)(Math.Clamp(zb[x], 0f, 1f) * 16384f)]; o1[x * 4 + 3] = 255; }
        }
        return sortie;
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)] static void Prends(float[] s, int sw, int sh, float px, float py, out float r, out float g, out float b, out float a)
    {
        px = Math.Clamp(px, 0, sw - 1); py = Math.Clamp(py, 0, sh - 1); int x0 = (int)px, y0 = (int)py, x1 = Math.Min(sw - 1, x0 + 1), y1 = Math.Min(sh - 1, y0 + 1); float fx = px - x0, fy = py - y0, a0 = (1 - fx) * (1 - fy), a1 = fx * (1 - fy), a2 = (1 - fx) * fy, a3 = fx * fy; int p0 = (y0 * sw + x0) * 4, p1 = (y0 * sw + x1) * 4, p2 = (y1 * sw + x0) * 4, p3 = (y1 * sw + x1) * 4;
        r = s[p0] * a0 + s[p1] * a1 + s[p2] * a2 + s[p3] * a3; g = s[p0 + 1] * a0 + s[p1 + 1] * a1 + s[p2 + 1] * a2 + s[p3 + 1] * a3; b = s[p0 + 2] * a0 + s[p1 + 2] * a1 + s[p2 + 2] * a2 + s[p3 + 2] * a3; a = s[p0 + 3] * a0 + s[p1 + 3] * a1 + s[p2 + 3] * a2 + s[p3 + 3] * a3;
    }
    static readonly float[] K = { 0.2270270f, 0.1945946f, 0.1216216f, 0.0540541f, 0.0162162f };
    static void Flou(float[] s, int sw, int sh, float[] d, float dx, float dy)
    {
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float u = (x + 0.5f) / w, v = (y + 0.5f) / h, r = 0, g = 0, b = 0, a = 0; for (int i = -4; i <= 4; i++) { Prends(s, sw, sh, (u + dx * i) * sw - 0.5f, (v + dy * i) * sh - 0.5f, out float r1, out float g1, out float b1, out float a1); float k = K[Math.Abs(i)]; r += r1 * k; g += g1 * k; b += b1 * k; a += a1 * k; } int o = (y * w + x) * 4; d[o] = r; d[o + 1] = g; d[o + 2] = b; d[o + 3] = a; }
    }
}
