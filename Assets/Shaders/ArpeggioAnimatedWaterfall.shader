Shader "Arpeggio/AnimatedWaterfall"
{
    Properties
    {
        _WaterColor ("Water Body Tint", Color) = (0.24, 0.78, 0.94, 0.68)
        _FoamColor ("Glowing Foam Color", Color) = (0.86, 0.99, 1.0, 1.0)
        _ScrollSpeed ("Vertical Flow Speed", Range(0.2, 6.0)) = 2.2
        _StreakDensity ("Streak Density", Range(4.0, 40.0)) = 18.0
        _FoamPulse ("Foam Glow Intensity", Range(0.2, 3.0)) = 1.45
        _EdgeSoftness ("Edge Fade Softness", Range(0.05, 0.48)) = 0.24
    }

    SubShader
    {
        Tags
        {
            "RenderType"="Transparent"
            "RenderPipeline"="UniversalPipeline"
            "Queue"="Transparent"
            "IgnoreProjector"="True"
        }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "AnimatedWaterfall"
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
                half4 _WaterColor;
                half4 _FoamColor;
                half  _ScrollSpeed;
                half  _StreakDensity;
                half  _FoamPulse;
                half  _EdgeSoftness;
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
                half u = (half)IN.uv.x;
                half v = (half)IN.uv.y;

                // Dual vertical scrolling water streaks flowing downward
                float flowA = IN.uv.y + _Time.y * _ScrollSpeed;
                float flowB = IN.uv.y * 1.45 + _Time.y * (_ScrollSpeed * 1.38);

                half wobble = (half)(sin(flowA * 8.0 + u * 6.0) * 0.035);
                half colPhaseA = (u + wobble) * _StreakDensity;
                half colPhaseB = (u - wobble * 0.7h) * (_StreakDensity * 1.65h);

                half streakA = pow(max(0.0001h, saturate(sin(colPhaseA) * 0.5h + 0.5h) * saturate(sin(flowA * 14.0 + colPhaseA * 0.4h) * 0.5h + 0.55h)), 2.2h);
                half streakB = pow(max(0.0001h, saturate(cos(colPhaseB) * 0.5h + 0.5h) * saturate(cos(flowB * 19.0 - colPhaseB * 0.3h) * 0.5h + 0.55h)), 2.6h);
                half streaks = saturate(streakA * 0.72h + streakB * 0.58h);

                // Glowing crest & plunge-pool foam pulse
                half pulse = (half)(0.86 + 0.14 * sin(_Time.y * 4.2 + u * 11.0));
                half topCrest = smoothstep(0.84h, 0.98h, v) * 0.85h;
                half bottomMist = smoothstep(0.24h, 0.02h, v) * 0.95h;
                half foamMask = saturate(streaks * 0.78h + topCrest + bottomMist) * pulse;

                // Soft perimeter fade so cascade blends organically into cliffs & gorge mist
                half edgeX = smoothstep(0.0h, _EdgeSoftness, u) * smoothstep(1.0h, 1.0h - _EdgeSoftness, u);
                half edgeY = smoothstep(0.0h, 0.10h, v) * smoothstep(1.0h, 0.93h, v);
                half mask = edgeX * edgeY;

                half3 color = lerp(_WaterColor.rgb, _FoamColor.rgb * _FoamPulse, foamMask);
                half alpha = saturate((_WaterColor.a * 0.65h + foamMask * 0.52h) * mask);

                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
