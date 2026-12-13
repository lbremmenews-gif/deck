// Monstre « ange aux yeux » entièrement procédural : roues dans des roues bordées d'yeux,
// ailes au fusain, œil central qui fixe le joueur.
// À poser sur un carré 16:9 (ou régler _Aspect). _T est le temps de la séquence (0 à 6 s) :
// 0 → apparition, 1,5 → les yeux s'ouvrent, 2,5 → l'œil central, 3,5 → tous fixent le joueur.
// Laisser _T à 4,5 environ pour un ange « au repos » qui vous fixe ; _Stare force le regard.
Shader "Deck/AngelEyes"
{
    Properties
    {
        _T ("Temps de la séquence", Range(0, 6)) = 4.5
        _Aspect ("Largeur / hauteur du carré", Float) = 1.7778
        _Paper ("Dessiner le papier (0 = transparent)", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "InkCommon.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _T;
                float _Aspect;
                float _Paper;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                return o;
            }

            // Un œil en amande : sclère, veines, iris, pupille, reflet, paupière. Renvoie couleur + alpha.
            float4 Eye(float2 p, float2 c, float size, float ang, float open, float2 look, float3 irisCol, float veins)
            {
                float2 q = InkRotate(p - c, -ang) / size;
                if (abs(q.x) > 1.3 || abs(q.y) > 1.0) return 0;
                float o = max(open, 0.05);
                float2 qs = float2(q.x, q.y / o);
                float d = max(length(qs - float2(0.0, 0.75)), length(qs + float2(0.0, 0.75))) - 1.25;
                float inside = InkStep(0.03, -0.03, d);
                float rr = length(q);
                float3 col = lerp(INK_PAPER * 1.03, INK_PAPER * 0.78, InkStep(0.3, 1.0, rr));
                float vein = InkStep(0.52, 0.66, InkNoise(float2(atan2(q.y, q.x) * 7.0, rr * 2.5 + c.x * 9.0))) * InkStep(0.35, 0.95, rr);
                col = lerp(col, INK_RED, veins * vein);
                float2 iq = q - look * 0.33;
                float ir = length(iq);
                float3 iris = irisCol * (0.70 + 0.55 * InkNoise(float2(atan2(iq.y, iq.x) * 9.0, 2.0 + c.y * 5.0)));
                col = lerp(col, iris, InkStep(0.47, 0.43, ir));
                col = lerp(col, INK_BLACK, InkStep(0.52, 0.48, ir) * InkStep(0.40, 0.45, ir));
                col = lerp(col, INK_BLACK, InkStep(0.23, 0.19, ir));
                col = lerp(col, INK_PAPER * 1.05, InkStep(0.075, 0.045, length(iq - float2(0.13, 0.15))));
                col *= 1.0 - 0.45 * InkStep(-0.1, 0.5, q.y) * step(0.2, open);
                // Le trait de la paupière : net, et noir jusqu'au bord. Hors de l'amande la couleur est du noir pur
                // (sinon le blanc de l'œil bave sous la paupière), et les coins finissent en pointe au lieu d'être coupés droit.
                float lineA = InkStep(0.13, 0.085, abs(d));
                col = lerp(col, INK_BLACK, max(lineA, step(0.0, d)));
                return float4(col, max(inside, lineA));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float t = _T;
                float clock = _Time.y;
                float ts = _InkStep;
                float2 p = (i.uv * 2.0 - 1.0) * float2(_Aspect, 1.0);
                float2 pw = InkBoil(p, 6.0, 0.008);
                float tooth = InkPaperTooth(p);
                float off = InkStep(5.2, 5.9, t);
                float stare = InkStep(3.3, 3.6, t) * (1.0 - off);

                float3 col = InkPaperColor(p, i.positionCS.xy);
                float alpha = _Paper;

                // halo de fusain
                float dark = InkEase(t / 1.2) * (1.0 - off);
                float d0 = length(pw * float2(0.72, 1.0)) + 0.22 * (InkFbm(pw * 3.0) - 0.5);
                float sm = InkStep(1.2, 0.15, d0);
                float halo = 0.9 * dark * sm * step(0.62 - 0.55 * sm, tooth);
                col = lerp(col, INK_BLACK, halo);
                alpha = max(alpha, halo);
                float redTint = 0.16 * stare * InkStep(0.4, 1.4, length(p * float2(0.6, 1.0)));
                col = lerp(col, INK_RED, redTint);

                // ailes : plumes au fusain
                float wingOpen = InkEase((t - 0.5) / 1.0) * (1.0 - off);
                for (int s = 0; s < 2; s++)
                {
                    float side = s == 0 ? -1.0 : 1.0;
                    for (int j = 0; j < 8; j++)
                    {
                        float fj = float(j);
                        float a = lerp(-0.95, 1.05, fj / 7.0) + 0.05 * sin(ts * 2.0 + fj);
                        float len = (0.95 + 0.55 * sin(fj * 0.45 + 0.4)) * wingOpen;
                        float2 A = float2(side * 0.22, 0.02), B = A + float2(side * cos(a), sin(a)) * len;
                        float h;
                        float d = InkSegment(pw, A, B, h);
                        float w = (0.085 * pow(max(sin(INK_PI * saturate(h)), 0.0), 0.6) + 0.004) * step(0.01, len);
                        float fill = InkStep(w, w - 0.012, d);
                        float edge = InkStep(0.014, 0.004, abs(d - w + 0.006)) * step(0.02, h) * step(0.004, w);
                        float2 dir = normalize(B - A + 0.0001);
                        float barb = InkHatch(pw - A, -(atan2(dir.y, dir.x) + 0.9 * side), 46.0, 0.30) * fill * InkStep(0.0, max(w, 0.0001), d + 0.02);
                        float3 feather = lerp(INK_PAPER * 0.86, INK_BLACK, 0.75 * barb);
                        feather = lerp(feather, INK_BLACK, InkStep(0.012, 0.0, d) * 0.9);
                        float fa = fill * step(0.2, tooth + 0.3);
                        col = lerp(col, feather * (0.9 + 0.14 * tooth), fa);
                        col = lerp(col, INK_BLACK, edge);
                        alpha = max(alpha, max(fa, edge));
                    }
                }

                // roues dans des roues
                for (int r = 0; r < 3; r++)
                {
                    float fi = float(r);
                    float R = 0.40 + 0.16 * fi;
                    float phi = fi * 1.05 + ts * (0.55 - 0.42 * fi);
                    float squash = 0.38 + 0.52 * abs(sin(ts * 0.6 + fi * 2.1));
                    float2 q = InkRotate(pw, -phi);
                    q.y /= squash;
                    float rl = length(q);
                    float band = abs(rl - R) * lerp(squash, 1.0, abs(q.x) / max(rl, 0.001));
                    float ang = atan2(q.y, q.x);
                    float reveal = step(frac(ang / (2.0 * INK_PI) + 0.5), InkEase((t - 0.7 - fi * 0.25) / 0.9)) * (1.0 - off);
                    float body = InkStep(0.030, 0.020, band);
                    float tick = InkHatch(float2(ang * R * 3.0, rl), -1.5708, 9.0, 0.35);
                    float3 rc = lerp(INK_GOLD * 0.92, INK_BLACK, max(tick * 0.8, InkStep(0.014, 0.024, band)));
                    col = lerp(col, rc * (0.92 + 0.12 * tooth), body * reveal);
                    alpha = max(alpha, body * reveal);
                    for (int k = 0; k < 9; k++)
                    {
                        float fk = float(k);
                        float th = fk / 9.0 * 2.0 * INK_PI + fi * 0.5;
                        float2 e = float2(cos(th), sin(th) * squash) * R;
                        float2 c = InkRotate(e, phi);
                        float seed = fi * 9.0 + fk;
                        float size = 0.050 + 0.028 * InkHash1(seed * 1.7);
                        float bl = frac(clock * 0.35 + InkHash1(seed * 3.1));
                        float blink = 1.0 - InkStep(0.90, 0.95, bl) * (1.0 - InkStep(0.95, 1.0, bl));
                        float born = 1.5 + InkHash1(seed * 5.3) * 1.3;
                        float open = InkEase((t - born) / 0.22) * blink * (1.0 - off);
                        float2 wander = float2(InkHash1(seed + floor(clock * 1.7)), InkHash1(seed * 2.0 + floor(clock * 1.7))) - 0.5;
                        float2 look = lerp(normalize(-c + 0.001) * 0.8 + wander, float2(0.0, 0.0), stare);
                        float3 irisCol = fmod(seed, 4.0) < 1.0 ? INK_RED : INK_GOLD;
                        float4 ey = Eye(pw, c, size, phi * 0.3 + InkHash1(seed) * 0.6 - 0.3, open, look, irisCol, 0.25);
                        float ea = ey.a * step(born, t) * (1.0 - off);
                        col = lerp(col, ey.rgb * (0.93 + 0.10 * tooth), ea);
                        alpha = max(alpha, ea);
                    }
                }

                // l'œil central
                float bigOpen = InkEase((t - 2.5) / 0.45) * (1.0 - off);
                float pulse = stare * (0.5 + 0.5 * sin(clock * 9.0));
                float2 wanderC = (float2(InkHash1(floor(clock * 2.3)), InkHash1(7.0 + floor(clock * 2.3))) - 0.5) * 1.6;
                float4 big = Eye(pw, float2(0.0, 0.0), 0.27, 0.0, bigOpen, lerp(wanderC, float2(0.0, 0.0), stare), INK_RED * (1.0 + 0.25 * pulse), 0.9);
                float ba = big.a * step(2.5, t) * (1.0 - off);
                col = lerp(col, big.rgb * (0.93 + 0.10 * tooth), ba);
                alpha = max(alpha, ba);

                // onde du regard
                float wave = (t - 3.5) * 1.5;
                float ring = InkStep(0.035, 0.0, abs(length(pw) - wave + 0.05 * InkFbm(pw * 6.0))) * step(3.5, t) * (1.0 - InkStep(0.6, 1.9, wave));
                float ra = ring * step(0.3, tooth + 0.2);
                col = lerp(col, INK_BLACK, ra);
                alpha = max(alpha, ra);

                // fondu sur les bords du carré, pour ne jamais voir une coupure nette
                float2 e2 = abs(i.uv * 2.0 - 1.0);
                float fade = 1.0 - InkStep(0.85, 1.0, max(e2.x, e2.y));
                alpha = lerp(alpha * fade, 1.0, _Paper);
                return half4(InkToOutput(col), saturate(alpha));
            }
            ENDHLSL
        }
    }
}
