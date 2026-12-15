Shader "Arpeggio/SoftPainterly"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.85, 0.78, 0.80, 1)
        _DetailColor ("Painterly Detail Tint", Color) = (0.68, 0.62, 0.72, 1)
        _ShadowTint ("Shadow Tint", Color) = (0.24, 0.20, 0.38, 1)
        _RimColor ("Rim Color", Color) = (1.0, 0.86, 0.90, 1)
        _RimPower ("Rim Power", Range(0.5, 8.0)) = 3.0
        _RimStrength ("Rim Strength", Range(0.0, 2.0)) = 0.50
        _BottomDarken ("Bottom Darken", Range(0.0, 0.85)) = 0.32
        _GrainScale ("World Brush Scale", Range(0.1, 4.0)) = 0.55
        _GrainStrength ("World Brush Strength", Range(0.0, 0.45)) = 0.18
        [HDR] _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 200

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _DetailColor;
            half4 _ShadowTint;
            half4 _RimColor;
            half  _RimPower;
            half  _RimStrength;
            half  _BottomDarken;
            half  _GrainScale;
            half  _GrainStrength;
            half4 _EmissionColor;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 viewDirWS  : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
            };

            // Soft organic painterly noise in world space (eliminates flat plastic surfaces!)
            half PainterlyNoise(float3 p)
            {
                float n1 = sin(p.x * 1.7 + cos(p.y * 2.1 + p.z * 1.3)) * 0.5 + 0.5;
                float n2 = cos(p.x * 3.9 - p.y * 3.2 + sin(p.z * 2.7)) * 0.5 + 0.5;
                return (half)(n1 * 0.65 + n2 * 0.35);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = NormalizeNormalPerVertex(normInputs.normalWS);
                OUT.viewDirWS = GetWorldSpaceNormalizeViewDir(posInputs.positionWS);
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half3 N = normalize(IN.normalWS);
                half3 V = normalize(IN.viewDirWS);
                Light mainLight = GetMainLight();
                half3 L = normalize(mainLight.direction);

                half brush = PainterlyNoise(IN.positionWS * _GrainScale);
                half3 albedo = lerp(_BaseColor.rgb, _BaseColor.rgb * _DetailColor.rgb, brush * _GrainStrength);

                half ndotl = dot(N, L) * 0.5h + 0.5h;
                half softBand = smoothstep(0.20h, 0.80h, ndotl);
                half3 litColor = lerp(albedo * _ShadowTint.rgb, albedo * mainLight.color, softBand);
                half3 amb = SampleSH(N) * albedo * 0.38h;

                half upMask = saturate(N.y * 0.5h + 0.5h);
                half bottomFactor = lerp(1.0h - _BottomDarken, 1.0h, upMask);

                half fresnel = pow(1.0h - saturate(dot(N, V)), _RimPower);
                half3 rim = _RimColor.rgb * fresnel * _RimStrength;

                half3 col = (litColor + amb) * bottomFactor + rim + _EmissionColor.rgb;
                col = MixFog(col, IN.fogFactor);
                return half4(col, _BaseColor.a);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
