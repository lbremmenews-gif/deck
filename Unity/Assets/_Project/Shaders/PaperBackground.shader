// Fond de table : papier ancien procédural, taches, fibres, vignette au fusain.
Shader "Deck/PaperBackground"
{
    Properties
    {
        _Scale ("Échelle du papier", Float) = 1
        _Vignette ("Vignette au fusain", Range(0, 1)) = 0.55
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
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
                float _Scale;
                float _Vignette;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float2 world : TEXCOORD1; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                o.world = TransformObjectToWorld(v.positionOS.xyz).xy;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.world * 0.25 * _Scale;
                float3 col = InkPaperColor(p, i.positionCS.xy);
                float tooth = InkPaperTooth(p);
                float2 c = i.uv * 2.0 - 1.0;
                float v = InkStep(0.75, 1.45, length(c * float2(0.95, 1.0)));
                col = lerp(col, INK_BLACK, v * _Vignette * step(0.25, tooth + 0.35 * v));
                return half4(InkToOutput(col), 1.0);
            }
            ENDHLSL
        }
    }
}
