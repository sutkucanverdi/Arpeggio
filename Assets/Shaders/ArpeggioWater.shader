Shader "Arpeggio/Water"
{
    Properties
    {
        _Deep ("Deep", Color) = (0.05, 0.16, 0.26, 0.92)
        _Shallow ("Shallow", Color) = (0.20, 0.52, 0.60, 0.80)
        _Sky ("Sky Reflection", Color) = (0.95, 0.62, 0.55, 1)
        _Sparkle ("Sparkle", Range(0,3)) = 1.1
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Deep, _Shallow, _Sky; half _Sparkle;
            CBUFFER_END
            #include "ArpeggioLighting.hlsl"
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; float fog : TEXCOORD3; };
            V vert(A i)
            {
                V o; o.ws = TransformObjectToWorld(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n);
                o.cs = TransformWorldToHClip(o.ws); o.uv = i.uv; o.fog = ComputeFogFactor(o.cs.z); return o;
            }
            half4 frag(V i) : SV_Target
            {
                float t = _Time.y;
                half3 col; half a;
                if (i.n.y > 0.5)
                {
                    float2 p = i.ws.xz;
                    float h1 = ArpNoise(float3(p * float2(0.45, 1.1) + float2(t * 0.35, 0), t * 0.30));
                    float h2 = ArpNoise(float3(p * float2(1.3, 3.2) - float2(t * 0.5, 0), t * 0.45 + 9));
                    float2 slope = float2(h1 - 0.5, h2 - 0.5);
                    half3 N = normalize(half3(slope.x * 0.55, 1, slope.y * 0.55));
                    half3 view = GetWorldSpaceNormalizeViewDir(i.ws);
                    half fres = saturate(pow(1.0 - saturate(dot(N, view)), 2.2) * 0.85 + (h1 - 0.5) * 0.35);
                    col = lerp(lerp(_Deep.rgb, _Shallow.rgb, saturate(h2 * 0.8)), _Sky.rgb, fres);
                    half line_ = smoothstep(0.70, 0.76, h2) * smoothstep(0.45, 0.65, h1);
                    col += _Sky.rgb * line_ * 0.45 * _Sparkle;
                    half3 pts = ArpPointLights(i.ws + float3(slope.x * 3, 0, slope.y * 5), i.cs, N, 0.7h);
                    col += pts * 0.55h * (0.5h + h2);
                    a = lerp(_Shallow.a, 0.97, fres);
                }
                else
                {
                    // Cut-away front of the lake: light near the surface, dark below.
                    half d = saturate(1.0 - i.uv.y);
                    half ray = ArpNoise(float3(i.ws.x * 0.8 + i.ws.y * 0.3, i.ws.y * 0.15, t * 0.2));
                    col = lerp(_Shallow.rgb * (0.8 + ray * 0.5), _Deep.rgb * 0.6, smoothstep(0.0, 0.55, d));
                    col += _Sky.rgb * smoothstep(0.018, 0.0, d) * 0.7;
                    a = lerp(0.90, 1.0, smoothstep(0, 0.2, d));
                }
                col = MixFog(col, i.fog);
                return half4(ArpHush(col, i.ws), a);
            }
            ENDHLSL
        }
    }
}
