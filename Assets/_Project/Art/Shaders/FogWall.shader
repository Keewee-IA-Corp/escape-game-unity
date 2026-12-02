// Mur de brume (Kiri) — banc de nuages gris : anneau transparent, formes nuageuses par seuil doux sur un bruit
// fractal animé (bords effilochés et translucides, cœur dense), sommet bosselé, éclairage simulé (haut clair,
// bas gris). Plusieurs anneaux concentriques (avant, milieu, arrière) donnent l'épaisseur.
// _Phase : avance supplémentaire du bruit, accumulée par FogController (brassage pendant le recul à l'éveil d'une rune).
// Léger : 3 échantillons de texture, pas de lumière par pixel. Compatible WebGL 2.
Shader "KiriNoShima/FogWall"
{
    Properties
    {
        _Color ("Gris du bas", Color) = (0.55, 0.58, 0.62, 1)
        _TopColor ("Gris clair du haut", Color) = (0.86, 0.87, 0.9, 1)
        _Opacity ("Opacité", Range(0, 1)) = 0.95
        _Density ("Densité (seuil des nuages)", Range(0, 1)) = 0.6
        _Softness ("Douceur des bords", Range(0.02, 1)) = 0.35
        [NoScaleOffset] _NoiseTex ("Bruit (tuilable)", 2D) = "gray" {}
        _NoiseScale ("Échelle du bruit (répétitions autour de l'anneau)", Float) = 10
        _Speed ("Vitesse", Float) = 0.01
        _Phase ("Avance du brassage (pilotée par script)", Float) = 0
        _Seed ("Décalage du bruit (par anneau)", Float) = 0
        _SoftDistance ("Fondu au contact (m)", Float) = 6
        _NearFade ("Fondu près de la caméra (m)", Float) = 8
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "FogWall"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _TopColor;
                half _Opacity;
                half _Density;
                half _Softness;
                float _NoiseScale;
                float _Speed;
                float _Phase;
                float _Seed;
                float _SoftDistance;
                float _NearFade;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 screenPos : TEXCOORD1; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.screenPos = ComputeScreenPos(p.positionCS);
                o.uv = v.uv;   // u : tour de l'anneau (0..1), v : hauteur (0..1)
                return o;
            }

            half Noise(float2 uv) { return SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, uv).r; }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y * _Speed + _Phase;
                float u = i.uv.x * _NoiseScale + _Seed;
                // Grandes masses qui dérivent lentement + détail qui monte (volutes)
                half big = Noise(float2(u * 0.5 + t, i.uv.y * 0.8 - t * 0.2));
                half mid = Noise(float2(u * 1.3 - t * 1.4, i.uv.y * 2.0 - t * 0.6 + _Seed * 0.37));
                half fine = Noise(float2(u * 3.1 + t * 2.2, i.uv.y * 4.5 - t * 1.3));
                half n = big * 0.55 + mid * 0.3 + fine * 0.15;

                // Profil vertical : dense en bas, sommet bosselé (le bruit des grandes masses découpe le haut)
                half top = 0.55 + big * 0.45;                                // hauteur locale du banc (0..1)
                half vertical = 1.0 - smoothstep(top - 0.35, top, i.uv.y);
                half density = n * vertical + (1.0 - i.uv.y) * 0.25;         // le pied du banc reste plein

                // Nuages : seuil doux → cœur opaque, bords effilochés translucides
                half cloud = smoothstep(1.0 - _Density - _Softness * 0.5, 1.0 - _Density + _Softness * 0.5, density);

                // Sommet qui s'effiloche : au-dessus d'une limite irrégulière (grandes masses + volutes), les nuages
                // se dissolvent en lambeaux translucides et l'opacité est nulle bien avant le bord de l'anneau
                // (sinon, vu d'en dessous, le haut du banc dessinait un arc net, comme un mur arrondi).
                half ragged = (big - 0.5) * 0.30 + (mid - 0.5) * 0.22 + (fine - 0.5) * 0.12;
                half fadeTop = 1.0 - smoothstep(0.42, 0.86, i.uv.y + ragged);
                // Lambeaux : dans la zone de fondu, seuls les creux de bruit fin gardent un peu de matière
                half wisps = lerp(saturate((fine + mid * 0.6 - 0.55) * 2.0), 1.0, fadeTop);
                cloud *= fadeTop * wisps;
                cloud *= 1.0 - smoothstep(0.9, 0.98, i.uv.y);   // garde-fou : rien au bord géométrique
                half alpha = _Opacity * cloud;

                // Fondu au contact de l'eau / du relief
                float2 suv = i.screenPos.xy / i.screenPos.w;
                float sceneEye = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams);
                float eye = i.screenPos.w;
                alpha *= saturate((sceneEye - eye) / _SoftDistance);
                // Fondu quand la caméra s'approche (le joueur « entre » dans la brume au lieu de traverser un plan)
                alpha *= saturate((eye - 1.0) / _NearFade);

                // Éclairage simulé : bosses des volutes claires (soleil), creux et pied plus gris.
                // Le relief vient du bruit : masses (big) et volutes (mid) éclairées par le haut.
                Light sun = GetMainLight();
                half bump = saturate((big - 0.35) * 1.6) * 0.55 + saturate((mid - 0.4) * 2.0) * 0.45;
                half light = saturate(i.uv.y * 0.45 + bump * 0.75 - 0.1 + (1.0 - cloud) * 0.3);
                half3 col = lerp(_Color.rgb, _TopColor.rgb, light) + sun.color * 0.04 * light;
                return half4(col, saturate(alpha));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
