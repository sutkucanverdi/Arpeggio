Shader "Arpeggio/SoftPainterly"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.85, 0.78, 0.80, 1)
        _DetailColor ("Painterly Detail Tint", Color) = (0.64, 0.58, 0.72, 1)
        _ShadowTint ("Shadow Tint", Color) = (0.28, 0.24, 0.42, 1)
        _RimColor ("Rim Color", Color) = (1.0, 0.86, 0.90, 1)
        _RimPower ("Rim Power", Range(0.5, 8.0)) = 2.6
        _RimStrength ("Rim Strength", Range(0.0, 2.0)) = 0.55
        _BottomDarken ("Bottom Darken", Range(0.0, 0.85)) = 0.28
        _GrainScale ("World Brush Scale", Range(0.1, 4.0)) = 0.75
        _GrainStrength ("World Brush Strength", Range(0.0, 0.65)) = 0.34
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
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "ArpeggioHush.hlsl"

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

            float Hash31(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float ValueNoise3D(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);

                float n000 = Hash31(i + float3(0,0,0));
                float n100 = Hash31(i + float3(1,0,0));
                float n010 = Hash31(i + float3(0,1,0));
                float n110 = Hash31(i + float3(1,1,0));
                float n001 = Hash31(i + float3(0,0,1));
                float n101 = Hash31(i + float3(1,0,1));
                float n011 = Hash31(i + float3(0,1,1));
                float n111 = Hash31(i + float3(1,1,1));

                float nx00 = lerp(n000, n100, f.x);
                float nx10 = lerp(n010, n110, f.x);
                float nx01 = lerp(n001, n101, f.x);
                float nx11 = lerp(n011, n111, f.x);

                float nxy0 = lerp(nx00, nx10, f.y);
                float nxy1 = lerp(nx01, nx11, f.y);
                return lerp(nxy0, nxy1, f.z);
            }

            // Multi-octave painterly rock-strata + organic brush FBM
            half PainterlyFBM(float3 p)
            {
                float3 strata = float3(p.x * 0.75, p.y * 1.85, p.z * 0.85);
                float n1 = ValueNoise3D(strata);
                float n2 = ValueNoise3D(p * 2.3 + float3(11.4, 7.2, 3.1));
                float n3 = ValueNoise3D(p * 5.2 + float3(2.1, 19.7, 8.4));
                return (half)(n1 * 0.52 + n2 * 0.32 + n3 * 0.16);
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

                half fbm = PainterlyFBM(IN.positionWS * _GrainScale);
                half brushBands = smoothstep(0.22h, 0.78h, fbm);

                // Subtle layered rock/moss surface variation + warm top highlight
                half3 albedo = lerp(_BaseColor.rgb * _DetailColor.rgb, _BaseColor.rgb * 1.12h, lerp(0.5h, brushBands, _GrainStrength * 1.6h));
                half topEdge = smoothstep(0.55h, 0.92h, N.y);
                albedo = lerp(albedo, albedo * half3(1.08h, 1.12h, 1.04h), topEdge * 0.45h);

                half ndotl = dot(N, L) * 0.5h + 0.5h;
                half softBand = smoothstep(0.18h, 0.82h, ndotl);
                half3 litColor = lerp(albedo * _ShadowTint.rgb, albedo * mainLight.color, softBand);
                half3 amb = SampleSH(N) * albedo * 0.46h;

                // URP Additional Point Lights (warm Lanterns, Torches & Spirit Save Wells!)
                half3 addLightCol = half3(0, 0, 0);
                #if defined(_ADDITIONAL_LIGHTS) || USE_CLUSTER_LIGHT_LOOP
                InputData inputData = (InputData)0;
                inputData.positionWS = IN.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(IN.positionCS);
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light addL = GetAdditionalLight(lightIndex, IN.positionWS);
                    half addNdotL = saturate(dot(N, addL.direction) * 0.65h + 0.35h);
                    addLightCol += addL.color * (addL.distanceAttenuation * addNdotL);
                LIGHT_LOOP_END
                addLightCol = albedo * addLightCol / (1.0h + 0.6h * max(addLightCol.r, max(addLightCol.g, addLightCol.b)));
                #endif

                half upMask = saturate(N.y * 0.5h + 0.5h);
                half bottomFactor = lerp(1.0h - _BottomDarken, 1.0h, upMask);

                half fresnel = pow(1.0h - saturate(dot(N, V)), _RimPower);
                half3 rim = _RimColor.rgb * fresnel * _RimStrength * (0.45h + 0.55h * topEdge);

                half3 col = (litColor + amb + addLightCol) * bottomFactor + rim + _EmissionColor.rgb;
                col = MixFog(col, IN.fogFactor);
                return half4(ArpHush(col, IN.positionWS), _BaseColor.a);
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
