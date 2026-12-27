// Soft drifting fog sheets and light shafts between the layers of the world.
Shader "Arpeggio/Mist"
{
    Properties
    {
        _BaseColor ("Color", Color) = (1, 0.8, 0.8, 0.5)
        _Scale ("Noise Scale", Range(0.5, 8)) = 2.2
        _Speed ("Drift", Range(0, 1)) = 0.12
        [Toggle] _Shaft ("Light Shaft", Float) = 0
        [Enum(Alpha,10,Additive,1)] _Dst ("Blend", Float) = 10
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Blend SrcAlpha [_Dst]
        ZWrite Off
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "ArpeggioHush.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor; half _Scale, _Speed, _Shaft, _Dst;
            CBUFFER_END
            float4 _ArpLake; // the water near the camera: from x, to x, height, 1 = there is one. Set by WaterTouch.cs
            float H(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float N2(float2 p) { float2 i = floor(p), f = frac(p); f = f*f*(3-2*f); return lerp(lerp(H(i),H(i+float2(1,0)),f.x), lerp(H(i+float2(0,1)),H(i+1),f.x), f.y); }
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; };
            V vert(A i) { V o; o.ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.uv = i.uv; return o; }
            half4 frag(V i) : SV_Target
            {
                float t = _Time.y * _Speed;
                half a;
                if (_Shaft > 0.5)
                {
                    half side = smoothstep(0, 0.35, i.uv.x) * smoothstep(1, 0.65, i.uv.x);
                    half streak = N2(float2(i.uv.x * 7 + t, t * 0.5)) * 0.7 + 0.3;
                    a = side * streak * smoothstep(0, 0.55, i.uv.y) * smoothstep(1, 0.85, i.uv.y);
                }
                else
                {
                    float2 p = i.ws.xy * _Scale * 0.12;
                    half n = N2(p + float2(t, 0)) * 0.6 + N2(p * 2.3 - float2(t * 1.6, t * 0.4)) * 0.4;
                    float2 e = abs(i.uv - 0.5) * 2;
                    half edge = smoothstep(1, 0.35, e.x) * smoothstep(1, 0.15, e.y);
                    a = edge * smoothstep(0.15, 0.85, n + edge * 0.35);
                }
                if (_ArpLake.w > 0.5 && i.ws.x > _ArpLake.x - 9 && i.ws.x < _ArpLake.y + 9) a *= smoothstep(0.0, 3.4, i.ws.y - _ArpLake.z); // thins out above the water, so no edge is cut into it
                return half4(ArpHush(_BaseColor.rgb, i.ws), a * _BaseColor.a);
            }
            ENDHLSL
        }
    }
}
