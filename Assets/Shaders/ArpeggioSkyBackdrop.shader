Shader "Arpeggio/SkyBackdrop"
{
    Properties
    {
        _TopColor ("Top Twilight Color", Color) = (0.12, 0.13, 0.25, 1)
        _MidColor ("Mid Blossom Color", Color) = (0.48, 0.30, 0.42, 1)
        _HorizonColor ("Horizon Warm Glow", Color) = (0.94, 0.74, 0.60, 1)
        _SunColor ("Sun Halo Color", Color) = (1.0, 0.90, 0.78, 1)
        _SunPos ("Sun UV Position", Vector) = (0.64, 0.62, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Background" }
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _MidColor;
                half4 _HorizonColor;
                half4 _SunColor;
                float4 _SunPos;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half v = saturate(IN.uv.y);
                half3 lower = lerp(_HorizonColor.rgb, _MidColor.rgb, smoothstep(0.0h, 0.52h, v));
                half3 sky = lerp(lower, _TopColor.rgb, smoothstep(0.45h, 1.0h, v));

                // Soft atmospheric sun/moon glow halo
                float2 d = (IN.uv - _SunPos.xy) * float2(1.77, 1.0);
                float dist = length(d);
                half halo = exp(-dist * 4.5h) * 0.48h + smoothstep(0.09h, 0.04h, dist) * 0.65h;
                sky += _SunColor.rgb * halo;

                return half4(sky, 1.0h);
            }
            ENDHLSL
        }
    }
}
