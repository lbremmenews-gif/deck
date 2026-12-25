// Les matières spéciales du jeu (carte à l'encre, ombre et rayons du Livre, papier, effets sur toute l'image), recalculées avec les mêmes formules.
using System; using System.Collections.Generic; using System.Linq; using SkiaSharp; using UnityEngine; using UnityEngine.UI;
public static class Encres
{
    static readonly Dictionary<string, SKRuntimeEffect> made = new Dictionary<string, SKRuntimeEffect>(); static SKRuntimeEffect Fx(string n, string src) { if (made.TryGetValue(n, out SKRuntimeEffect e)) return e; e = SKRuntimeEffect.CreateShader(src, out string err); if (e == null) Console.Error.WriteLine("!! encre " + n + " : " + err); return made[n] = e; }
    static readonly SKPaint P = new SKPaint(); static float F(Material m, string n, float d) => m.p.f.TryGetValue(Shader.PropertyToID(n), out float v) ? v : d; static float[] V(Material m, string n, float a, float b, float c, float d) => m.p.v.TryGetValue(Shader.PropertyToID(n), out Vector4 v) ? new[] { v.x, v.y, v.z, v.w } : new[] { a, b, c, d };
    public static float InkStep => MathF.Floor(Time.time * 12f) / 12f;
    public static bool Connue(Material m) { switch (m.shader.name) { case "Deck/CardInk": case "Deck/UI/LivreOmbre": case "Deck/UI/LivreRayons": case "Deck/PowerVfx": return true; default: if (!m.shader.name.StartsWith("UI/") && !m.shader.name.StartsWith("TextMeshPro") && Dit.Add(m.shader.name)) Console.Error.WriteLine("! matière inconnue : " + m.shader.name); return false; } } static readonly HashSet<string> Dit = new HashSet<string>();
    static readonly SKSamplingOptions Lisse = new SKSamplingOptions(SKFilterMode.Linear);
    public static void Poser(SKCanvas c, Graphic g, Material m, Rect r, Color ink, float alpha)
    {
        var uv = new SKMatrix(r.width, 0, r.x, 0, r.height, r.y, 0, 0, 1); P.Reset(); P.IsAntialias = false; float a = ink.a * alpha; if (a <= 0.0015f) return; SKRuntimeEffect fx; SKRuntimeEffectUniforms u; SKShader s;
        switch (m.shader.name)
        {
            case "Deck/CardInk":
            {
                Texture t = g.mainTexture ?? m.mainTexture; SKImage img = t?.Picture; if (img == null) return; fx = Fx("Carte", EncresTextes.Carte); if (fx == null) return; float cols = F(m, "_Cols", 1), rows = F(m, "_Rows", 1), eat = F(m, "_Eat", 0), frame = MathF.Floor(F(m, "_Frame", 0) + 0.5f), calme = MathF.Floor(InkStep * 4f + 0.001f); SKMatrix w = c.TotalMatrix; float big = MathF.Sqrt(w.ScaleX * w.ScaleX + w.SkewY * w.SkewY) * r.width; int taille = Math.Clamp((int)MathF.Ceiling(MathF.Log(Math.Max(big, 16f) * 1.04f) / MathF.Log(1.2f)), 16, 42);
                var cle = (img.Handle, frame, calme, taille, MathF.Round(eat * 400), F(m, "_Shadow", 0.55f)); if (!Cartes.TryGetValue(cle, out SKImage fait))
                {
                    int cw = (int)MathF.Pow(1.2f, taille), ch = (int)(cw * Math.Abs(r.height / r.width)); SKImage pic = Peintre.Reduit(img, img.Width / cols / Math.Max(1f, cw / 1.2f), img.Height / rows / Math.Max(1f, ch / 1.2f)); u = new SKRuntimeEffectUniforms(fx);
                    u["_ImgSize"] = new[] { (float)pic.Width, pic.Height }; u["_MainTex_ST"] = new[] { m.ST.x, m.ST.y, m.ST.z, m.ST.w }; u["_EatGlow"] = V(m, "_EatGlow", 0.35f, 0.75f, 1, 1); u["_Boil"] = F(m, "_Boil", 0.006f); u["_Eat"] = eat; u["_Shadow"] = F(m, "_Shadow", 0.55f); u["_Cols"] = cols; u["_Rows"] = rows; u["_Frame"] = frame; u["_MainTex_TexelSize"] = new[] { 1f / pic.Width, 1f / pic.Height, pic.Width, pic.Height }; u["_InkStep"] = InkStep; using (SKShader k = pic.ToShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp, Lisse)) { var kids = new SKRuntimeEffectChildren(fx); kids["_Img"] = k; fait = Feuille(fx, u, kids, cw, ch); }
                    if (Cartes.Count > 160) { foreach (SKImage v in Cartes.Values) v.Dispose(); Cartes.Clear(); } Cartes[cle] = fait;
                }
                Colle(c, fait, r, SKBlendMode.SrcOver, 1f, big < fait.Width * 0.98f ? new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.None) : Lisse); return;
            }
            case "Deck/UI/LivreOmbre": fx = Fx("Ombre", EncresTextes.Ombre); if (fx == null) return; u = new SKRuntimeEffectUniforms(fx); u["_Shade"] = V(m, "_Shade", 0.70f, 0.60f, 0.48f, 1); u["_Light"] = V(m, "_Light", 0.5f, 0.55f, 0.62f, 0.75f); u["_Aspect"] = F(m, "_Aspect", 1.7778f); u["_Heure"] = Time.time; u["_Ink"] = new[] { ink.r, ink.g, ink.b, a }; { using SKImage q = Feuille(fx, u, new SKRuntimeEffectChildren(fx), Math.Max(8, (int)(r.width / 4)), Math.Max(8, (int)(r.height / 4))); Colle(c, q, r, SKBlendMode.Modulate, 1f, Lisse); } return;
            case "Deck/UI/LivreRayons": fx = Fx("Rayons", EncresTextes.Rayons); if (fx == null) return; u = new SKRuntimeEffectUniforms(fx); u["_Gold"] = V(m, "_Gold", 0.95f, 0.80f, 0.45f, 1); u["_Source"] = V(m, "_Source", 0.5f, 0.35f, 0.9f, 7); u["_Aspect"] = F(m, "_Aspect", 1.7778f); u["_Heure"] = Time.time; u["_Ink"] = new[] { ink.r, ink.g, ink.b, a }; { using SKImage q = Feuille(fx, u, new SKRuntimeEffectChildren(fx), Math.Max(8, (int)(r.width / 4)), Math.Max(8, (int)(r.height / 4))); Colle(c, q, r, SKBlendMode.SrcOver, 1f, Lisse); } return;
            default: fx = Fx("Pouvoir", EncresTextes.Pouvoir); if (fx == null) return; u = new SKRuntimeEffectUniforms(fx); foreach (string n in new[] { "_Effect", "_Layer", "_T", "_Seed" }) u[n] = F(m, n, 0); u["_Extent"] = F(m, "_Extent", 1); u["_Heure"] = Time.time; u["_InkStep"] = InkStep; u["_Ink"] = new[] { ink.r, ink.g, ink.b, a }; s = fx.ToShader(u, new SKRuntimeEffectChildren(fx), uv); break;
        }
        P.Shader = s; c.DrawRect(new SKRect(r.x, r.y, r.xMax, r.yMax), P); P.Shader = null; P.BlendMode = SKBlendMode.SrcOver; s.Dispose();
    }
    static readonly Dictionary<(IntPtr, float, float, int, float, float), SKImage> Cartes = new Dictionary<(IntPtr, float, float, int, float, float), SKImage>(); static readonly Dictionary<(int, int), SKSurface> Tables = new Dictionary<(int, int), SKSurface>();
    /// <summary>Une matière dessinée à part, à la taille voulue (uv 0..1, origine en bas à gauche), puis collée sur l'image.</summary>
    static SKImage Feuille(SKRuntimeEffect fx, SKRuntimeEffectUniforms u, SKRuntimeEffectChildren kids, int w, int h)
    {
        if (!Tables.TryGetValue((w, h), out SKSurface f)) Tables[(w, h)] = f = SKSurface.Create(new SKImageInfo(w, h, SKColorType.RgbaF16, SKAlphaType.Premul, SKColorSpace.CreateSrgbLinear())); f.Canvas.Clear(SKColors.Transparent); using SKShader s = fx.ToShader(u, kids, new SKMatrix(w, 0, 0, 0, -h, h, 0, 0, 1)); using var p = new SKPaint { Shader = s, BlendMode = SKBlendMode.Src }; f.Canvas.DrawRect(0, 0, w, h, p); return f.Snapshot();
    }
    static void Colle(SKCanvas c, SKImage i, Rect r, SKBlendMode mode, float a, SKSamplingOptions lit) { using SKShader s = i.ToShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp, lit, new SKMatrix(r.width / i.Width, 0, r.x, 0, -r.height / i.Height, r.yMax, 0, 0, 1)); P.Reset(); P.IsAntialias = false; P.Shader = s; P.BlendMode = mode; P.ColorF = new SKColorF(1, 1, 1, a); c.DrawRect(new SKRect(r.x, r.y, r.xMax, r.yMax), P); P.Shader = null; P.BlendMode = SKBlendMode.SrcOver; }
    static SKImage papier; public static SKImage Papier(int w, int h, Material m) { if (papier != null) return papier; SKRuntimeEffect fx = Fx("Papier", EncresTextes.Papier); using var f = SKSurface.Create(new SKImageInfo(w, h, SKColorType.RgbaF16, SKAlphaType.Premul, SKColorSpace.CreateSrgbLinear())); var u = new SKRuntimeEffectUniforms(fx); u["_Scale"] = F(m, "_Scale", 1); u["_Vignette"] = F(m, "_Vignette", 0.55f); u["_Size"] = new[] { (float)w, h }; u["_InkStep"] = 0f; using var s = fx.ToShader(u, new SKRuntimeEffectChildren(fx)); P.Reset(); P.Shader = s; f.Canvas.DrawRect(0, 0, w, h, P); P.Shader = null; return papier = f.Snapshot(); }
    // ------------------------------------------------------------------ effets sur toute l'image : les réglages du moment, calculés par ImageFx, appliqués par Finale.cs
    static readonly System.Reflection.FieldInfo Mat = typeof(Deck.UI.ImageFx).GetField("_mat", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic); static Deck.UI.ImageFx fxi; static Vector4 V4(Material m, string n) => m.p.v.TryGetValue(Shader.PropertyToID(n), out Vector4 v) ? v : default;
    public static SKBitmap Livre(SKImage src)
    {
        if (fxi == null) fxi = UnityEngine.Object.FindFirstObjectByType<Deck.UI.ImageFx>(); if (fxi == null || Deck.UI.ImageFx.ForceLevel == 0 || !(Mat.GetValue(fxi) is Material m)) return null; return Finale.Image(src, V4(m, "_FxA"), V4(m, "_FxB"), V4(m, "_FxC"), V4(m, "_FxShock"), V4(m, "_FxShadow"), V4(m, "_FxLight"));
    }
}
