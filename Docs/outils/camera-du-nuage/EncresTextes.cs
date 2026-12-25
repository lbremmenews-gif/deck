// Les shaders du jeu (Shaders/*.shader, Resources/Shaders/*.shader), traduits une fois pour Skia.
public static class EncresTextes {
public const string Carte = @"uniform shader _Img; uniform float2 _ImgSize; uniform float4 _MainTex_ST; uniform float4 _EatGlow; uniform float _Boil, _Eat, _Shadow, _Cols, _Rows, _Frame; uniform float4 _MainTex_TexelSize;





const float3 INK_BLACK = float3(0.070, 0.066, 0.090);
const float3 INK_PAPER = float3(0.925, 0.885, 0.790);
const float3 INK_RED = float3(0.760, 0.255, 0.170);
const float3 INK_BLUE = float3(0.170, 0.310, 0.560);
const float3 INK_GOLD = float3(0.880, 0.675, 0.210);
const float INK_PI = 3.14159265;

uniform float _InkStep;

float InkHash(float2 p)
{
    p = fract(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return fract(p.x * p.y);
}

float InkHash1(float n) { return fract(sin(n * 127.1) * 43758.5453); }

float InkNoise(float2 p)
{
    float2 i = floor(p), f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    return mix(mix(InkHash(i), InkHash(i + float2(1, 0)), f.x), mix(InkHash(i + float2(0, 1)), InkHash(i + float2(1, 1)), f.x), f.y);
}

float InkFbm(float2 p)
{
    float a = 0.5, s = 0.0;
    for (int i = 0; i < 5; i++) { s += a * InkNoise(p); p = p * 2.03 + 17.1; a *= 0.5; }
    return s;
}

float2 InkRotate(float2 p, float a)
{
    float c = cos(a), s = sin(a);
    return float2(c * p.x - s * p.y, s * p.x + c * p.y);
}

float InkBox(float2 p, float2 b, float r)
{
    float2 q = abs(p) - b + r;
    return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;
}

float InkSegment(float2 p, float2 a, float2 b, out float h)
{
    float2 pa = p - a, ba = b - a;
    h = saturate(dot(pa, ba) / dot(ba, ba));
    return length(pa - ba * h);
}

float InkEase(float x) { x = saturate(x); return 1.0 - pow(1.0 - x, 3.0); }

float InkStep(float e0, float e1, float x)
{
    float t = saturate((x - e0) / (e1 - e0));
    return t * t * (3.0 - 2.0 * t);
}

float InkPaperTooth(float2 p) { return 0.55 * InkFbm(p * 90.0) + 0.45 * InkNoise(p * float2(260.0, 40.0)); }

float3 InkPaperColor(float2 p, float2 pixel)
{
    float fib = InkNoise(p * float2(30.0, 220.0) + 3.0) * 0.5 + InkNoise(p * float2(240.0, 26.0)) * 0.5;
    float stain = InkFbm(p * 1.7 + 4.0);
    float3 c = INK_PAPER * (0.93 + 0.09 * fib) * (0.90 + 0.16 * stain);
    c *= 1.0 - 0.10 * InkStep(0.55, 0.9, InkFbm(p * 4.0 + 9.0));
    c -= 0.035 * InkHash(pixel + _InkStep * 91.7);
    return c;
}

float InkBlot(float2 p, float radius, float seed, out float edge)
{
    float d = length(p);
    float2 w = p * 2.2 + seed;
    float warp = InkFbm(w + InkFbm(w * 2.0) * 1.5);

    float2 dir = p / max(d, 1e-4);
    float fingers = pow(InkNoise(dir * 5.0 + float2(seed, seed * 3.0)), 2.0) * 0.38 + InkNoise(dir * 17.0 + float2(d * 3.0 + seed, 0.0)) * 0.10;
    float r = radius * (0.62 + fingers + warp * 0.45);
    edge = r - d;
    return InkStep(0.0, 0.012, edge);
}

float InkHatch(float2 p, float ang, float freq, float value)
{
    float2 q = InkRotate(p, ang);
    float l = abs(fract(q.y * freq + 0.04 * sin(q.x * 40.0)) - 0.5) * 2.0;
    return InkStep(value, value - 0.25, l);
}




float3 InkLinearToSRGB(float3 c)
{
    c = max(c, 0.0);
    return mix(1.055 * pow(c, float3(1.0 / 2.4)) - 0.055, c * 12.92, step(c, float3(0.0031308)));
}

float3 InkSRGBToLinear(float3 c)
{
    return mix(pow(max(c, float3(0.0)) + 0.055, float3(2.4)) / pow(1.055, 2.4), c / 12.92, step(c, float3(0.04045)));
}

float3 InkFromTexture(float3 c)
{

    return InkLinearToSRGB(c);

}

float3 InkToOutput(float3 c)
{

    return InkSRGBToLinear(saturate(c));

}

float2 InkBoil(float2 p, float freq, float amount)
{
    return p + (float2(InkNoise(p * freq + _InkStep * 13.0), InkNoise(p * freq + 30.0 + _InkStep * 13.0)) - 0.5) * amount;
}



float3 Prendre(float2 t) { float4 c = _Img.eval(float2(t.x * _ImgSize.x, (1.0 - t.y) * _ImgSize.y)); return c.a > 0.0 ? c.rgb / c.a : float3(0.0); }
float Burn(float2 q, float2 hs, float eat)
            {
                float n = InkFbm(q * 5.0 + 7.0) * 0.7 + (q.y / hs.y * 0.5 + 0.5) * 0.9;
                return n - eat * 0.80;
            }

float4 Frag(float2 iuv)
            {

                const float2 hs = float2(0.40, 0.625);
                float2 q = (iuv * 2.0 - 1.0) * hs * 1.2;

                float calmStep = floor(_InkStep * 4.0 + 0.001) / 4.0;
                q = q + (float2(InkNoise(q * 6.0 + calmStep * 13.0), InkNoise(q * 6.0 + 30.0 + calmStep * 13.0)) - 0.5) * 0.004;
                float tooth = InkPaperTooth(q);

                float2 qs = q - float2(0.035, -0.045);
                float shadowBurn = _Eat > 0.0 ? InkStep(-0.02, 0.02, Burn(qs, hs, _Eat)) : 1.0;
                float shadow = _Shadow * shadowBurn * InkStep(0.05, -0.02, InkBox(qs, hs, 0.03)) * step(0.33, tooth + 0.1 * InkNoise(q * 50.0));

                float d = InkBox(q, hs, 0.03) + (InkFbm(q * 30.0) - 0.5) * 0.008;
                float mask = InkStep(0.004, -0.004, d);
                float2 cuv = q / hs * 0.5 + 0.5;
                cuv += (float2(InkNoise(cuv * 22.0 + calmStep * 37.0), InkNoise(cuv * 22.0 + 50.0 + calmStep * 37.0)) - 0.5) * _Boil * 0.6;
                cuv = clamp(cuv, 0.002, 0.998);
                float2 tuv = cuv * _MainTex_ST.xy + _MainTex_ST.zw;
                if (_Cols > 1.5 || _Rows > 1.5)
                {

                    float cols = max(_Cols, 1.0), rows = max(_Rows, 1.0);
                    float f = clamp(floor(_Frame + 0.5), 0.0, cols * rows - 1.0);
                    float cx = f - cols * floor(f / cols);
                    float cy = floor(f / cols);
                    float2 cellMin = float2(cx / cols, 1.0 - (cy + 1.0) / rows);
                    float2 cellMax = cellMin + float2(1.0 / cols, 1.0 / rows);
                    float2 inset = 0.5 * _MainTex_TexelSize.xy; // un demi-texel : les images voisines ne bavent pas
                    tuv = mix(cellMin + inset, cellMax - inset, cuv);
                }
                float3 cc = InkFromTexture(Prendre(tuv));
                cc = cc * (0.90 + 0.14 * tooth) - 0.03 * InkHash(iuv * float2(480.0, 750.0) + calmStep * 3.3);

                if (_Eat > 0.0)
                {
                    float b = Burn(q, hs, _Eat);
                    float burn = InkStep(-0.02, 0.02, b);
                    float glow = InkStep(0.16, 0.02, b) * burn;
                    float charred = InkStep(0.30, 0.10, b) * burn;
                    cc = mix(cc, INK_BLACK, charred * 0.85);
                    cc = mix(cc, _EatGlow.rgb, glow * 0.9);
                    mask *= burn;
                }

                float3 col = mix(INK_BLACK, cc, mask);
                float alpha = max(mask, shadow * (1.0 - mask));
                return float4(InkToOutput(col), alpha);
            }

half4 main(float2 uv) { float4 c = Frag(uv); return half4(half3(c.rgb * c.a), half(c.a)); }";
public const string Papier = @"uniform float _Scale, _Vignette; uniform float2 _Size;





const float3 INK_BLACK = float3(0.070, 0.066, 0.090);
const float3 INK_PAPER = float3(0.925, 0.885, 0.790);
const float3 INK_RED = float3(0.760, 0.255, 0.170);
const float3 INK_BLUE = float3(0.170, 0.310, 0.560);
const float3 INK_GOLD = float3(0.880, 0.675, 0.210);
const float INK_PI = 3.14159265;

uniform float _InkStep;

float InkHash(float2 p)
{
    p = fract(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return fract(p.x * p.y);
}

float InkHash1(float n) { return fract(sin(n * 127.1) * 43758.5453); }

float InkNoise(float2 p)
{
    float2 i = floor(p), f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    return mix(mix(InkHash(i), InkHash(i + float2(1, 0)), f.x), mix(InkHash(i + float2(0, 1)), InkHash(i + float2(1, 1)), f.x), f.y);
}

float InkFbm(float2 p)
{
    float a = 0.5, s = 0.0;
    for (int i = 0; i < 5; i++) { s += a * InkNoise(p); p = p * 2.03 + 17.1; a *= 0.5; }
    return s;
}

float2 InkRotate(float2 p, float a)
{
    float c = cos(a), s = sin(a);
    return float2(c * p.x - s * p.y, s * p.x + c * p.y);
}

float InkBox(float2 p, float2 b, float r)
{
    float2 q = abs(p) - b + r;
    return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;
}

float InkSegment(float2 p, float2 a, float2 b, out float h)
{
    float2 pa = p - a, ba = b - a;
    h = saturate(dot(pa, ba) / dot(ba, ba));
    return length(pa - ba * h);
}

float InkEase(float x) { x = saturate(x); return 1.0 - pow(1.0 - x, 3.0); }

float InkStep(float e0, float e1, float x)
{
    float t = saturate((x - e0) / (e1 - e0));
    return t * t * (3.0 - 2.0 * t);
}

float InkPaperTooth(float2 p) { return 0.55 * InkFbm(p * 90.0) + 0.45 * InkNoise(p * float2(260.0, 40.0)); }

float3 InkPaperColor(float2 p, float2 pixel)
{
    float fib = InkNoise(p * float2(30.0, 220.0) + 3.0) * 0.5 + InkNoise(p * float2(240.0, 26.0)) * 0.5;
    float stain = InkFbm(p * 1.7 + 4.0);
    float3 c = INK_PAPER * (0.93 + 0.09 * fib) * (0.90 + 0.16 * stain);
    c *= 1.0 - 0.10 * InkStep(0.55, 0.9, InkFbm(p * 4.0 + 9.0));
    c -= 0.035 * InkHash(pixel + _InkStep * 91.7);
    return c;
}

float InkBlot(float2 p, float radius, float seed, out float edge)
{
    float d = length(p);
    float2 w = p * 2.2 + seed;
    float warp = InkFbm(w + InkFbm(w * 2.0) * 1.5);

    float2 dir = p / max(d, 1e-4);
    float fingers = pow(InkNoise(dir * 5.0 + float2(seed, seed * 3.0)), 2.0) * 0.38 + InkNoise(dir * 17.0 + float2(d * 3.0 + seed, 0.0)) * 0.10;
    float r = radius * (0.62 + fingers + warp * 0.45);
    edge = r - d;
    return InkStep(0.0, 0.012, edge);
}

float InkHatch(float2 p, float ang, float freq, float value)
{
    float2 q = InkRotate(p, ang);
    float l = abs(fract(q.y * freq + 0.04 * sin(q.x * 40.0)) - 0.5) * 2.0;
    return InkStep(value, value - 0.25, l);
}




float3 InkLinearToSRGB(float3 c)
{
    c = max(c, 0.0);
    return mix(1.055 * pow(c, float3(1.0 / 2.4)) - 0.055, c * 12.92, step(c, float3(0.0031308)));
}

float3 InkSRGBToLinear(float3 c)
{
    return mix(pow(max(c, float3(0.0)) + 0.055, float3(2.4)) / pow(1.055, 2.4), c / 12.92, step(c, float3(0.04045)));
}

float3 InkFromTexture(float3 c)
{

    return InkLinearToSRGB(c);

}

float3 InkToOutput(float3 c)
{

    return InkSRGBToLinear(saturate(c));

}

float2 InkBoil(float2 p, float freq, float amount)
{
    return p + (float2(InkNoise(p * freq + _InkStep * 13.0), InkNoise(p * freq + 30.0 + _InkStep * 13.0)) - 0.5) * amount;
}


float4 Frag(float2 iuv, float2 world, float2 px)
            {
                float2 p = world * 0.25 * _Scale;
                float3 col = InkPaperColor(p, px);
                float tooth = InkPaperTooth(p);
                float2 c = iuv * 2.0 - 1.0;
                float v = InkStep(0.75, 1.45, length(c * float2(0.95, 1.0)));
                col = mix(col, INK_BLACK, v * _Vignette * step(0.25, tooth + 0.35 * v));
                return float4(InkToOutput(col), 1.0);
            }

half4 main(float2 xy) { float2 uv = float2(xy.x / _Size.x, 1.0 - xy.y / _Size.y); return half4(Frag((uv - 0.5) / 1.15 + 0.5, (uv - 0.5) * float2(17.7778, 10.0), xy)); }";
public const string Pouvoir = @"uniform float _Effect, _Layer, _T, _Seed, _Extent, _Heure; uniform float4 _Ink;





const float3 INK_BLACK = float3(0.070, 0.066, 0.090);
const float3 INK_PAPER = float3(0.925, 0.885, 0.790);
const float3 INK_RED = float3(0.760, 0.255, 0.170);
const float3 INK_BLUE = float3(0.170, 0.310, 0.560);
const float3 INK_GOLD = float3(0.880, 0.675, 0.210);
const float INK_PI = 3.14159265;

uniform float _InkStep;

float InkHash(float2 p)
{
    p = fract(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return fract(p.x * p.y);
}

float InkHash1(float n) { return fract(sin(n * 127.1) * 43758.5453); }

float InkNoise(float2 p)
{
    float2 i = floor(p), f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    return mix(mix(InkHash(i), InkHash(i + float2(1, 0)), f.x), mix(InkHash(i + float2(0, 1)), InkHash(i + float2(1, 1)), f.x), f.y);
}

float InkFbm(float2 p)
{
    float a = 0.5, s = 0.0;
    for (int i = 0; i < 5; i++) { s += a * InkNoise(p); p = p * 2.03 + 17.1; a *= 0.5; }
    return s;
}

float2 InkRotate(float2 p, float a)
{
    float c = cos(a), s = sin(a);
    return float2(c * p.x - s * p.y, s * p.x + c * p.y);
}

float InkBox(float2 p, float2 b, float r)
{
    float2 q = abs(p) - b + r;
    return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;
}

float InkSegment(float2 p, float2 a, float2 b, out float h)
{
    float2 pa = p - a, ba = b - a;
    h = saturate(dot(pa, ba) / dot(ba, ba));
    return length(pa - ba * h);
}

float InkEase(float x) { x = saturate(x); return 1.0 - pow(1.0 - x, 3.0); }

float InkStep(float e0, float e1, float x)
{
    float t = saturate((x - e0) / (e1 - e0));
    return t * t * (3.0 - 2.0 * t);
}

float InkPaperTooth(float2 p) { return 0.55 * InkFbm(p * 90.0) + 0.45 * InkNoise(p * float2(260.0, 40.0)); }

float3 InkPaperColor(float2 p, float2 pixel)
{
    float fib = InkNoise(p * float2(30.0, 220.0) + 3.0) * 0.5 + InkNoise(p * float2(240.0, 26.0)) * 0.5;
    float stain = InkFbm(p * 1.7 + 4.0);
    float3 c = INK_PAPER * (0.93 + 0.09 * fib) * (0.90 + 0.16 * stain);
    c *= 1.0 - 0.10 * InkStep(0.55, 0.9, InkFbm(p * 4.0 + 9.0));
    c -= 0.035 * InkHash(pixel + _InkStep * 91.7);
    return c;
}

float InkBlot(float2 p, float radius, float seed, out float edge)
{
    float d = length(p);
    float2 w = p * 2.2 + seed;
    float warp = InkFbm(w + InkFbm(w * 2.0) * 1.5);

    float2 dir = p / max(d, 1e-4);
    float fingers = pow(InkNoise(dir * 5.0 + float2(seed, seed * 3.0)), 2.0) * 0.38 + InkNoise(dir * 17.0 + float2(d * 3.0 + seed, 0.0)) * 0.10;
    float r = radius * (0.62 + fingers + warp * 0.45);
    edge = r - d;
    return InkStep(0.0, 0.012, edge);
}

float InkHatch(float2 p, float ang, float freq, float value)
{
    float2 q = InkRotate(p, ang);
    float l = abs(fract(q.y * freq + 0.04 * sin(q.x * 40.0)) - 0.5) * 2.0;
    return InkStep(value, value - 0.25, l);
}




float3 InkLinearToSRGB(float3 c)
{
    c = max(c, 0.0);
    return mix(1.055 * pow(c, float3(1.0 / 2.4)) - 0.055, c * 12.92, step(c, float3(0.0031308)));
}

float3 InkSRGBToLinear(float3 c)
{
    return mix(pow(max(c, float3(0.0)) + 0.055, float3(2.4)) / pow(1.055, 2.4), c / 12.92, step(c, float3(0.04045)));
}

float3 InkFromTexture(float3 c)
{

    return InkLinearToSRGB(c);

}

float3 InkToOutput(float3 c)
{

    return InkSRGBToLinear(saturate(c));

}

float2 InkBoil(float2 p, float freq, float amount)
{
    return p + (float2(InkNoise(p * freq + _InkStep * 13.0), InkNoise(p * freq + 30.0 + _InkStep * 13.0)) - 0.5) * amount;
}


void Claws(float2 p, float t, float tooth, out float4 back, out float4 front)
            {
                float off = InkStep(2.9, 3.7, t);
                float hit = exp(-max(t - 0.95, 0.0) * 6.0) * step(0.95, t);
                float a = 0.0, core = 0.0;
                for (int i = 0; i < 3; i++)
                {
                    float fi = float(i);
                    float2 A = float2(-0.78 + fi * 0.16, 0.74 - fi * 0.10), B = float2(0.50 + fi * 0.16, -0.70 - fi * 0.06);
                    float2 centre = (A + B) * 0.5;
                    float along = abs(dot(normalize(B - A), p - centre)) / (length(B - A) * 0.5);
                    float2 pp = p + float2(0.16, 0.12) * (1.0 - along * along) * 0.5;
                    float h;
                    float d = InkSegment(pp, A, B, h);
                    float sweep = InkEase((t - 0.9 - fi * 0.09) / 0.22);
                    float w = 0.085 * sin(INK_PI * h) * (0.7 + 0.5 * InkNoise(float2(h * 9.0, fi)));
                    float visible = step(0.004, w) * step(h, sweep) * step(0.001, sweep);
                    float body = InkStep(w, w * 0.35, d) * visible;
                    float tex = InkStep(0.30 + off * 0.75, 0.62 + off * 0.75, tooth + body * 0.38 + 0.25 * InkNoise(float2(h * 60.0, d * 8.0 + fi)));
                    a = max(a, body * tex);
                    core = max(core, InkStep(w * 0.22, 0.0, d) * visible * (1.0 - off));
                }
                float dust = 0.0;
                for (int k = 0; k < 26; k++)
                {
                    float fk = float(k);
                    float born = 0.95 + InkHash1(fk * 1.7) * 0.3, life = saturate((t - born) / 1.6);
                    float2 o = float2(-0.6 + 1.3 * InkHash1(fk * 3.3), 0.6 - 1.3 * InkHash1(fk * 3.3) + (InkHash1(fk * 9.1) - 0.5) * 0.3);
                    float2 v = float2(0.5 + InkHash1(fk * 4.4) * 0.6, -0.3 + InkHash1(fk * 5.5) * 0.5);
                    float2 pos = o + v * InkEase(life) * 0.55 + float2(0.0, -0.25 * life * life);
                    float s = 0.012 + 0.02 * InkHash1(fk * 6.6);
                    dust += InkStep(s, s * 0.3, length(p - pos)) * step(0.0001, life) * (1.0 - life);
                }
                front.rgb = mix(INK_BLACK, INK_RED * 0.9, core * 0.85);
                front.a = saturate(max(a, dust * step(0.35, tooth + 0.2)));
                back = float4(INK_BLACK, 0.22 * hit * InkStep(0.9, 0.2, length(p)) * step(0.4, tooth));
            }

            void InkShield(float2 p, float t, float tooth, float seed, out float4 back, out float4 front)
            {
                float on = InkEase((t - 0.8) / 0.5), off = InkStep(2.9, 3.7, t);
                float edge;
                float m = InkBlot(p + float2(0.0, 0.05), 0.98 * on, 3.0 + seed, edge);
                float dry = InkStep(0.0, 1.0, off * 1.25 - (InkFbm(p * 5.0) - 0.2));
                m *= 1.0 - dry;
                float wet = 0.80 + 0.20 * InkStep(0.10, 0.0, edge) + 0.10 * InkFbm(p * 7.0);
                float scratch = InkHatch(p, 0.6, 30.0, 0.22 + 0.12 * InkNoise(p * 3.0)) * InkStep(0.10, 0.30, edge) * InkStep(0.62, 0.40, edge) * 0.7;
                back.rgb = mix(INK_BLACK, INK_PAPER * 0.9, scratch);
                back.a = m * wet;
                float sp = 0.0;
                for (int i = 0; i < 18; i++)
                {
                    float fi = float(i);
                    float a = InkHash1(fi + seed) * 6.283, r = 0.80 + 0.30 * InkHash1(fi * 2.3);
                    float2 c = float2(cos(a), sin(a)) * r * on;
                    sp += InkStep(0.03 * InkHash1(fi * 5.0) + 0.008, 0.004, length(p - c));
                }
                back.a = max(back.a, saturate(sp) * on * (1.0 - dry));

                float ring = abs(length(p * float2(1.0, 0.92) - float2(0.0, -0.04)) - (0.74 + 0.012 * sin(_InkStep * 20.0)) + 0.02 * (InkFbm(p * 4.0 + _InkStep) - 0.5));
                float shieldOn = InkEase((t - 1.5) / 0.5) * (1.0 - off);
                float ang = atan(p.y, p.x);
                float fromTop = abs(ang - INK_PI * 0.5 + (ang < -INK_PI * 0.5 ? 2.0 * INK_PI : 0.0)) / INK_PI;
                float reveal = step(fromTop, shieldOn);
                float ringLine = InkStep(0.035, 0.012, ring) * step(0.42, tooth + 0.25);
                float ticks = InkStep(0.09, 0.07, ring) * InkHatch(p, ang + 1.57, 18.0, 0.45);
                front.rgb = mix(INK_GOLD * 0.95, INK_BLACK, ringLine);
                front.a = max(ringLine, ticks * 0.9) * reveal * shieldOn;
            }

            void Rays(float2 p, float t, float tooth, out float4 back, out float4 front)
            {
                float on = InkEase((t - 0.8) / 0.5), off = InkStep(2.9, 3.7, t);
                float lift = on * (1.0 - off);
                float spin = floor(_InkStep * 6.0) / 6.0;
                float2 q = p - float2(0.0, 0.04);
                float d = length(q), a = atan(q.y, q.x) + spin * 0.25;
                float n = 24.0;
                float k = a / (2.0 * INK_PI) * n;
                float idx = floor(k);
                float f = abs(fract(k) - 0.5) * 2.0;
                float even = step(mod(abs(idx), 2.0), 0.5);
                float len = mix(0.95, 1.25, even) * InkEase((t - 0.85 - InkHash1(idx) * 0.25) / 0.45) * (1.0 - off);
                float along = 1.0 - d / max(len, 0.001);
                float inside = step(d, len) * step(0.3, d);
                float wedge = InkStep(along, along - 0.08, f * 1.05 + 0.02) * inside;
                float engr = InkHatch(q, a + 1.5708, 34.0, 0.55 - 0.3 * d / max(len, 0.001));
                float3 rc = mix(INK_RED, INK_GOLD, even);
                back.rgb = mix(rc, INK_BLACK, engr * 0.85);
                back.a = wedge * (0.92 - 0.25 * step(tooth, 0.25));
                float outline = InkStep(0.03, 0.0, abs(f * 1.05 + 0.02 - along)) * inside;
                back.rgb = mix(back.rgb, INK_BLACK, outline);
                back.a = max(back.a, outline * 0.9 * step(0.001, len));
                float glow = 0.25 * lift * InkStep(1.3, 0.2, d);
                back.rgb = mix(INK_GOLD, back.rgb, saturate(back.a / max(back.a + glow, 0.001)));
                back.a = max(back.a, glow);

                float dots = 0.0;
                for (int i = 0; i < 16; i++)
                {
                    float aa = float(i) / 16.0 * 6.283 - spin * 0.4;
                    float2 c = float2(cos(aa), sin(aa)) * 0.80 * lift + float2(0.0, 0.04);
                    dots += InkStep(0.03, 0.018, length(p - c));
                }
                front.rgb = INK_BLACK;
                front.a = saturate(dots) * lift * step(0.3, tooth + 0.15);
            }

            void Venom(float2 p, float t, float tooth, float seed, out float4 back, out float4 front)
            {
                float on = InkEase((t - 0.8) / 0.5), off = InkStep(2.9, 3.7, t);
                float d = length(p), a = atan(p.y, p.x);
                float spiral = sin(a * 3.0 + log(d + 0.05) * 7.0 - _Heure * 1.6 + 2.0 * InkFbm(p * 2.5 + seed));
                float sv = spiral + 0.7 * InkFbm(p * 6.0 + 3.0) + 0.25 * InkFbm(p * 22.0);
                float band = InkStep(0.78, 0.86, sv);
                float reach = InkStep(1.25 * on, 1.25 * on - 0.35, d) * step(0.001, on);
                float dry = InkStep(0.0, 1.0, off * 1.3 - InkFbm(p * 4.0 + 1.0) * 0.6);
                float wetEdge = InkStep(1.25, 0.86, sv);
                back.rgb = mix(INK_BLUE * 1.05, INK_BLUE * 0.45, wetEdge * 0.8) * (0.85 + 0.3 * InkFbm(p * 9.0));
                back.a = band * reach * (1.0 - dry) * 0.96;

                float drips = 0.0;
                for (int i = 0; i < 7; i++)
                {
                    float fi = float(i);
                    float x = -0.36 + fi * 0.12 + (InkHash1(fi * 2.2) - 0.5) * 0.05;
                    float L = (0.12 + 0.30 * InkHash1(fi * 3.1)) * InkEase((t - 1.1 - InkHash1(fi) * 0.6) / 1.2) * (1.0 - off);
                    float w = 0.016 + 0.012 * InkHash1(fi * 4.0);
                    float body = InkStep(w, w * 0.5, abs(p.x - x - 0.006 * sin(p.y * 30.0))) * step(-0.66 - L, p.y) * step(p.y, -0.6);
                    float tip = InkStep(w * 1.9, w * 1.0, length(p - float2(x, -0.66 - L)));
                    drips = max(drips, max(body, tip) * step(0.002, L));
                }

                float eat = InkEase((t - 1.3) / 1.3) * (1.0 - InkStep(2.9, 3.6, t));
                float ash = 0.0;
                for (int k = 0; k < 22; k++)
                {
                    float fk = float(k);
                    float2 o = float2((InkHash1(fk * 1.3) - 0.5) * 0.8, -0.2 - 0.5 * InkHash1(fk * 2.9));
                    float life = fract(t * 0.5 + InkHash1(fk * 7.0));
                    float2 pos = o + float2(0.06 * sin(life * 9.0 + fk), -0.5 * life);
                    ash += InkStep(0.016, 0.006, length(p - pos)) * (1.0 - life);
                }
                float ashA = saturate(ash) * eat * 0.8;
                front.rgb = mix(INK_BLUE * 0.6, INK_BLACK, saturate(ashA / max(ashA + drips, 0.001)));
                front.a = max(drips, ashA);
            }

float4 Frag(float2 iuv)
            {
                
                float effect = _Effect;
                float layer = _Layer;
                float t = _T;
                float seed = _Seed;


                float2 q = (iuv * 2.0 - 1.0) * max(_Extent, 1.0);
                float edge = 1.0 - smoothstep(max(_Extent, 1.0) - 0.25, max(_Extent, 1.0), max(abs(q.x), abs(q.y)));
                float2 p = InkBoil(q, 6.0, 0.008);
                float tooth = InkPaperTooth(p);
                float4 back = float4(0.0), front = float4(0.0);
                if (effect < 0.5) Claws(p, t, tooth, back, front);
                else if (effect < 1.5) InkShield(p, t, tooth, seed, back, front);
                else if (effect < 2.5) Rays(p, t, tooth, back, front);
                else Venom(p, t, tooth, seed, back, front);

                float4 c = layer < 0.5 ? back : front;
                c.rgb *= 0.92 + 0.12 * tooth; // l'encre garde le grain du papier
                c.a = saturate(c.a) * edge;
                c.rgb = InkToOutput(c.rgb);
                return float4(c);
            }

half4 main(float2 uv) { float4 c = Frag(uv); return half4(half3(c.rgb * c.a), half(c.a)) * half(_Ink.a); }";
public const string Ombre = @"uniform float4 _Shade, _Light, _Ink; uniform float _Aspect, _Heure;
float4 Frag(float2 iuv)
            {
                float t = _Heure;
                float2 uv = iuv;

                float2 q = (uv - 0.5) * float2(1.0, 1.0 / _Aspect) * 2.0;
                float d = length(q * float2(1.0, 1.55));
                float vig = smoothstep(0.55, 1.25, d);

                float2 c = _Light.xy + 0.012 * float2(sin(t * 0.61), cos(t * 0.47));
                float flick = 0.94 + 0.06 * (0.5 * sin(t * 7.3) + 0.3 * sin(t * 12.9 + 1.7) + 0.2 * sin(t * 3.1 + 0.4));
                float2 lq = (uv - c) * float2(_Aspect, 1.0);
                float pool = (1.0 - smoothstep(_Light.z * 0.25, _Light.z, length(lq))) * flick;
                float shade = saturate(vig * (1.0 - pool * _Light.w) + (1.0 - pool) * 0.18);
                float3 col = mix(float3(1.0), _Shade.rgb, shade * _Ink.a);
                return float4(col, 1);
            }

half4 main(float2 uv) { return half4(Frag(uv)); }";
public const string Rayons = @"uniform float4 _Gold, _Source, _Ink; uniform float _Aspect, _Heure;
float hash(float n) { return fract(sin(n * 127.1) * 43758.5453); }

float4 Frag(float2 iuv)
            {
                float t = _Heure;

                float2 p = float2((iuv.x - _Source.x) * _Aspect, (1.0 + _Source.y) - iuv.y);
                float ang = atan(p.x, p.y);                 // 0 : droit vers le bas
                float spread = _Source.z;
                float a = ang / spread;                      // -0,5 .. 0,5 dans l'éventail
                float n = _Source.w;
                float sum = 0.0;
                for (int k = 0; k < 9; k++)
                {
                    if (float(k) >= n) break;
                    float base = (float(k) + 0.5) / n - 0.5;
                    float drift = 0.035 * sin(t * (0.11 + 0.05 * hash(float(k))) + hash(float(k) + 3.0) * 6.28);
                    float w = 0.018 + 0.03 * hash(float(k) + 7.0);
                    float beam = 1.0 - smoothstep(0.0, w, abs(a - base - drift));
                    float breath = 0.55 + 0.45 * sin(t * (0.23 + 0.1 * hash(float(k) + 11.0)) + hash(float(k) + 5.0) * 6.28);
                    sum += beam * breath * (0.5 + 0.5 * hash(float(k) + 13.0));
                }

                float fall = smoothstep(0.92, 0.25, (1.0 - iuv.y)) ;
                float inside = 1.0 - smoothstep(0.45, 0.6, abs(a));
                float alpha = saturate(sum) * fall * inside * _Ink.a * 0.36;
                return float4(_Gold.rgb, alpha);
            }

half4 main(float2 uv) { float4 c = Frag(uv); return half4(half3(c.rgb * c.a), half(c.a)); }";
public const string Image = @"uniform shader _Src, _Halo; uniform float2 _Size; uniform float4 _FxA, _FxB, _FxC, _FxShock, _FxShadow, _FxLight;
float4 FxSrc(float2 uv) { return _Src.eval(float2(uv.x * _Size.x, (1.0 - uv.y) * _Size.y)); }
float FxHash(float2 p) { float3 q = fract(p.xyx * 0.1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
        float FxNoise(float2 p)
        {
            float2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f);
            return mix(mix(FxHash(i), FxHash(i + float2(1, 0)), f.x), mix(FxHash(i + float2(0, 1)), FxHash(i + float2(1, 1)), f.x), f.y);
        }
        float FxGrey(float3 c) { return dot(c, float3(0.299, 0.587, 0.114)); }

        float4 Final(float2 itex)
        {
            float2 uv = itex, p = uv;
            float2 asp = float2(16.0 / 9.0, 1.0);
            float2 d = (uv - _FxShock.xy) * asp; float r = length(d);
            if (_FxShock.w > 0.0)
            {
                float x = (r - _FxShock.z) / 0.07;
                p -= d / max(r, 1e-3) / asp * (exp(-x * x) * -x * _FxShock.w);
            }
            float3 raw = FxSrc(p).rgb;
            float3 c = saturate(raw);
            float4 h = _Halo.eval(float2(p.x * 240.0, (1.0 - p.y) * 135.0));

            float3 hal = saturate(h.rgb * _FxA.x * (1.0 - smoothstep(0.18, 0.46, h.a)));
            c = 1.0 - (1.0 - c) * (1.0 - hal);
            float cm = max(c.r, max(c.g, c.b)), cs = (cm - min(c.r, min(c.g, c.b))) / max(cm, 1e-3);
            float hm = max(h.r, max(h.g, h.b));
            c *= mix(float3(1, 1, 1), (h.rgb + 0.02) / (hm + 0.02), clamp(hm * _FxC.y * smoothstep(0.30, 0.62, h.a) * (1.0 - cs), 0.0, 0.5));

            float3 g = sqrt(c); float l = FxGrey(g);
            float mx = max(g.r, max(g.g, g.b)), mn = min(g.r, min(g.g, g.b)); float sat = (mx - mn) / max(mx, 1e-3);
            g = mix(float3(l), g, 1.0 + (_FxA.y - 1.0) * (1.0 - 0.6 * sat));
            g = saturate(g);
            g = mix(g, g * g * (3.0 - 2.0 * g), _FxA.z);
            l = FxGrey(g);
            g += (_FxShadow.rgb - 0.5) * _FxB.z * (1.0 - l) * (1.0 - l) * smoothstep(0.0, 0.25, l + 0.12);
            g *= mix(float3(1, 1, 1), _FxLight.rgb, _FxB.z * l);

            if (_FxB.w > 0.0)
            {


                float2 off = float2(_FxB.w, _FxB.w * 0.45) / float2(1920.0, 1080.0);
                float zone = exp(-(r * r) / 0.16), here = FxGrey(sqrt(c));
                float a = saturate((here - FxGrey(sqrt(saturate(FxSrc(p + off).rgb)))) * 1.6) * zone;
                float b = saturate((here - FxGrey(sqrt(saturate(FxSrc(p - off).rgb)))) * 1.6) * zone;
                g = mix(g, float3(0.80, 0.24, 0.16), a * 0.85);
                g = mix(g, float3(0.15, 0.29, 0.62), b * 0.85 * (1.0 - a));
            }

            g = mix(g, l * float3(1.02, 1.0, 0.96), _FxC.x);

            float2 px = uv * float2(1920.0, 1080.0);
            float tooth = FxNoise(px * 0.55) * 0.6 + FxNoise(px * float2(0.13, 0.9)) * 0.4;
            g += smoothstep(0.62, 0.95, tooth) * _FxB.x * (1.0 - smoothstep(0.70, 0.95, l)) * float3(1.0, 0.95, 0.85);
            g += (FxHash(floor(px) + _FxC.w * 17.0) - 0.5) * _FxB.y;
            float v = smoothstep(0.75, 1.45, length((uv - 0.5) * 2.0 * float2(0.95, 1.0)));
            g *= 1.0 - v * _FxA.w * float3(0.8, 1.0, 1.25);

            g = saturate(g);
            return float4(mix(raw, g * g, _FxC.z), 1.0);
        }
        
half4 main(float2 xy) { return half4(Final(float2(xy.x / _Size.x, 1.0 - xy.y / _Size.y))); }";
}
