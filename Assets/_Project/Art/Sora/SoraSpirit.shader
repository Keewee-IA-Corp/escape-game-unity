// Esprit de Sora (phase 36) : texture du personnage désaturée et teintée de violet, translucide,
// contour lumineux (Fresnel) et dissolution en paillettes (_SoraFade global : 1 = visible, 0 = dissoute).
// Passe 1 : profondeur seule (évite de voir l'intérieur du corps à travers lui-même). Passe 2 : couleur mélangée.
Shader "KiriNoShima/SoraSpirit"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}
        _Tint ("Teinte", Color) = (0.80, 0.66, 1.0, 1)
        _RimColor ("Contour", Color) = (0.78, 0.50, 1.0, 1)
        _RimPower ("Finesse du contour", Range(0.5, 8)) = 2.4
        _Glow ("Lueur propre", Range(0, 2)) = 0.35
        _Alpha ("Opacité", Range(0, 1)) = 0.62
        _Desaturate ("Désaturation", Range(0, 1)) = 0.55
        _Cutoff ("Seuil alpha", Range(0, 1)) = 0.35
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Faces", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _Tint; half4 _RimColor; half _RimPower; half _Glow; half _Alpha; half _Desaturate; half _Cutoff; half _Cull;
        CBUFFER_END
        // Globaux pilotés par SoraSpirit
        float _SoraFade; float _SoraPulse; float _SoraScale; float4 _SoraRoot;

        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
        struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; float3 viewWS : TEXCOORD2; float3 noisePos : TEXCOORD3; };

        float Hash(float3 p) { p = frac(p * 0.3183099 + 0.1); p *= 17.0; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
        float Noise(float3 x)
        {
            float3 i = floor(x), f = frac(x); f = f * f * (3.0 - 2.0 * f);
            return lerp(lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                        lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
        }
        // Dissolution : du bas vers le haut, bordée de bruit ; renvoie la distance au front (< 0 : dissous)
        float Dissolve(float3 p)
        {
            float n = Noise(p * 9.0) * 0.6 + Noise(p * 23.0) * 0.4;
            float h = saturate(p.y * 0.9 + 0.05);
            return (n * 0.55 + h * 0.45) - (1.0 - _SoraFade) * 1.08;
        }

        Varyings Vert(Attributes v)
        {
            Varyings o;
            float3 ws = TransformObjectToWorld(v.positionOS.xyz);
            o.positionCS = TransformWorldToHClip(ws);
            o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
            o.normalWS = TransformObjectToWorldNormal(v.normalOS);
            o.viewWS = GetWorldSpaceViewDir(ws);
            // Position de bruit attachée au personnage (pieds de l'esprit), ramenée à sa taille (0 aux pieds, ~1 à la tête)
            o.noisePos = (ws - _SoraRoot.xyz) / max(_SoraScale, 0.01);
            return o;
        }
        ENDHLSL

        Pass
        {
            Name "SpiritDepth"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZWrite On ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragDepth
            half4 FragDepth(Varyings i) : SV_Target
            {
                half a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a;
                clip(a - _Cutoff);
                clip(Dissolve(i.noisePos));
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "SpiritColor"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off ZTest LEqual Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragColor
            half4 FragColor(Varyings i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                clip(tex.a - 0.02);
                float d = Dissolve(i.noisePos);
                clip(d);
                half gray = dot(tex.rgb, half3(0.299, 0.587, 0.114));
                half3 col = lerp(tex.rgb, gray.xxx * 1.15, _Desaturate) * _Tint.rgb;
                float3 n = normalize(i.normalWS), vdir = normalize(i.viewWS);
                half rim = pow(1.0 - saturate(abs(dot(n, vdir))), _RimPower);
                half pulse = 1.0 + _SoraPulse * 0.6;
                col += _RimColor.rgb * rim * 1.4 * pulse + _Tint.rgb * _Glow * pulse * 0.5;
                // Front de dissolution : liseré lumineux
                half edge = 1.0 - saturate(d / 0.07);
                col = lerp(col, half3(1.0, 0.82, 1.0) * 2.2, edge * step(_SoraFade, 0.995));
                half alpha = saturate((_Alpha + rim * 0.45) * tex.a + edge * 0.6);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
