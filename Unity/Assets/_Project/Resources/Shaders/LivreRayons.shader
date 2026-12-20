// Les rayons du Paradis (20 décembre, polir) : derrière les cartes du combat, quelques rais de lumière dorée tombent d'en haut
// à travers le ciel du Livre, très pâles, et glissent lentement. Mélange normal à faible alpha, teinte or du jeu : jamais de blanc,
// jamais de flash. L'alpha de la couleur de l'Image règle la force (0 : rien).
Shader "Deck/UI/LivreRayons"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Gold ("Couleur des rayons", Color) = (0.95, 0.80, 0.45, 1)
        _Source ("Source : x (uv), hauteur au-dessus de l'écran, ouverture, nombre", Vector) = (0.5, 0.35, 0.9, 7)
        _Aspect ("Largeur / hauteur", Float) = 1.7778
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "PreviewType" = "Plane" "CanUseSpriteAtlas" = "True" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Gold;
            float4 _Source;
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

            float hash(float n) { return frac(sin(n * 127.1) * 43758.5453); }

            fixed4 frag(v2f i) : SV_Target
            {
                float t = _Time.y;
                // uv.y = 0 en bas de l'Image (Unity) : la source est au-dessus du haut de l'écran
                float2 p = float2((i.uv.x - _Source.x) * _Aspect, (1.0 + _Source.y) - i.uv.y);
                float ang = atan2(p.x, p.y);                 // 0 : droit vers le bas
                float spread = _Source.z;
                float a = ang / spread;                      // -0,5 .. 0,5 dans l'éventail
                float n = _Source.w;
                float sum = 0.0;
                for (int k = 0; k < 9; k++)
                {
                    if (k >= (int)n) break;
                    float base = (k + 0.5) / n - 0.5;
                    float drift = 0.035 * sin(t * (0.11 + 0.05 * hash(k)) + hash(k + 3.0) * 6.28);
                    float w = 0.018 + 0.03 * hash(k + 7.0);
                    float beam = 1.0 - smoothstep(0.0, w, abs(a - base - drift));
                    float breath = 0.55 + 0.45 * sin(t * (0.23 + 0.1 * hash(k + 11.0)) + hash(k + 5.0) * 6.28);
                    sum += beam * breath * (0.5 + 0.5 * hash(k + 13.0));
                }
                // plus fort en haut, s'éteint avant le sol des cartes ; rien hors de l'éventail
                float fall = smoothstep(0.92, 0.25, (1.0 - i.uv.y)) ;
                float inside = 1.0 - smoothstep(0.45, 0.6, abs(a));
                float alpha = saturate(sum) * fall * inside * i.color.a * 0.28;
                return fixed4(_Gold.rgb, alpha);
            }
            ENDCG
        }
    }
}
