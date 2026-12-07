// Rayon de soleil factice (« god ray ») : plan additif très transparent, orienté le long de la lumière du soleil.
// Fondu sur les bords et aux deux bouts (UV), effacé quand on le voit par la tranche ou de trop près, léger
// scintillement lent. Une passe, pas de texture : peu coûteux en WebGL / mobile.
Shader "KiriNoShima/GodRay"
{
    Properties
    {
        _Color ("Couleur (HDR)", Color) = (1, 0.85, 0.6, 1)
        _Intensity ("Intensité", Range(0, 1)) = 0.12
        _NearFade ("Fondu près de la caméra (m)", Float) = 5
        _Flicker ("Scintillement", Range(0, 1)) = 0.25
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "GodRay"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Intensity;
                float _NearFade;
                half _Flicker;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half fade : TEXCOORD1; half fogFactor : TEXCOORD2; float seed : TEXCOORD3; };

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs p = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = p.positionCS;
                o.uv = v.uv;
                float3 n = normalize(TransformObjectToWorldNormal(v.normalOS));
                float3 toCam = GetCameraPositionWS() - p.positionWS;
                float dist = length(toCam);
                half facing = saturate(abs(dot(n, toCam / max(dist, 1e-3))) * 1.6 - 0.1);   // vu par la tranche : invisible
                half nearF = saturate((dist - 1.5) / max(_NearFade, 0.01));
                o.fade = facing * nearF;
                o.fogFactor = ComputeFogFactor(p.positionCS.z);
                float3 origin = TransformObjectToWorld(float3(0, 0, 0));
                o.seed = origin.x * 0.37 + origin.z * 0.21;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                half across = sin(i.uv.x * PI);                                       // bords doux
                across *= across;
                half along = smoothstep(0.0, 0.15, i.uv.y) * (1.0 - smoothstep(0.2, 0.75, i.uv.y));   // s'éteint bien avant le ciel   // pied et sommet fondus
                half streaks = 0.75 + 0.25 * sin(i.uv.x * 23.0 + i.seed * 5.0);         // fines stries dans le faisceau
                half flick = 1.0 - _Flicker * (0.5 + 0.5 * sin(_Time.y * 0.45 + i.seed * 3.0));
                half a = across * along * streaks * flick * i.fade * _Intensity;
                half3 col = _Color.rgb * a;
                col = MixFogColor(col, half3(0, 0, 0), i.fogFactor);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
