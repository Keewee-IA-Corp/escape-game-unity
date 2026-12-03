// Petite cascade : ruban transparent, filets d'eau qui défilent vers le bas (bruit étiré), écume claire
// en haut et en bas, bords effilés. Sans éclairage par pixel, 2 échantillons de texture. Compatible WebGL 2.
// UV : u en travers du ruban (0..1), v le long de la chute (0 = lèvre en haut, 1 = surface de l'étang).
Shader "KiriNoShima/Waterfall"
{
    Properties
    {
        _Color ("Eau", Color) = (0.62, 0.78, 0.82, 1)
        _FoamColor ("Écume", Color) = (0.95, 0.98, 1, 1)
        [NoScaleOffset] _NoiseTex ("Bruit (tuilable)", 2D) = "gray" {}
        _Speed ("Vitesse de chute", Float) = 1.3
        _Opacity ("Opacité", Range(0, 1)) = 0.8
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Waterfall"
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

            TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _FoamColor;
                float _Speed;
                half _Opacity;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float t = _Time.y * _Speed;
                // Filets : bruit très étiré dans le sens de la chute, deux couches à vitesses différentes
                half a = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, float2(i.uv.x * 1.3, i.uv.y * 0.25 - t * 0.55)).r;
                half b = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, float2(i.uv.x * 2.7 + 0.37, i.uv.y * 0.4 - t)).r;
                half streaks = saturate((a * 0.6 + b * 0.6 - 0.35) * 1.8);
                // Bords effilés, plus étroits en haut (le filet s'élargit en tombant)
                half across = abs(i.uv.x - 0.5) * 2.0;
                half width = lerp(0.65, 1.0, i.uv.y);
                half edge = 1.0 - smoothstep(width * 0.55, width, across + (b - 0.5) * 0.25);
                // Écume : à la lèvre et surtout au pied de la chute
                half foam = saturate(smoothstep(0.75, 1.0, i.uv.y) * (0.6 + b) + smoothstep(0.12, 0.0, i.uv.y) * 0.5);
                half3 col = lerp(_Color.rgb, _FoamColor.rgb, saturate(foam + streaks * 0.45));
                // Teinte de la lumière principale (soleil doré / ciel du soir)
                Light sun = GetMainLight();
                col *= lerp(0.55, 1.0, saturate(sun.color.r * 0.5 + 0.5)) * (0.7 + 0.3 * saturate(sun.direction.y * 2.0));
                half alpha = _Opacity * edge * saturate(0.35 + streaks * 0.75 + foam * 0.6);
                alpha *= smoothstep(0.0, 0.04, i.uv.y);   // naît à la lèvre sans arête
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
