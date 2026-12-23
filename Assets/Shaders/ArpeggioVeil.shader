// Silence made visible: a curtain of trembling koto strings (walls) or a humming bubble (seals).
Shader "Arpeggio/Veil"
{
    Properties
    {
        _BaseColor ("Color", Color) = (0.62, 0.30, 0.95, 0.6)
        [Toggle] _Ball ("Bubble", Float) = 0
        _Strings ("Strings per meter", Float) = 2.2
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" }
        Blend One OneMinusSrcAlpha ZWrite Off Cull Back
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "ArpeggioHush.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor; half _Ball, _Strings;
            CBUFFER_END
            float H(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float N(float2 p) { float2 i = floor(p), f = frac(p); f = f*f*(3-2*f); return lerp(lerp(H(i),H(i+float2(1,0)),f.x), lerp(H(i+float2(0,1)),H(i+1),f.x), f.y); }
            struct A { float4 p : POSITION; float3 n : NORMAL; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 os : TEXCOORD1; float3 n : TEXCOORD2; };
            V vert(A i) { V o; o.ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.os = i.p.xyz; o.n = TransformObjectToWorldNormal(i.n); return o; }
            half4 frag(V i) : SV_Target
            {
                float t = _Time.y; float a, light; float3 n = normalize(i.n), v = normalize(GetCameraPositionWS() - i.ws);
                if (_Ball > 0.5)
                {
                    float rim = pow(1 - saturate(dot(n, v)), 2.2), wave = 0.5 + 0.5 * sin(i.ws.y * 9 + sin(i.ws.x * 3 + t * 2) * 1.4 - t * 3);
                    a = 0.10 + 0.16 * wave * wave; light = rim * 1.5 + wave * wave * 0.18;
                }
                else
                {
                    float side = abs(n.x); float2 e = abs(i.os.zy) * 2; float edge = smoothstep(1.0, 0.72, e.x) * smoothstep(1.0, 0.86, e.y);
                    float along = i.ws.z * _Strings, id = floor(along), beat = exp(-frac(t * 0.42 + H(float2(id, 3))) * 4.0);
                    float bend = sin(i.ws.y * 1.7 + id * 2.1) * sin(t * 23 + id) * 0.10 * beat; float d = abs(frac(along) - 0.5 + bend);
                    float s = exp(-d * d * 900) + exp(-d * d * 34) * 0.30; float haze = N(float2(i.ws.z * 0.7, i.ws.y * 0.32 - t * 0.35)) * 0.5 + N(float2(i.ws.z * 1.9, i.ws.y * 0.8 - t * 0.7)) * 0.3;
                    a = side * edge * (0.10 + haze * 0.42); light = side * edge * s * (0.55 + 1.5 * beat);
                }
                half3 c = ArpHush(_BaseColor.rgb, i.ws); half k = _BaseColor.a;
                return half4((c * a * 0.75 + lerp(c, half3(1, 0.92, 1), 0.45) * light) * k, saturate(a) * k);
            }
            ENDHLSL
        }
    }
}
