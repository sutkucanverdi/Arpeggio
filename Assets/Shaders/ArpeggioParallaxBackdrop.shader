Shader "Arpeggio/ParallaxBackdrop"
{
    Properties
    {
        _MainTex ("Primary Backdrop", 2D) = "white" {}
        _SecondTex ("Secondary Backdrop", 2D) = "white" {}
        _Blend ("Crossfade Blend", Range(0.0, 1.0)) = 0.0
        _Tint ("Color Warmth Tint", Color) = (1.0, 0.99, 0.98, 1.0)
        _Brightness ("Luminance Boost", Range(0.5, 1.6)) = 1.04
        _MistColor ("Bottom Mist Color", Color) = (0.36, 0.34, 0.52, 0.42)
        _MistHeight ("Bottom Mist Height", Range(0.0, 0.55)) = 0.22
        _MistSpeed ("Mist Drift Speed", Range(0.0, 0.6)) = 0.07
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Background" "IgnoreProjector"="True" }
        ZWrite Off
        Cull Off

        Pass
        {
            Name "UnlitBackdrop"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "ArpeggioHush.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv1        : TEXCOORD0;
                float2 uv2        : TEXCOORD1;
                float2 rawUv      : TEXCOORD2;
                float3 ws         : TEXCOORD3;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_SecondTex);
            SAMPLER(sampler_SecondTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _SecondTex_ST;
                half4  _Tint;
                half4  _MistColor;
                half   _Blend;
                half   _Brightness;
                half   _MistHeight;
                half   _MistSpeed;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv1 = IN.uv * _MainTex_ST.xy + _MainTex_ST.zw;
                OUT.uv2 = IN.uv * _SecondTex_ST.xy + _SecondTex_ST.zw;
                OUT.rawUv = IN.uv;
                OUT.ws = TransformObjectToWorld(IN.positionOS.xyz);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // Deliberately skip scene fog so painted Ori-style artwork stays razor-sharp & luminous
                half3 colA = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv1).rgb;
                half3 colB = SAMPLE_TEXTURE2D(_SecondTex, sampler_SecondTex, IN.uv2).rgb;
                half3 painted = lerp(colA, colB, saturate(_Blend));

                painted *= _Tint.rgb * _Brightness;

                // Subtle animated valley mist drifting softly across the bottom edge
                float t = _Time.y * _MistSpeed;
                half wave1 = (half)(sin(IN.rawUv.x * 12.0 + t * 2.3 + sin(IN.rawUv.y * 14.0 - t) * 0.65) * 0.5 + 0.5);
                half wave2 = (half)(cos(IN.rawUv.x * 21.0 - t * 1.7 + IN.rawUv.y * 9.0) * 0.5 + 0.5);
                half mistNoise = lerp(wave1, wave2, 0.45h);
                half heightMask = smoothstep(_MistHeight, 0.0h, (half)IN.rawUv.y);
                half mistFactor = heightMask * heightMask * (0.42h + 0.58h * mistNoise) * _MistColor.a;

                half3 finalCol = lerp(painted, _MistColor.rgb, saturate(mistFactor));
                return half4(ArpHush(finalCol, IN.ws), 1.0h);
            }
            ENDHLSL
        }
    }
}
