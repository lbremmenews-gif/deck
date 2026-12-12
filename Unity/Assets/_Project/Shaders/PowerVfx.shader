// Effet joué quand une carte active un pouvoir.
// À poser sur un grand carré centré sur la carte (2,5 fois la largeur de la carte).
// Deux carrés par carte : un derrière (_Layer = 0), un devant (_Layer = 1).
// _T est le temps de l'effet en secondes (0 à 4), piloté par PowerVfxPlayer.cs.
Shader "Deck/PowerVfx"
{
    Properties
    {
        [Enum(Griffes,0,Encre,1,Rayons,2,Venin,3)] _Effect ("Effet", Float) = 0
        [Enum(Derriere,0,Devant,1)] _Layer ("Couche", Float) = 0
        _T ("Temps de l'effet", Range(0, 4)) = 0
        _Seed ("Graine", Float) = 0
        _Extent ("Marge du carré (1 = effet bord à bord)", Range(1, 2)) = 1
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
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "InkCommon.hlsl"

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };

            CBUFFER_START(UnityPerMaterial)
                float _Extent;
            CBUFFER_END

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(float, _Effect)
                UNITY_DEFINE_INSTANCED_PROP(float, _Layer)
                UNITY_DEFINE_INSTANCED_PROP(float, _T)
                UNITY_DEFINE_INSTANCED_PROP(float, _Seed)
            UNITY_INSTANCING_BUFFER_END(Props)

            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                return o;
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
                front.rgb = lerp(INK_BLACK, INK_RED * 0.9, core * 0.85);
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
                back.rgb = lerp(INK_BLACK, INK_PAPER * 0.9, scratch);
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
                float ang = atan2(p.y, p.x);
                float fromTop = abs(ang - INK_PI * 0.5 + (ang < -INK_PI * 0.5 ? 2.0 * INK_PI : 0.0)) / INK_PI;
                float reveal = step(fromTop, shieldOn);
                float ringLine = InkStep(0.035, 0.012, ring) * step(0.42, tooth + 0.25);
                float ticks = InkStep(0.09, 0.07, ring) * InkHatch(p, ang + 1.57, 18.0, 0.45);
                front.rgb = lerp(INK_GOLD * 0.95, INK_BLACK, ringLine);
                front.a = max(ringLine, ticks * 0.9) * reveal * shieldOn;
            }

            void Rays(float2 p, float t, float tooth, out float4 back, out float4 front)
            {
                float on = InkEase((t - 0.8) / 0.5), off = InkStep(2.9, 3.7, t);
                float lift = on * (1.0 - off);
                float spin = floor(_InkStep * 6.0) / 6.0;
                float2 q = p - float2(0.0, 0.04);
                float d = length(q), a = atan2(q.y, q.x) + spin * 0.25;
                float n = 24.0;
                float k = a / (2.0 * INK_PI) * n;
                float idx = floor(k);
                float f = abs(frac(k) - 0.5) * 2.0;
                float even = step(fmod(abs(idx), 2.0), 0.5);
                float len = lerp(0.95, 1.25, even) * InkEase((t - 0.85 - InkHash1(idx) * 0.25) / 0.45) * (1.0 - off);
                float along = 1.0 - d / max(len, 0.001);
                float inside = step(d, len) * step(0.3, d);
                float wedge = InkStep(along, along - 0.08, f * 1.05 + 0.02) * inside;
                float engr = InkHatch(q, a + 1.5708, 34.0, 0.55 - 0.3 * d / max(len, 0.001));
                float3 rc = lerp(INK_RED, INK_GOLD, even);
                back.rgb = lerp(rc, INK_BLACK, engr * 0.85);
                back.a = wedge * (0.92 - 0.25 * step(tooth, 0.25));
                float outline = InkStep(0.03, 0.0, abs(f * 1.05 + 0.02 - along)) * inside;
                back.rgb = lerp(back.rgb, INK_BLACK, outline);
                back.a = max(back.a, outline * 0.9 * step(0.001, len));
                float glow = 0.25 * lift * InkStep(1.3, 0.2, d);
                back.rgb = lerp(INK_GOLD, back.rgb, saturate(back.a / max(back.a + glow, 0.001)));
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
                float d = length(p), a = atan2(p.y, p.x);
                float spiral = sin(a * 3.0 + log(d + 0.05) * 7.0 - _Time.y * 1.6 + 2.0 * InkFbm(p * 2.5 + seed));
                float sv = spiral + 0.7 * InkFbm(p * 6.0 + 3.0) + 0.25 * InkFbm(p * 22.0);
                float band = InkStep(0.78, 0.86, sv);
                float reach = InkStep(1.25 * on, 1.25 * on - 0.35, d) * step(0.001, on);
                float dry = InkStep(0.0, 1.0, off * 1.3 - InkFbm(p * 4.0 + 1.0) * 0.6);
                float wetEdge = InkStep(1.25, 0.86, sv);
                back.rgb = lerp(INK_BLUE * 1.05, INK_BLUE * 0.45, wetEdge * 0.8) * (0.85 + 0.3 * InkFbm(p * 9.0));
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
                // cendres de la carte rongée
                float eat = InkEase((t - 1.3) / 1.3) * (1.0 - InkStep(2.9, 3.6, t));
                float ash = 0.0;
                for (int k = 0; k < 22; k++)
                {
                    float fk = float(k);
                    float2 o = float2((InkHash1(fk * 1.3) - 0.5) * 0.8, -0.2 - 0.5 * InkHash1(fk * 2.9));
                    float life = frac(t * 0.5 + InkHash1(fk * 7.0));
                    float2 pos = o + float2(0.06 * sin(life * 9.0 + fk), -0.5 * life);
                    ash += InkStep(0.016, 0.006, length(p - pos)) * (1.0 - life);
                }
                float ashA = saturate(ash) * eat * 0.8;
                front.rgb = lerp(INK_BLUE * 0.6, INK_BLACK, saturate(ashA / max(ashA + drips, 0.001)));
                front.a = max(drips, ashA);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float effect = UNITY_ACCESS_INSTANCED_PROP(Props, _Effect);
                float layer = UNITY_ACCESS_INSTANCED_PROP(Props, _Layer);
                float t = UNITY_ACCESS_INSTANCED_PROP(Props, _T);
                float seed = UNITY_ACCESS_INSTANCED_PROP(Props, _Seed);

                // _Extent agrandit le carré sans agrandir l effet : il laisse de la marge pour que
                // taches, rayons et spirales ne soient plus coupés net par les bords du carré.
                float2 q = (i.uv * 2.0 - 1.0) * max(_Extent, 1.0);
                float edge = 1.0 - smoothstep(max(_Extent, 1.0) - 0.25, max(_Extent, 1.0), max(abs(q.x), abs(q.y)));
                float2 p = InkBoil(q, 6.0, 0.008);
                float tooth = InkPaperTooth(p);
                float4 back = 0, front = 0;
                if (effect < 0.5) Claws(p, t, tooth, back, front);
                else if (effect < 1.5) InkShield(p, t, tooth, seed, back, front);
                else if (effect < 2.5) Rays(p, t, tooth, back, front);
                else Venom(p, t, tooth, seed, back, front);

                float4 c = layer < 0.5 ? back : front;
                c.rgb *= 0.92 + 0.12 * tooth; // l'encre garde le grain du papier
                c.a = saturate(c.a) * edge;
                c.rgb = InkToOutput(c.rgb);
                return half4(c);
            }
            ENDHLSL
        }
    }
}
