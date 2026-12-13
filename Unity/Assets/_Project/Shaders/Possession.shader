// Cinématique « la possession » : les quatre héros sont distribués, le fusain descend, l'œil de
// Melchisédech s'ouvre sous sa couronne de plumes, cherche, s'arrête sur une carte, y accroche ses
// fils rouges ; la carte tressaille, ses yeux deviennent les siens, une ombre couronnée se lève
// derrière elle et la phrase s'écrit à l'encre.
// À poser sur un carré 16:9 plein écran. _T = temps de la séquence (0 à 9,5 s).
// _Chosen = carte désignée (0 rat, 1 crapaud, 2 hibou, 3 serpent).
// _Reveal = 1 : version du traître (le sort tombe sur lui). _Reveal = 0 : version des loyaux, l'œil cherche
// puis se referme sans désigner personne (mettre alors dans _TextTex la phrase des loyaux).
// _MainTex = planche des 4 héros côte à côte (atlas_heros.png). _TextTex = phrase en blanc sur transparent.
Shader "Deck/Possession"
{
    Properties
    {
        _MainTex ("Planche des 4 héros", 2D) = "white" {}
        _TextTex ("Phrase (alpha)", 2D) = "black" {}
        _T ("Temps de la séquence", Range(0, 9.5)) = 8.0
        _Chosen ("Carte désignée (0 à 3)", Range(0, 3)) = 2
        _Reveal ("Désigner la carte (1 traître, 0 loyal)", Range(0, 1)) = 1
        _Aspect ("Largeur / hauteur du carré", Float) = 1.7778
        _Eye0 ("Premier œil sur la carte : x, y, taille", Vector) = (-0.0431, 0.1318, 0.046, 0)
        _Eye1 ("Second œil sur la carte : x, y, taille", Vector) = (0.0422, 0.1327, 0.046, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "InkCommon.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_TextTex); SAMPLER(sampler_TextTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _TextTex_ST;
                float _T;
                float _Chosen;
                float _Reveal;
                float _Aspect;
                float4 _Eye0;
                float4 _Eye1;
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

            // Œil en amande. slit = 1 : pupille fendue (la marque de Melchisédech).
            float4 Eye(float2 p, float2 c, float size, float ang, float open, float2 look, float3 irisCol, float veins, float slit)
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
                col = lerp(col, INK_BLACK, InkStep(0.23, 0.19, lerp(ir, length(iq * float2(3.4, 0.60)), slit)));
                col = lerp(col, INK_PAPER * 1.05, InkStep(0.075, 0.045, length(iq - float2(0.13, 0.15))));
                col *= 1.0 - 0.45 * InkStep(-0.1, 0.5, q.y) * step(0.2, open);
                float lineA = InkStep(0.16, 0.08, abs(d)) * InkStep(1.12, 0.98, abs(q.x));
                // hors de l'amande, le trait est noir pur (rien ne depasse sous la paupiere)
                col = lerp(col, INK_BLACK, max(lineA, InkStep(-0.02, 0.02, d)));
                return float4(col, max(inside, lineA));
            }

            float2 CardCenter(float fi) { return float2(-1.08 + 0.72 * fi, -0.28 + 0.03 * sin(fi * 2.3)); }
            float CardTilt(float fi) { return 0.06 * sin(fi * 1.7 + 1.0); }

            half4 Frag(Varyings i) : SV_Target
            {
                float t = _T;
                float clock = _Time.y;
                float ts = _InkStep;
                float chosen = floor(_Chosen + 0.5);
                float2 p = (i.uv * 2.0 - 1.0) * float2(_Aspect, 1.0);
                float2 pw = InkBoil(p, 6.0, 0.008);
                float tooth = InkPaperTooth(p);
                float3 col = InkPaperColor(p, i.positionCS.xy);

                float off = InkStep(8.9, 9.4, t);
                float2 eyeC = float2(0.0, 0.60);
                float2 hs = float2(0.235, 0.366);
                float reveal = step(0.5, _Reveal);
                float poss = InkEase((t - 5.0) / 1.2) * (1.0 - off) * reveal;
                float stare = InkStep(3.6, 3.9, t) * (1.0 - off) * reveal;
                float jolt = exp(-max(t - 4.9, 0.0) * 4.0) * step(4.9, t) * reveal;

                // le fusain descend du haut de l'image
                float dark = InkEase((t - 1.0) / 1.6) * (1.0 - off);
                float d0 = length((pw - eyeC) * float2(0.50, 1.0)) + 0.22 * (InkFbm(pw * 3.0) - 0.5);
                float sm = InkStep(1.05, 0.12, d0);
                col = lerp(col, INK_BLACK, 0.92 * dark * sm * step(0.62 - 0.55 * sm, tooth));
                col = lerp(col, INK_RED, 0.14 * stare * InkStep(0.5, 1.6, length(p * float2(0.6, 1.0))));

                // couronne de plumes gravées au-dessus de l'œil
                float crownOpen = InkEase((t - 1.5) / 1.0) * (1.0 - off);
                for (int j = 0; j < 11; j++)
                {
                    float fj = float(j);
                    float a = lerp(-0.25, INK_PI + 0.25, fj / 10.0) + 0.04 * sin(ts * 2.0 + fj);
                    float side = cos(a) < 0.0 ? -1.0 : 1.0;
                    float len = (0.36 + 0.30 * sin(INK_PI * fj / 10.0)) * crownOpen;
                    float2 A = eyeC + float2(cos(a) * 0.30, sin(a) * 0.12), B = A + float2(cos(a), sin(a)) * len;
                    float h;
                    float d = InkSegment(pw, A, B, h);
                    float w = (0.075 * pow(max(sin(INK_PI * saturate(h)), 0.0), 0.6) + 0.004) * step(0.01, len);
                    float fill = InkStep(w, w - 0.012, d);
                    float edge = InkStep(0.014, 0.004, abs(d - w + 0.006)) * step(0.02, h) * step(0.004, w);
                    float2 dir = normalize(B - A + 0.0001);
                    float barb = InkHatch(pw - A, -(atan2(dir.y, dir.x) + 0.9 * side), 46.0, 0.30) * fill * InkStep(0.0, max(w, 0.0001), d + 0.02);
                    float3 feather = lerp(INK_PAPER * 0.86, INK_BLACK, 0.75 * barb);
                    feather = lerp(feather, INK_BLACK, InkStep(0.012, 0.0, d) * 0.9);
                    col = lerp(col, feather * (0.9 + 0.14 * tooth), fill * step(0.2, tooth + 0.3));
                    col = lerp(col, INK_BLACK, edge);
                }

                // la carte désignée, et l'ombre couronnée qui se lève derrière elle
                float2 cC = CardCenter(chosen) + jolt * 0.022 * (float2(InkHash1(ts * 31.0), InkHash1(ts * 17.0)) - 0.5);
                float rC = CardTilt(chosen);
                {
                    float2 q = InkRotate(pw - cC, -rC);
                    q.x += 0.012 * (InkFbm(q * 9.0 + 3.0) - 0.5);
                    float body = InkBox(q - float2(0.0, 0.03), float2(hs.x * 1.30, hs.y * 1.12), 0.05);
                    float head = length(q - float2(0.0, hs.y + 0.11)) - 0.105;
                    float cy = hs.y + 0.215 + 0.09 * abs(cos(q.x / 0.105 * INK_PI * 1.5));
                    float crown = max(abs(q.x) - 0.105, max(hs.y + 0.16 - q.y, q.y - cy));
                    float fig = min(body, min(head, crown)) + (InkFbm(q * 14.0) - 0.5) * 0.03;
                    float cut = InkStep(0.0, 0.05, (-hs.y + poss * (2.0 * hs.y + 0.42)) - q.y);
                    col = lerp(col, INK_BLACK, 0.9 * cut * InkStep(0.012, -0.012, fig) * step(0.26, tooth + 0.22));
                }

                // les quatre cartes, distribuées une à une
                for (int k = 0; k < 4; k++)
                {
                    float fi = float(k);
                    float isC = 1.0 - step(0.5, abs(fi - chosen));
                    float deal = InkEase((t - 0.15 - fi * 0.22) / 0.55) * (1.0 - off);
                    float2 c = lerp(CardCenter(fi), cC, isC);
                    float rc = lerp(CardTilt(fi), rC, isC);
                    c.y -= (1.0 - deal) * 1.5;
                    rc += (1.0 - deal) * 0.5;
                    float2 q = InkRotate(pw - c, -rc);
                    float sh = InkBox(q - float2(0.03, -0.04), hs, 0.03);
                    col = lerp(col, INK_BLACK, 0.55 * InkStep(0.05, -0.02, sh) * step(0.33, tooth + 0.1 * InkNoise(p * 50.0)));
                    float d = InkBox(q, hs, 0.03) + (InkFbm(q * 30.0 + fi * 7.0) - 0.5) * 0.008;
                    float mask = InkStep(0.004, -0.004, d);
                    float2 cuv = q / hs * 0.5 + 0.5;
                    cuv += (float2(InkNoise(cuv * 22.0 + ts * 37.0), InkNoise(cuv * 22.0 + 50.0 + ts * 37.0)) - 0.5) * 0.006;
                    cuv = clamp(cuv, 0.002, 0.998);
                    float3 cc = InkFromTexture(SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, float2((fi + cuv.x) / 4.0, cuv.y), 0).rgb);
                    cc = cc * (0.90 + 0.14 * tooth) - 0.03 * InkHash(i.positionCS.xy + ts * 3.3);
                    float grey = dot(cc, float3(0.3, 0.55, 0.15));
                    cc = lerp(cc, grey * 0.82, 0.55 * poss * (1.0 - isC));
                    cc = lerp(cc, cc * float3(1.0, 0.74, 0.68), 0.55 * poss * isC);
                    col = lerp(col, cc, mask);
                }

                // les DEUX yeux du héros désigné deviennent ceux de Melchisédech. Les places viennent du héros de la carte choisie
                // (_Eye0, _Eye1 : x, y dans le repère de la carte, taille ; PossessionCinematic.EyesFor), plus de la place sur la planche :
                // avec le Chien ou le Poisson à la table, la planche change d'ordre (retour de Loïc du 13 décembre : un seul œil, mal placé).
                for (int m = 0; m < 2; m++)
                {
                    float fm = float(m);
                    float4 eh = m == 0 ? _Eye0 : _Eye1;
                    float2 e = cC + InkRotate(eh.xy, rC);
                    float born = 5.4 + 0.25 * fm;
                    float4 ey = Eye(pw, e, max(eh.z, 0.005), rC, InkEase((t - born) / 0.3) * (1.0 - off) * reveal, float2(0.0, 0.0), INK_RED * (1.0 + 0.2 * sin(clock * 9.0)), 0.6, 1.0);
                    col = lerp(col, ey.rgb * (0.93 + 0.10 * tooth), ey.a * step(born, t) * (1.0 - off) * reveal);
                }

                // les fils rouges
                for (int n = 0; n < 5; n++)
                {
                    float fn = float(n) - 2.0;
                    float2 A = eyeC + float2(fn * 0.12, -0.13 + 0.02 * abs(fn));
                    float2 B = cC + InkRotate(float2(fn * 0.095, hs.y - 0.03), rC);
                    float prog = InkEase((t - 4.0 - 0.08 * abs(fn)) / 0.9) * (1.0 - off) * reveal;
                    float h;
                    float2 pv = pw + float2(0.006 * sin(pw.y * 40.0 + fn * 3.0 + ts * 20.0 * jolt), 0.0);
                    float d = InkSegment(pv, A, B, h);
                    float thread = InkStep(0.0065, 0.0025, d) * step(h, prog) * step(0.001, prog);
                    col = lerp(col, INK_RED * 1.05, thread * step(0.18, tooth + 0.3));
                    float knot = InkStep(0.014, 0.008, length(pw - B)) * step(0.98, prog);
                    col = lerp(col, INK_BLACK, knot);
                }

                // l'œil de Melchisédech
                // version des loyaux : l'œil se referme plus tôt, sans avoir choisi
                float closeAt = lerp(5.2, 8.3, reveal);
                float bigOpen = InkEase((t - 2.0) / 0.5) * (1.0 - InkStep(closeAt, closeAt + 0.5, t));
                float2 seek = float2(sin((t - 2.4) * 3.2) * 0.95, -0.55);
                float2 lockOn = normalize(cC - eyeC) * 0.85;
                float pulse = stare * (0.5 + 0.5 * sin(clock * 9.0));
                float4 big = Eye(pw, eyeC, 0.36, 0.0, bigOpen, lerp(seek, lockOn, stare), INK_RED * (1.0 + 0.25 * pulse), 0.9, 1.0);
                col = lerp(col, big.rgb * (0.93 + 0.10 * tooth), big.a * step(2.0, t) * (1.0 - InkStep(closeAt + 0.45, closeAt + 0.5, t)));

                // la phrase, écrite à l'encre de gauche à droite
                float2 tuv = float2((pw.x + 1.25) / 2.5, (pw.y + 0.845) / 0.15625 + 0.5);
                if (tuv.x > 0.0 && tuv.x < 1.0 && tuv.y > 0.0 && tuv.y < 1.0)
                {
                    float ta = SAMPLE_TEXTURE2D_LOD(_TextTex, sampler_TextTex, tuv, 0).a;
                    float rev = InkStep(0.0, 0.04, InkEase((t - 6.3) / 1.6) * 1.08 - tuv.x + 0.05 * (InkFbm(pw * 12.0) - 0.5));
                    col = lerp(col, INK_BLACK, ta * rev * (1.0 - off) * (0.80 + 0.2 * step(0.3, tooth + 0.25)));
                }

                // vignette au fusain
                float v = InkStep(0.9, 1.9, length(p * float2(0.62, 1.0)));
                col = lerp(col, INK_BLACK, v * 0.6 * step(0.25, tooth + 0.35 * v));
                return half4(InkToOutput(col), 1.0);
            }
            ENDHLSL
        }
    }
}
