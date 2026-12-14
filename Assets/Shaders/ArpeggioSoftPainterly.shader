Shader "Arpeggio/SoftPainterly"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.85, 0.78, 0.80, 1)
        _ShadowTint ("Shadow Tint", Color) = (0.28, 0.24, 0.42, 1)
        _RimColor ("Rim Color", Color) = (1.0, 0.86, 0.90, 1)
        _RimPower ("Rim Power", Range(0.5, 8.0)) = 3.2
        _RimStrength ("Rim Strength", Range(0.0, 2.0)) = 0.45
        _BottomDarken ("Bottom Darken", Range(0.0, 0.85)) = 0.28
        [HDR] _EmissionColor ("Emission Color", Color) = (0, 0, 0, 1)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 200

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS   : TEXCOORD0;
                float3 viewDirWS  : TEXCOORD1;
                float  fogFactor  : TEXCOORD2;
                float  localY     : TEXCOORD3;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _ShadowTint;
                half4 _RimColor;
                half  _RimPower;
                half  _RimStrength;
                half  _BottomDarken;
                half4 _EmissionColor;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.normalWS = NormalizeNormalPerVertex(normInputs.normalWS);
                OUT.viewDirWS = GetWorldSpaceNormalizeViewDir(posInputs.positionWS);
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                OUT.localY = IN.positionOS.y;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half3 N = normalize(IN.normalWS);
                half3 V = normalize(IN.viewDirWS);
                Light mainLight = GetMainLight();
                half3 L = normalize(mainLight.direction);

                // Soft painterly wrapped diffuse
                half ndotl = dot(N, L) * 0.5h + 0.5h;
                half softBand = smoothstep(0.22h, 0.78h, ndotl);
                half3 litColor = lerp(_BaseColor.rgb * _ShadowTint.rgb, _BaseColor.rgb * mainLight.color, softBand);

                // Subtle ambient lift
                half3 amb = SampleSH(N) * _BaseColor.rgb * 0.35h;

                // Soft underside grounding (eliminates flat toy-block appearance)
                half upMask = saturate(N.y * 0.5h + 0.5h);
                half bottomFactor = lerp(1.0h - _BottomDarken, 1.0h, upMask);

                // Ori-style luminous Fresnel rim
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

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
