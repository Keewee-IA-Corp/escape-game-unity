// Brume au sol de l'île (Kiri) — brouillard volumétrique léger, compatible WebGL 2 et mobile.
// Dessiné sur une boîte qui englobe l'île (faces arrière, sans test de profondeur) : pour chaque pixel, on marche
// le long du rayon caméra → décor (profondeur de la scène) en 8 pas, en cumulant une densité qui
// - décroît avec l'altitude (nappe posée sur l'île, plus fine au-dessus de _BaseHeight),
// - s'efface au-delà du rivage (ellipse de l'île),
// - est modulée par un bruit fractal qui dérive avec le vent (volutes).
// Couleur : gris brume, éclaircie à contre-jour du soleil. Aucun compute shader, une texture, pas de passe dédiée.
Shader "KiriNoShima/GroundFog"
{
    Properties
    {
        _Color ("Couleur de la brume", Color) = (0.8, 0.83, 0.86, 1)
        _Density ("Densité au sol (par mètre)", Range(0, 0.4)) = 0.09
        _BaseHeight ("Hauteur de la nappe (m)", Float) = 3.5
        _Falloff ("Épaisseur au-dessus de la nappe (m)", Float) = 2.5
        [NoScaleOffset] _NoiseTex ("Bruit (tuilable)", 2D) = "gray" {}
        _NoiseScale ("Échelle du bruit (1/m)", Float) = 0.035
        _NoiseStrength ("Force des volutes", Range(0, 1)) = 0.85
        _Wind ("Dérive du bruit (xy, z = 2e octave)", Vector) = (0.006, 0.003, 0.011, 0)
        _Ellipse ("Île : centre xz, demi-axes", Vector) = (0, 0, 30, 20)
        _ClearBox ("Zone sans brume : xz min, xz max (grotte)", Vector) = (0, 0, 0, 0)
        _EdgeFade ("Fondu au-delà du rivage (fraction)", Float) = 0.18
        _MaxDistance ("Distance de marche max (m)", Float) = 90
        _Floor ("Surface de l'eau (m) : la marche s'arrête là (l'eau n'écrit pas la profondeur)", Float) = 0.05
        _SunScatter ("Éclat à contre-jour", Range(0, 1)) = 0.35
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "GroundFog"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Front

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
                float _Density;
                float _BaseHeight;
                float _Falloff;
                float _NoiseScale;
                half _NoiseStrength;
                float4 _Wind;
                float4 _Ellipse;
                float4 _ClearBox;
                float _EdgeFade;
                float _MaxDistance;
                float _Floor;
                half _SunScatter;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }

            #define STEPS 8

            half4 frag(Varyings i) : SV_Target
            {
                float3 cam = GetCameraPositionWS();
                float3 dir = normalize(i.positionWS - cam);
                float2 suv = GetNormalizedScreenSpaceUV(i.positionCS);
                float eye = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams);
                float3 fwd = -UNITY_MATRIX_V[2].xyz;
                float dist = min(eye / max(dot(dir, fwd), 1e-3), _MaxDistance);
                // l'eau est transparente : sans ça, le rayon descendrait jusqu'au fond et la brume « coulerait » sous la mer
                if (dir.y < -1e-4 && cam.y > _Floor) dist = min(dist, (_Floor - cam.y) / dir.y);
                // départ à l'entrée de la nappe (caméra haute) : les pas restent dans la brume
                float top = _BaseHeight + _Falloff * 4;
                float start = 0;
                if (cam.y > top && dir.y < -1e-4) start = min(dist, (top - cam.y) / dir.y);

                float stepLen = (dist - start) / STEPS;
                float2 drift = _Time.y * _Wind.xy;
                float optical = 0;
                [unroll]
                for (int k = 0; k < STEPS; k++)
                {
                    // segment k : hauteur intégrée par la règle de Simpson (dégradé lisse sans bruit de tramage),
                    // bruit et rivage lus au milieu du segment
                    float t0 = start + k * stepLen;
                    float3 p = cam + dir * (t0 + 0.5 * stepLen);
                    float y0 = cam.y + dir.y * t0, y1 = y0 + dir.y * stepLen;
                    float h = (exp(-max(y0 - _BaseHeight, 0) / _Falloff) + 4 * exp(-max(p.y - _BaseHeight, 0) / _Falloff)
                             + exp(-max(y1 - _BaseHeight, 0) / _Falloff)) / 6;
                    float2 q = (p.xz - _Ellipse.xy) / _Ellipse.zw;
                    float e = length(q);
                    float mask = 1 - smoothstep(1 - _EdgeFade, 1 + _EdgeFade * 0.6, e);
                    // grotte : pas de brume dedans, fondu sur 2 m autour
                    float2 out2 = max(max(_ClearBox.xy - p.xz, p.xz - _ClearBox.zw), 0);
                    mask *= lerp(1, smoothstep(0, 2, length(out2)), step(_ClearBox.x, _ClearBox.z - 1e-3));
                    float n = SAMPLE_TEXTURE2D_LOD(_NoiseTex, sampler_NoiseTex, p.xz * _NoiseScale + drift, 0).r;
                    float n2 = SAMPLE_TEXTURE2D_LOD(_NoiseTex, sampler_NoiseTex, p.zx * (_NoiseScale * 2.3) - _Time.y * _Wind.z, 0).r;
                    float vol = saturate((n * 0.65 + n2 * 0.35 - 0.5) * 2.6 + 0.5);   // volutes contrastées, moyenne ~0,5
                    optical += _Density * h * mask * lerp(1, vol * 2, _NoiseStrength) * stepLen;
                }
                half alpha = 1 - exp(-optical);

                Light sun = GetMainLight();
                half fwdScatter = pow(saturate(dot(dir, sun.direction)), 6) * _SunScatter;
                half3 col = _Color.rgb * (0.85 + 0.15 * saturate(dir.y * 4 + 0.5)) + sun.color * fwdScatter * 0.35;
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
