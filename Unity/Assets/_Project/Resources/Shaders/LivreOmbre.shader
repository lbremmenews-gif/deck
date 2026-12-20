// Ombre et lumière du combat (20 décembre, polir ; Loïc : « des effets de jeu d'ombre et de lumière, des shaders »).
// Une Image plein écran posée tout en haut de la scène, en MULTIPLICATION : elle ne peut qu'assombrir, jamais blanchir.
// Les bords de la page passent dans une ombre chaude (sépia) ; une flaque de lumière, comme une bougie tenue au-dessus de la table,
// reste claire autour de _Light (uv de l'écran) et tremble à peine. L'alpha de la couleur de l'Image règle la force (0 : rien).
Shader "Deck/UI/LivreOmbre"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Shade ("Couleur de l'ombre", Color) = (0.70, 0.60, 0.48, 1)
        _Light ("Lumière : x, y (uv), rayon, force de la flaque", Vector) = (0.5, 0.55, 0.62, 0.75)
        _Aspect ("Largeur / hauteur", Float) = 1.7778
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "PreviewType" = "Plane" "CanUseSpriteAtlas" = "True" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend DstColor Zero

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Shade;
            float4 _Light;
            float _Aspect;

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float t = _Time.y;
                float2 uv = i.uv;
                // l'ombre des bords : ovale, plus forte dans les coins
                float2 q = (uv - 0.5) * float2(1.0, 1.0 / _Aspect) * 2.0;
                float d = length(q * float2(1.0, 1.55));
                float vig = smoothstep(0.55, 1.25, d);
                // la flaque de lumière : elle dérive un peu et tremble comme une flamme (jamais au-dessus du papier : multiplication)
                float2 c = _Light.xy + 0.012 * float2(sin(t * 0.61), cos(t * 0.47));
                float flick = 0.94 + 0.06 * (0.5 * sin(t * 7.3) + 0.3 * sin(t * 12.9 + 1.7) + 0.2 * sin(t * 3.1 + 0.4));
                float2 lq = (uv - c) * float2(_Aspect, 1.0);
                float pool = (1.0 - smoothstep(_Light.z * 0.25, _Light.z, length(lq))) * flick;
                float shade = saturate(vig * (1.0 - pool * _Light.w) + (1.0 - pool) * 0.18);
                fixed3 col = lerp(fixed3(1, 1, 1), _Shade.rgb, shade * i.color.a);
                return fixed4(col, 1);
            }
            ENDCG
        }
    }
}
