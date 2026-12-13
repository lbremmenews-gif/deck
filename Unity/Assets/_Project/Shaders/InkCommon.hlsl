// Fonctions communes aux effets « encre et fusain ».
// Tout est procédural : aucun besoin de texture de bruit.
#ifndef DECK_INK_COMMON_INCLUDED
#define DECK_INK_COMMON_INCLUDED

static const float3 INK_BLACK = float3(0.070, 0.066, 0.090);
static const float3 INK_PAPER = float3(0.925, 0.885, 0.790);
static const float3 INK_RED = float3(0.760, 0.255, 0.170);
static const float3 INK_BLUE = float3(0.170, 0.310, 0.560);
static const float3 INK_GOLD = float3(0.880, 0.675, 0.210);
static const float INK_PI = 3.14159265;

// Temps « saccadé » (12 images par seconde), fourni par InkClock.cs.
float _InkStep;

float InkHash(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float InkHash1(float n) { return frac(sin(n * 127.1) * 43758.5453); }

float InkNoise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(InkHash(i), InkHash(i + float2(1, 0)), f.x), lerp(InkHash(i + float2(0, 1)), InkHash(i + float2(1, 1)), f.x), f.y);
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

// Smoothstep qui accepte des bornes inversées (comme en GLSL).
float InkStep(float e0, float e1, float x)
{
    float t = saturate((x - e0) / (e1 - e0));
    return t * t * (3.0 - 2.0 * t);
}

// « Dent » du papier : le fusain n'accroche que sur les reliefs.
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

// Tache d'encre : bord déchiqueté, doigts capillaires. edge > 0 à l'intérieur.
float InkBlot(float2 p, float radius, float seed, out float edge)
{
    float d = length(p);
    float2 w = p * 2.2 + seed;
    float warp = InkFbm(w + InkFbm(w * 2.0) * 1.5);
    // Bruit lu sur un cercle (direction) plutôt que sur l angle : pas de couture à gauche, là où atan2 saute de -pi à +pi.
    float2 dir = p / max(d, 1e-4);
    float fingers = pow(InkNoise(dir * 5.0 + float2(seed, seed * 3.0)), 2.0) * 0.38 + InkNoise(dir * 17.0 + float2(d * 3.0 + seed, 0.0)) * 0.10;
    float r = radius * (0.62 + fingers + warp * 0.45);
    edge = r - d;
    return InkStep(0.0, 0.012, edge);
}

// Hachures de gravure : plus « value » est grand, plus le trait est épais.
float InkHatch(float2 p, float ang, float freq, float value)
{
    float2 q = InkRotate(p, ang);
    float l = abs(frac(q.y * freq + 0.04 * sin(q.x * 40.0)) - 0.5) * 2.0;
    return InkStep(value, value - 0.25, l);
}

// Tremblement du trait : décale les UV à chaque pas de temps.
// Les couleurs des effets sont pensées comme sur la maquette (espace sRGB).
// Dans un projet en espace linéaire, on convertit à l'entrée (textures) et à la sortie.
// Conversions sRGB <-> linéaire écrites ici : Core.hlsl d URP 17.3 n inclut pas Color.hlsl.
float3 InkLinearToSRGB(float3 c)
{
    c = max(c, 0.0);
    return lerp(1.055 * pow(c, 1.0 / 2.4) - 0.055, c * 12.92, step(c, 0.0031308));
}

float3 InkSRGBToLinear(float3 c)
{
    return lerp(pow(max(c, 0.0) + 0.055, 2.4) / pow(1.055, 2.4), c / 12.92, step(c, 0.04045));
}

float3 InkFromTexture(float3 c)
{
#ifdef UNITY_COLORSPACE_GAMMA
    return c;
#else
    return InkLinearToSRGB(c);
#endif
}

float3 InkToOutput(float3 c)
{
#ifdef UNITY_COLORSPACE_GAMMA
    return c;
#else
    return InkSRGBToLinear(saturate(c));
#endif
}

float2 InkBoil(float2 p, float freq, float amount)
{
    return p + (float2(InkNoise(p * freq + _InkStep * 13.0), InkNoise(p * freq + 30.0 + _InkStep * 13.0)) - 0.5) * amount;
}

#endif
