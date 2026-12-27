// Falling water: long threads that thin out, tear at the edges and break into white at the foot.
Shader "Arpeggio/AnimatedWaterfall"
{
    Properties
    {
        _WaterColor ("Water Body Tint", Color) = (0.24, 0.78, 0.94, 0.68)
        _FoamColor ("Foam Color", Color) = (0.86, 0.99, 1.0, 1.0)
        _ScrollSpeed ("Vertical Flow Speed", Range(0.2, 6.0)) = 2.2
        _StreakDensity ("Streak Density", Range(4.0, 40.0)) = 18.0
        _FoamPulse ("Foam Glow Intensity", Range(0.2, 3.0)) = 1.45
        _EdgeSoftness ("Edge Fade Softness", Range(0.05, 0.48)) = 0.24
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            Name "AnimatedWaterfall"
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _WaterColor, _FoamColor; half _ScrollSpeed, _StreakDensity, _FoamPulse, _EdgeSoftness;
            CBUFFER_END
            #include "ArpeggioLighting.hlsl"
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; float fog : TEXCOORD2; };
            V vert(A i) { V o; o.ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.uv = i.uv; o.fog = ComputeFogFactor(o.cs.z); return o; }
            half4 frag(V i) : SV_Target
            {
                float t = _Time.y * _ScrollSpeed, z = i.ws.z * 1.7 + 0.318; float2 p = float2(i.ws.x, i.ws.y); half u = i.uv.x, v = i.uv.y;
                p.x += (ArpNoise(float3(p.x * 0.6, p.y * 0.22 + t * 0.8, z)) - 0.5) * 0.35;                      // the sheet sways
                half body = ArpNoise(float3(p.x * 1.3, p.y * 0.10 + t * 0.9, z)), rope = ArpNoise(float3(p.x * 4.2, p.y * 0.20 + t * 1.7, z + 5)), hair = ArpNoise(float3(p.x * 11.0, p.y * 0.45 + t * 3.0, z + 11));
                half threads = smoothstep(0.42h, 0.80h, rope * 0.62h + hair * 0.38h) * (0.55h + 0.6h * body);
                half clump = smoothstep(0.60h, 0.85h, ArpNoise(float3(p.x * 2.4, p.y * 0.85 + t * 2.3, z + 21)));  // knots of white that fall with it
                half foot = smoothstep(0.16h, 0.0h, v + (rope - 0.5h) * 0.08h), lip = smoothstep(0.93h, 1.0h, v);
                half white = saturate(threads * 0.95h + clump * 0.42h + foot * 0.85h + lip * 0.35h);
                half edge = min(u, 1.0h - u) + (rope - 0.5h) * 0.16h + (hair - 0.5h) * 0.07h, side = smoothstep(0.0h, _EdgeSoftness, edge);
                half3 col = lerp(_WaterColor.rgb * (0.62h + 0.5h * body), _FoamColor.rgb * _FoamPulse, white);
                half a = saturate(_WaterColor.a * (0.55h + 0.45h * body) + white * 0.55h) * side * smoothstep(0.0h, 0.07h, v) * smoothstep(1.0h, 0.94h, v);
                float gap = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.cs)), _ZBufferParams) - i.cs.w; a *= saturate(gap * 1.6); // melts into the rock instead of cutting it
                return half4(ArpHush(MixFog(col, i.fog), i.ws), a);
            }
            ENDHLSL
        }
    }
}
