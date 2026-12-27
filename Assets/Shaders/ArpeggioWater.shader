// Lake water. The scene behind it is bent and swallowed with depth, everything above it is mirrored (boats, lanterns, sky),
// and foam gathers wherever something stands in it. uv.x of the surface is how solid the sheet is.
Shader "Arpeggio/Water"
{
    Properties
    {
        _Deep ("Deep", Color) = (0.05, 0.16, 0.26, 0.92)
        _Shallow ("Shallow", Color) = (0.20, 0.52, 0.60, 0.80)
        _Sky ("Sky Reflection", Color) = (0.95, 0.62, 0.55, 1)
        _Foam ("Foam", Color) = (1.0, 0.93, 0.92, 1)
        _Sparkle ("Sparkle", Range(0,3)) = 1.1
        _Clear ("Clearness in metres", Range(0.2,6)) = 1.7
        _Calm ("Calm", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite On // mist and sparks that hang below the surface must not shine through it
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Deep, _Shallow, _Sky, _Foam; half _Sparkle, _Clear, _Calm;
            CBUFFER_END
            #include "ArpeggioLighting.hlsl"
            float4 _ArpFloats[8]; // things that ride on the water: x, z, half length, how hard they press. Set by WaterTouch.cs
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; float fog : TEXCOORD3; };
            V vert(A i)
            {
                V o; o.ws = TransformObjectToWorld(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n);
                o.cs = TransformWorldToHClip(o.ws); o.uv = i.uv; o.fog = ComputeFogFactor(o.cs.z); return o;
            }

            float2 ScreenOf(float3 ws, out float eye) { float4 c = TransformWorldToHClip(ws); eye = c.w; float4 s = ComputeScreenPos(c); return s.xy / max(0.0001, s.w); }
            float EyeAt(float2 uv) { return LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams); }
            float3 WorldAt(float2 uv) { return ComputeWorldSpacePosition(uv, SampleSceneDepth(uv), UNITY_MATRIX_I_VP); }

            void Wave(inout float2 g, float2 p, float2 dir, float k, float speed, float amp, float warp) { g += dir * (amp * cos(dot(p, dir) * k + _Time.y * speed + warp)); }

            // What the water mirrors: walk along the bounced ray until it goes behind something on the screen.
            half3 Mirror(float3 ws, float3 R, float jitter, float dist)
            {
                float len = 0.22 + dist * 0.012, eye; float3 p = ws + R * len * jitter; float2 uv; half3 hit = 0; half found = 0;
                [loop] for (int i = 0; i < 20; i++)
                {
                    p += R * len; uv = ScreenOf(p, eye); if (uv.x < 0 || uv.x > 1 || uv.y > 1 || eye < 0.3) break;
                    float gap = eye - EyeAt(uv);
                    if (gap > 0 && gap < len * 1.6 + 0.35)
                    {
                        float3 a = p - R * len, b = p; [unroll] for (int k = 0; k < 4; k++) { float3 m = (a + b) * 0.5; float2 q = ScreenOf(m, eye); if (eye > EyeAt(q)) { b = m; uv = q; } else a = m; }
                        hit = SampleSceneColor(uv); float2 e = min(uv, 1 - uv); found = saturate(min(e.x * 12, e.y * 12)); break;
                    }
                    len *= 1.22;
                }
                // Nothing in the way: the painted sky, upside down.
                uv = ScreenOf(ws + R * 95, eye); half open = step(SampleSceneDepth(saturate(uv)), 0.00001) * saturate((1 - uv.y) * 6) * saturate(min(uv.x, 1 - uv.x) * 9 + 0.2);
                #if !UNITY_REVERSED_Z
                open = step(0.99999, SampleSceneDepth(saturate(uv)));
                #endif
                half3 sky = lerp(_Sky.rgb, SampleSceneColor(saturate(uv)), open * 0.85h);
                return lerp(sky, hit, found);
            }

            half4 frag(V i) : SV_Target
            {
                float t = _Time.y; half3 col; half a;
                if (i.n.y > 0.5)
                {
                    float2 p = i.ws.xz, suv = GetNormalizedScreenSpaceUV(i.cs); float eye = i.cs.w; half3 view = GetWorldSpaceNormalizeViewDir(i.ws);
                    float broad = ArpNoise(float3(p * float2(0.32, 0.75) + float2(t * 0.22, 0), t * 0.18)), small_ = ArpNoise(float3(p * float2(1.25, 2.9) - float2(t * 0.42, 0), t * 0.42 + 9));
                    float live = lerp(1.0, 0.35, _Calm), warp = broad * 5.0;
                    float2 g = 0;
                    Wave(g, p, float2(0.96, 0.28), 1.1, 1.0, 0.050, warp); Wave(g, p, float2(0.35, -0.94), 1.9, 1.35, 0.060, -warp); Wave(g, p, float2(-0.62, 0.78), 3.4, 1.9, 0.050, warp * 1.7);
                    Wave(g, p, float2(0.82, 0.57), 6.3, 2.7, 0.035 * saturate(1.4 - eye * 0.03), warp * 2.1); Wave(g, p, float2(-0.20, 0.98), 9.5, 3.4, 0.030 * saturate(1.4 - eye * 0.04), small_ * 6);
                    g *= live; float ride = 0;
                    [unroll] for (int k = 0; k < 8; k++)
                    {
                        float4 f = _ArpFloats[k]; if (f.w <= 0) continue;
                        float2 q = (p - f.xy) / float2(f.z, min(1.15, f.z)); float l = max(0.001, length(q)), d = (l - 1) * min(1.3, f.z);
                        float fade = exp(-max(0, d) * 0.62) * f.w * smoothstep(-0.9, 0.0, d); float s = sin(d * 5.2 - t * 2.6);
                        g += q / l * s * 0.17 * fade; ride = max(ride, fade * smoothstep(0.62, 0.98, s + (small_ - 0.5) * 0.9) * smoothstep(3.2, 0.2, d));
                    }
                    half3 N = normalize(half3(g.x, 1, g.y));

                    // The ground, the piles and the hulls under the surface, bent by the waves and swallowed by the depth.
                    float2 bend = suv + g * float2(0.22, 0.30) / max(1.0, eye * 0.14); if (EyeAt(bend) < eye) bend = suv;
                    float3 below = WorldAt(bend); float thick = max(0, EyeAt(bend) - eye), down = max(0, i.ws.y - below.y);
                    half clear_ = exp(-(down * 1.2 + thick * 0.35) / _Clear);
                    half3 body = lerp(_Deep.rgb, _Shallow.rgb, saturate(0.18h + small_ * 0.40h + clear_ * 0.7h));
                    half shadow = ArpSunShadow(i.ws + float3(g.x, 0, g.y) * 2.0); body *= lerp(0.62h, 1.0h, shadow);
                    col = lerp(body, SampleSceneColor(bend) * lerp(half3(1, 1, 1), _Shallow.rgb * 1.7h, 0.45h), clear_ * 0.85h);

                    half face = saturate(dot(N, view)), fres = lerp(0.24h, 0.94h, pow(1.0h - face, 1.9h));
                    half3 M = normalize(half3(g.x * 0.30, 1, g.y * 0.26)); float3 R = reflect(-view, M); R.y = max(R.y, 0.02);
                    float jitter = InterleavedGradientNoise(i.cs.xy, 0);
                    half3 mirror = Mirror(i.ws, normalize(R), 0.7 + jitter * 0.3, eye);
                    col = lerp(col, mirror * lerp(0.80h, 1.0h, shadow), fres);
                    half line_ = smoothstep(0.70, 0.78, small_) * smoothstep(0.48, 0.66, broad); col += _Sky.rgb * line_ * 0.26 * _Sparkle * live;
                    col += ArpPointLights(i.ws + float3(g.x * 9, 0, g.y * 14), i.cs, N, 0.7h) * 0.34h * (0.4h + small_);

                    // Foam where the water touches something. Looks a little to every side, so posts and hulls are wrapped all around.
                    float touch_ = thick; float2 px = float2(UNITY_MATRIX_P._m00, abs(UNITY_MATRIX_P._m11)) * 0.5 / eye;
                    const float2 side[6] = { float2(-0.22, 0), float2(0.22, 0), float2(-0.45, 0), float2(0.45, 0), float2(0, 0.10), float2(0, -0.06) };
                    [unroll] for (int s_ = 0; s_ < 6; s_++) { float3 w = WorldAt(suv + side[s_] * px); if (w.y < i.ws.y + 0.7) touch_ = min(touch_, distance(w.xz, p) + max(0, i.ws.y - w.y) * 0.8); }
                    touch_ += (small_ - 0.5) * 0.34 + sin(t * 1.3 + p.x * 1.7 + p.y * 0.6) * 0.05;
                    half near_ = (1.0h - smoothstep(0.10, 0.27, touch_)) * lerp(0.55h, 1.0h, smoothstep(0.30h, 0.62h, ArpNoise(float3(p * float2(3.1, 5.2) + t * 0.25, t * 0.6)))), lap = smoothstep(0.55, 0.9, sin(touch_ * 9.5 - t * 1.9)) * (1.0h - smoothstep(0.35, 1.15, touch_)) * step(0.36, touch_);
                    half foam = saturate(near_ * 0.86h + lap * 0.42h + ride * 0.38h) * lerp(1.0h, 0.55h, _Calm);
                    half3 lit = _Foam.rgb * lerp(0.62h, 1.0h, shadow) * lerp(half3(1, 1, 1), _Sky.rgb, 0.28h); col = lerp(col, lit, foam * saturate(1.5 - eye * 0.012));
                    a = smoothstep(0.0, 1.0, i.uv.x);
                }
                else
                {
                    // Cut-away front of the lake: light near the surface, dark below.
                    half d = saturate(1.0 - i.uv.y);
                    half ray = ArpNoise(float3(i.ws.x * 0.8 + i.ws.y * 0.3, i.ws.y * 0.15, t * 0.2));
                    col = lerp(_Shallow.rgb * (0.8 + ray * 0.5), _Deep.rgb * 0.6, smoothstep(0.0, 0.55, d));
                    a = lerp(0.90, 1.0, smoothstep(0, 0.2, d));
                }
                clip(a - 0.01);
                col = MixFog(col, i.fog);
                return half4(ArpHush(col, i.ws), a);
            }
            ENDHLSL
        }
    }
}
