// Mur de brume (Kiri) — anneau transparent, bruit animé, fondu doux au contact de l'eau et quand
// la caméra s'en approche. Léger : 2 échantillons de texture, pas de lumière par pixel. Compatible WebGL 2.
Shader "KiriNoShima/FogWall"
{
    Properties
    {
        _Color ("Couleur", Color) = (0.82, 0.85, 0.88, 1)
        _Opacity ("Opacité", Range(0, 1)) = 0.95
        [NoScaleOffset] _NoiseTex ("Bruit (tuilable)", 2D) = "gray" {}
        _NoiseScale ("Échelle du bruit (répétitions autour de l'anneau)", Float) = 14
        _Speed ("Vitesse", Float) = 0.012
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
                half _Opacity;
                float _NoiseScale;
                float _Speed;
                float _SoftDistance;
                float _NearFade;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 screenPos : TEXCOORD1; float3 positionWS : TEXCOORD2; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.screenPos = ComputeScreenPos(p.positionCS);
                o.uv = v.uv;   // u : tour de l'anneau (0..1), v : hauteur (0..1)
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y * _Speed;
                float2 uv1 = float2(i.uv.x * _NoiseScale + t, i.uv.y * 1.6 - t * 0.3);
                float2 uv2 = float2(i.uv.x * _NoiseScale * 2.3 - t * 1.7, i.uv.y * 3.1 + t * 0.2);
                half n = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, uv1).r * 0.65 + SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, uv2).r * 0.35;

                // Profil vertical : dense en bas, s'effiloche vers le haut
                half profile = saturate(1.0 - smoothstep(0.35, 1.0, i.uv.y + (n - 0.5) * 0.35));
                half alpha = _Opacity * profile * (0.55 + 0.45 * n);

                // Fondu au contact de l'eau / du relief
                float2 suv = i.screenPos.xy / i.screenPos.w;
                float sceneEye = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams);
                float eye = i.screenPos.w;
                alpha *= saturate((sceneEye - eye) / _SoftDistance);
                // Fondu quand la caméra s'approche (le joueur « entre » dans la brume au lieu de traverser un plan)
                alpha *= saturate((eye - 1.0) / _NearFade);

                // Teinte : la brume capte un peu la lumière dorée du soleil
                Light sun = GetMainLight();
                half3 col = _Color.rgb * (0.85 + 0.25 * n) + sun.color * 0.06;
                return half4(col, saturate(alpha));
            }
            ENDHLSL
        }
    }
    FallBack Off
}
