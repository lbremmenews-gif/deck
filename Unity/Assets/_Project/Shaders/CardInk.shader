// Carte dessinée : trait qui tremble, bord irrégulier, ombre au fusain, et carte « rongée » (_Eat).
// Le carré de la carte doit être 20 % plus grand que l'image pour laisser la place à l'ombre.
Shader "Deck/CardInk"
{
    Properties
    {
        _MainTex ("Image de la carte", 2D) = "white" {}
        _Boil ("Tremblement du trait", Range(0, 0.02)) = 0.006
        _Eat ("Carte rongée", Range(0, 1)) = 0
        _EatGlow ("Couleur du liseré", Color) = (0.35, 0.75, 1, 1)
        _Shadow ("Ombre au fusain", Range(0, 1)) = 0.55
        _Cols ("Planche : colonnes (1 = image simple)", Float) = 1
        _Rows ("Planche : lignes", Float) = 1
        _Frame ("Planche : image (0 = en haut à gauche)", Float) = 0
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

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _EatGlow;
                float _Boil;
                float _Eat;
                float _Shadow;
                float4 _MainTex_TexelSize;
                float _Cols;
                float _Rows;
                float _Frame;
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

            float Burn(float2 q, float2 hs, float eat)
            {
                float n = InkFbm(q * 5.0 + 7.0) * 0.7 + (q.y / hs.y * 0.5 + 0.5) * 0.9;
                return n - eat * 0.80;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // q : coordonnées centrées, la carte occupe [-hs, hs], la marge sert à l'ombre.
                const float2 hs = float2(0.40, 0.625);
                float2 q = (i.uv * 2.0 - 1.0) * hs * 1.2;
                // Le trait ne se redessine plus que 4 fois par seconde, et moins fort : la carte vit sans trembler.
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
                    // Planche d'animation : l'image 0 est en haut à gauche, lecture ligne par ligne.
                    float cols = max(_Cols, 1.0), rows = max(_Rows, 1.0);
                    float f = clamp(floor(_Frame + 0.5), 0.0, cols * rows - 1.0);
                    float cx = f - cols * floor(f / cols);
                    float cy = floor(f / cols);
                    float2 cellMin = float2(cx / cols, 1.0 - (cy + 1.0) / rows);
                    float2 cellMax = cellMin + float2(1.0 / cols, 1.0 / rows);
                    float2 inset = 0.5 * _MainTex_TexelSize.xy; // un demi-texel : les images voisines ne bavent pas
                    tuv = lerp(cellMin + inset, cellMax - inset, cuv);
                }
                float3 cc = InkFromTexture(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, tuv).rgb);
                cc = cc * (0.90 + 0.14 * tooth) - 0.03 * InkHash(i.positionCS.xy + calmStep * 3.3);

                if (_Eat > 0.0)
                {
                    float b = Burn(q, hs, _Eat);
                    float burn = InkStep(-0.02, 0.02, b);
                    float glow = InkStep(0.16, 0.02, b) * burn;
                    float charred = InkStep(0.30, 0.10, b) * burn;
                    cc = lerp(cc, INK_BLACK, charred * 0.85);
                    cc = lerp(cc, _EatGlow.rgb, glow * 0.9);
                    mask *= burn;
                }

                float3 col = lerp(INK_BLACK, cc, mask);
                float alpha = max(mask, shadow * (1.0 - mask));
                return half4(InkToOutput(col), alpha);
            }
            ENDHLSL
        }
    }
}
