// The road of light on the summit stage. _Mode 0: the road with its five strings. 1: a note, a ring or a held tail.
Shader "Arpeggio/Strings"
{
    Properties
    {
        _Mode ("Road / Note", Float) = 0
        _Color ("Color", Color) = (1,1,1,1)
        _Glow ("Glow", Float) = 1
        _Beat ("Beat now", Float) = 0
        _Metres ("Metres in a beat", Float) = 5.5
        _Near ("z of the rings", Float) = 0
        _Far ("z of the far end", Float) = 26
        _Mood ("Harmony", Range(0,1)) = 1
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst ("Dst", Float) = 10
        [Enum(Off,0,On,1)] _ZW ("ZWrite", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Pass
        {
            Blend One [_Dst] ZWrite [_ZW] Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color; float _Mode, _Glow, _Beat, _Metres, _Near, _Far, _Mood, _Dst, _ZW;
            CBUFFER_END
            half4 _StringColor[5]; float _StringLit[5];
            struct A { float4 p : POSITION; float3 n : NORMAL; float4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float4 c : COLOR; float2 uv : TEXCOORD2; };
            V vert(A i) { V o; o.ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n); o.c = i.c; o.uv = i.uv; return o; }
            float Line(float d, float w) { float px = max(fwidth(d), 1e-4); return saturate((w - abs(d)) / px + 0.5); }
            half4 frag(V i) : SV_Target
            {
                float far = 1 - smoothstep(_Far - 9, _Far - 0.5, i.ws.z);
                if (_Mode > 0.5)
                {
                    // vertex color: r = how white, g = light of its own
                    half3 N = normalize(i.n), view = GetWorldSpaceNormalizeViewDir(i.ws); half lit = 0.55 + 0.45 * saturate(dot(N, normalize(half3(-0.35, 0.8, -0.5)))), rim = pow(1 - saturate(dot(N, view)), 2.5);
                    half3 col = lerp(_Color.rgb * lit, half3(1, 1, 1), i.c.r) * _Glow + _Color.rgb * rim * 0.6; half a = _Color.a * far * i.c.a; return half4(col * a, a * (1 - i.c.g));
                }
                float x = i.uv.x * 5; int k = clamp((int)floor(x), 0, 4); float inside = frac(x) - 0.5, dz = i.ws.z - _Near;
                float beat = _Beat + dz / _Metres; // which beat of the song lies here
                half3 tint = _StringColor[k].rgb; float lit = _StringLit[k];
                half3 night = lerp(half3(0.10, 0.055, 0.09), half3(0.035, 0.030, 0.095), _Mood); half3 col = night * (1 + 0.25 * (k % 2)); half a = 0.80;
                // the string itself, humming while it sounds
                float hum = lit * 0.018 * sin(dz * 9 - _Time.y * 60); float px = fwidth(inside);
                float core = saturate((0.017 - abs(inside + hum)) / px + 0.5), halo = exp(-inside * inside * (70 - 40 * saturate(lit)));
                col += tint * (core * (0.9 + 1.8 * lit) + halo * (0.10 + 0.75 * lit * exp(-max(0, dz) * 0.16)));
                // beats and bars run towards the player
                float b = frac(beat + 0.5) - 0.5, w = max(fwidth(beat), 1e-4); int number = (int)floor(beat + 0.5); float bar = (number % 4 + 4) % 4 == 0 ? 1 : 0;
                float mark = saturate((0.010 + 0.012 * bar - abs(b)) / w + 0.5); col += half3(0.75, 0.68, 1.0) * mark * (0.07 + 0.26 * bar) * step(0, dz + 0.01);
                // borders between the strings, and the golden rails
                float edge = saturate((0.012 - (0.5 - abs(inside))) / px + 0.5); col += half3(0.45, 0.42, 0.75) * edge * 0.16;
                float rail = min(i.uv.x, 1 - i.uv.x) * 5; float r = saturate((0.055 - rail) / fwidth(rail) + 0.5); col = lerp(col, lerp(half3(0.9, 0.22, 0.34), half3(1.25, 0.82, 0.36), _Mood) * (0.8 + 0.5 * exp(-8 * frac(_Beat))), r); a = max(a, r);
                float near = smoothstep(0.15, 0.95, dz); a *= far * near; return half4(col * a, a);
            }
            ENDHLSL
        }
    }
}
