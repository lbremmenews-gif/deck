// Effets sur l'image entière (24 décembre ; Loïc : « ajoute des effets de post processing »). L'écran devient une page imprimée :
//  - halo : seules les couleurs franches (néon, or, vermillon) rayonnent, et seulement dans les coins sombres : le papier crème ne blanchit pas ;
//  - aquarelle : sur le papier clair, ces couleurs déteignent un peu autour d'elles (elles teintent, elles n'éclaircissent jamais) ;
//  - encre et papier : contraste doux, saturation, teinte des ombres et des lumières selon le lieu, grain du papier sous les aplats, bords à peine ombrés ;
//  - gros coup : une onde fait gondoler la page autour de l'impact, et l'encre s'imprime décalée (un fantôme vermillon, un fantôme cobalt) ;
//  - fusain : les couleurs s'éteignent quand mon héros est à terre.
// Passes 0 à 4 : ce qui rayonne, flouté en petit (UI/ImageFx.cs) ; passe 5 : l'image finale. Le même calcul tourne sur des captures avec
// Docs/maquette-vfx/effetsimage.js : garder les deux pareils.
Shader "Hidden/Deck/LivreImage"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off Blend Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

        float4 _FxStep;     // un pixel du flou (x, y), un pixel de l'écran (z, w)

        float4 FxSrc(float2 uv) { return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, 0); }

        float4 Prefilter(Varyings i) : SV_Target
        {
            float2 uv = i.texcoord;
            float3 c = FxSrc(uv + _FxStep.zw * float2(-1, -1)).rgb + FxSrc(uv + _FxStep.zw * float2(1, -1)).rgb
                     + FxSrc(uv + _FxStep.zw * float2(-1, 1)).rgb + FxSrc(uv + _FxStep.zw * float2(1, 1)).rgb;
            c = saturate(c * 0.25);
            float l = sqrt(dot(c, float3(0.2126, 0.7152, 0.0722)));
            float m = max(c.r, max(c.g, c.b));
            float s = (m - min(c.r, min(c.g, c.b))) / max(m, 1e-3);
            float w = smoothstep(0.40, 0.80, sqrt(m)) * smoothstep(0.30, 0.75, s);
            return float4(c * w, l);
        }

        float4 Blur(float2 uv, float2 d)
        {
            float4 c = FxSrc(uv) * 0.2270270;
            c += (FxSrc(uv + d) + FxSrc(uv - d)) * 0.1945946;
            c += (FxSrc(uv + d * 2) + FxSrc(uv - d * 2)) * 0.1216216;
            c += (FxSrc(uv + d * 3) + FxSrc(uv - d * 3)) * 0.0540541;
            c += (FxSrc(uv + d * 4) + FxSrc(uv - d * 4)) * 0.0162162;
            return c;
        }
        float4 BlurH1(Varyings i) : SV_Target { return Blur(i.texcoord, float2(_FxStep.x * 1.5, 0)); }
        float4 BlurV1(Varyings i) : SV_Target { return Blur(i.texcoord, float2(0, _FxStep.y * 1.5)); }
        float4 BlurH2(Varyings i) : SV_Target { return Blur(i.texcoord, float2(_FxStep.x * 3.0, 0)); }
        float4 BlurV2(Varyings i) : SV_Target { return Blur(i.texcoord, float2(0, _FxStep.y * 3.0)); }

        TEXTURE2D_X(_FxHalo);
        float4 _FxA;        // halo, saturation, contraste, vignette
        float4 _FxB;        // papier, grain, teinte, décalage de l'encre (pixels en 1080p)
        float4 _FxC;        // fusain, aquarelle, force de l'ensemble, graine du grain
        float4 _FxShock;    // centre (uv), rayon, force
        float4 _FxShadow, _FxLight;

        float FxHash(float2 p) { float3 q = frac(float3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
        float FxNoise(float2 p)
        {
            float2 i = floor(p), f = frac(p); f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(FxHash(i), FxHash(i + float2(1, 0)), f.x), lerp(FxHash(i + float2(0, 1)), FxHash(i + float2(1, 1)), f.x), f.y);
        }
        float FxGrey(float3 c) { return dot(c, float3(0.299, 0.587, 0.114)); }

        float4 Final(Varyings i) : SV_Target
        {
            float2 uv = i.texcoord, p = uv;
            float2 asp = float2(16.0 / 9.0, 1.0);
            float2 d = (uv - _FxShock.xy) * asp; float r = length(d);
            if (_FxShock.w > 0.0)
            {
                float x = (r - _FxShock.z) / 0.07;
                p -= d / max(r, 1e-3) / asp * (exp(-x * x) * -x * _FxShock.w);
            }
            float3 raw = FxSrc(p).rgb;
            float3 c = saturate(raw);
            float4 h = SAMPLE_TEXTURE2D_X_LOD(_FxHalo, sampler_LinearClamp, p, 0);

            float3 hal = saturate(h.rgb * _FxA.x * (1.0 - smoothstep(0.18, 0.46, h.a)));
            c = 1.0 - (1.0 - c) * (1.0 - hal);
            float cm = max(c.r, max(c.g, c.b)), cs = (cm - min(c.r, min(c.g, c.b))) / max(cm, 1e-3);
            float hm = max(h.r, max(h.g, h.b));
            c *= lerp(float3(1, 1, 1), (h.rgb + 0.02) / (hm + 0.02), clamp(hm * _FxC.y * smoothstep(0.30, 0.62, h.a) * (1.0 - cs), 0.0, 0.5));

            float3 g = sqrt(c); float l = FxGrey(g);
            float mx = max(g.r, max(g.g, g.b)), mn = min(g.r, min(g.g, g.b)); float sat = (mx - mn) / max(mx, 1e-3);
            g = lerp(l.xxx, g, 1.0 + (_FxA.y - 1.0) * (1.0 - 0.6 * sat));
            g = saturate(g);
            g = lerp(g, g * g * (3.0 - 2.0 * g), _FxA.z);
            l = FxGrey(g);
            g += (_FxShadow.rgb - 0.5) * _FxB.z * (1.0 - l) * (1.0 - l) * smoothstep(0.0, 0.25, l + 0.12);
            g *= lerp(float3(1, 1, 1), _FxLight.rgb, _FxB.z * l);

            if (_FxB.w > 0.0)
            {
                // l'encre imprimée de travers : ce qui est plus sombre un peu à côté laisse un fantôme vermillon d'un côté, cobalt de l'autre,
                // autour de l'impact seulement (les nombres du bord de l'écran restent nets)
                float2 off = float2(_FxB.w, _FxB.w * 0.45) / float2(1920.0, 1080.0);
                float zone = exp(-(r * r) / 0.16), here = FxGrey(sqrt(c));
                float a = saturate((here - FxGrey(sqrt(saturate(FxSrc(p + off).rgb)))) * 1.6) * zone;
                float b = saturate((here - FxGrey(sqrt(saturate(FxSrc(p - off).rgb)))) * 1.6) * zone;
                g = lerp(g, float3(0.80, 0.24, 0.16), a * 0.85);
                g = lerp(g, float3(0.15, 0.29, 0.62), b * 0.85 * (1.0 - a));
            }

            g = lerp(g, l * float3(1.02, 1.0, 0.96), _FxC.x);

            float2 px = uv * float2(1920.0, 1080.0);
            float tooth = FxNoise(px * 0.55) * 0.6 + FxNoise(px * float2(0.13, 0.9)) * 0.4;
            g += smoothstep(0.62, 0.95, tooth) * _FxB.x * (1.0 - smoothstep(0.70, 0.95, l)) * float3(1.0, 0.95, 0.85);
            g += (FxHash(floor(px) + _FxC.w * 17.0) - 0.5) * _FxB.y;
            float v = smoothstep(0.75, 1.45, length((uv - 0.5) * 2.0 * float2(0.95, 1.0)));
            g *= 1.0 - v * _FxA.w * float3(0.8, 1.0, 1.25);

            g = saturate(g);
            return float4(lerp(raw, g * g, _FxC.z), 1.0);
        }
        ENDHLSL

        Pass
        {
            Name "Prefilter"
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Prefilter
            ENDHLSL
        }
        Pass
        {
            Name "BlurH1"
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment BlurH1
            ENDHLSL
        }
        Pass
        {
            Name "BlurV1"
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment BlurV1
            ENDHLSL
        }
        Pass
        {
            Name "BlurH2"
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment BlurH2
            ENDHLSL
        }
        Pass
        {
            Name "BlurV2"
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment BlurV2
            ENDHLSL
        }
        Pass
        {
            Name "Final"
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Final
            ENDHLSL
        }
    }
    Fallback Off
}
