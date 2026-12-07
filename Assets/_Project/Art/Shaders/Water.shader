// Eau du lac — URP, léger et compatible WebGL 2.
// - Couleur selon la profondeur (texture de profondeur de la caméra), transparence près des rives
// - Ondulation : deux normal maps qui défilent en sens contraires
// - Reflet du ciel / de l'île (sonde de réflexion) avec effet de Fresnel, reflet du soleil
// - Ombres reçues, fine ligne d'écume au contact du rivage, brouillard
Shader "KiriNoShima/Water"
{
    Properties
    {
        _ShallowColor ("Couleur peu profonde", Color) = (0.22, 0.38, 0.36, 0.35)
        _DeepColor ("Couleur profonde", Color) = (0.03, 0.09, 0.13, 1)
        _DepthDistance ("Profondeur de transition (m)", Float) = 3.5
        [Normal][NoScaleOffset] _NormalMap ("Normal map (tuilable)", 2D) = "bump" {}
        _NormalTiling ("Taille d'une vaguelette (m)", Float) = 9
        _NormalStrength ("Force des vaguelettes", Range(0, 2)) = 0.6
        _WaveSpeed ("Vitesse", Float) = 0.035
        _Distortion ("Distorsion de la profondeur", Range(0, 1)) = 0.25
        _ReflectionStrength ("Force du reflet", Range(0, 2)) = 1
        _Roughness ("Rugosité du reflet", Range(0, 1)) = 0.06
        _SpecPower ("Netteté du reflet du soleil", Float) = 600
        _SpecIntensity ("Intensité du reflet du soleil", Float) = 3
        _FoamColor ("Écume", Color) = (0.9, 0.93, 0.9, 0.6)
        _FoamDistance ("Largeur de l'écume (m)", Float) = 0.35
        _EdgeFade ("Fondu au bord (m)", Float) = 0.25
        _FoamBandWidth ("Largeur de la ligne d'écume (m)", Float) = 1.2
        _FoamBandSpeed ("Vitesse des vaguelettes d'écume", Float) = 0.35
        _FoamBandCount ("Nombre de vaguelettes sur la largeur", Float) = 2.5
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        LOD 200

        Pass
        {
            Name "WaterForward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                float _DepthDistance;
                float _NormalTiling;
                half _NormalStrength;
                float _WaveSpeed;
                half _Distortion;
                half _ReflectionStrength;
                half _Roughness;
                half _SpecPower;
                half _SpecIntensity;
                half4 _FoamColor;
                float _FoamDistance;
                float _EdgeFade;
                float _FoamBandWidth;
                float _FoamBandSpeed;
                float _FoamBandCount;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float4 screenPos : TEXCOORD1;
                half fogFactor : TEXCOORD2;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.positionWS = p.positionWS;
                o.screenPos = ComputeScreenPos(p.positionCS);
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                return o;
            }

            half3 SampleWaterNormal(float2 xz)
            {
                float t = _Time.y * _WaveSpeed;
                float2 uv1 = xz / _NormalTiling + float2(t, t * 0.6);
                float2 uv2 = xz / (_NormalTiling * 2.7) + float2(-t * 0.7, t * 0.4);
                half3 n1 = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uv1));
                half3 n2 = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, uv2));
                half2 d = (n1.xy + n2.xy * 0.8) * _NormalStrength;
                // Normale tangente (x, y) → monde : la surface est horizontale (y en haut)
                return normalize(half3(d.x, 1.0, d.y));
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 viewDirWS = normalize(GetWorldSpaceViewDir(i.positionWS));
                half3 n = SampleWaterNormal(i.positionWS.xz);

                // --- Profondeur de l'eau sous ce pixel ---
                float2 screenUV = i.screenPos.xy / i.screenPos.w;
                float surfaceEye = i.screenPos.w;
                float2 distortedUV = screenUV + n.xz * _Distortion * 0.05;
                float sceneEye = LinearEyeDepth(SampleSceneDepth(distortedUV), _ZBufferParams);
                if (sceneEye < surfaceEye) { distortedUV = screenUV; sceneEye = LinearEyeDepth(SampleSceneDepth(screenUV), _ZBufferParams); }
                float depth = max(0, sceneEye - surfaceEye);
                // Profondeur verticale approximative (le regard rasant allonge le trajet)
                float vertical = depth * saturate(abs(viewDirWS.y) + 0.15);
                half depthT = saturate(vertical / _DepthDistance);

                half3 waterCol = lerp(_ShallowColor.rgb, _DeepColor.rgb, depthT);
                half alpha = lerp(_ShallowColor.a, _DeepColor.a, depthT);

                // --- Lumière principale et ombres ---
                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light sun = GetMainLight(shadowCoord);
                half shadow = lerp(0.55, 1.0, sun.shadowAttenuation);
                half3 ambient = SampleSH(half3(0, 1, 0));
                waterCol *= (ambient * 0.9 + sun.color * saturate(sun.direction.y + 0.2) * 0.35) * shadow;

                // --- Reflet (sonde de réflexion / ciel) avec Fresnel ---
                half3 r = reflect(-viewDirWS, n);
                r.y = abs(r.y);
                half3 refl = GlossyEnvironmentReflection(r, _Roughness, 1.0) * _ReflectionStrength;
                half fresnel = 0.02 + 0.98 * pow(1.0 - saturate(dot(n, viewDirWS)), 5.0);
                half3 col = lerp(waterCol, refl, fresnel);
                alpha = saturate(max(alpha, fresnel));

                // --- Reflet du soleil ---
                half3 h = normalize(sun.direction + viewDirWS);
                half spec = pow(saturate(dot(n, h)), _SpecPower) * _SpecIntensity * sun.shadowAttenuation;
                col += sun.color * spec;
                alpha = saturate(alpha + spec);

                // --- Écume du rivage (plage, rochers, pontons) ---
                // 1) liseré collé au bord ; 2) vaguelettes d'écume qui avancent vers la rive et s'effacent en arrivant,
                //    déchirées par un bruit lent (normales de l'eau, échelle plus large) : une seule passe, sans texture opaque.
                half contact = saturate(1.0 - vertical / _FoamDistance);
                float band01 = saturate(vertical / _FoamBandWidth);
                float2 bn = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap, i.positionWS.xz * 0.11 + float2(_Time.y * 0.013, -_Time.y * 0.009))).xy;
                float wave = frac(band01 * _FoamBandCount + _Time.y * _FoamBandSpeed + bn.x * 0.35);
                half lines = smoothstep(0.62, 0.86, wave) * (1.0 - smoothstep(0.86, 0.98, wave));
                half breakup = saturate(bn.y * 4.0 + 0.55);
                half bands = lines * breakup * (1.0 - band01) * (1.0 - band01 * 0.4);
                half foamNoise = saturate(n.x * 6.0 + 0.5);
                half foam = saturate(contact * foamNoise + bands * 0.9);
                col = lerp(col, _FoamColor.rgb * (ambient + sun.color * 0.5), foam * _FoamColor.a);
                alpha = max(alpha, foam * _FoamColor.a);
                alpha *= saturate(depth / _EdgeFade);

                col = MixFog(col, i.fogFactor);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
