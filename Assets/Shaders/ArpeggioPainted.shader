// Hand-painted look for terrain, rocks and props.
// Vertex color rgb = paint, a = glow (paper lanterns, windows). uv.x = how much moss grows there.
// uv1 = place along and across the grain, w = material: 2 timber, 3 stone, 4 lacquered timber, 5 scales, 6 bone. Without it: plain paint.
Shader "Arpeggio/Painted"
{
    Properties
    {
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _MossColor ("Moss", Color) = (0.36, 0.52, 0.34, 1)
        _ShadowTint ("Shadow Tint", Color) = (0.42, 0.40, 0.62, 1)
        _RimColor ("Rim", Color) = (1, 0.86, 0.84, 1)
        _RimStrength ("Rim Strength", Range(0,2)) = 0.45
        _Strata ("Rock Layers", Range(0,1)) = 0.5
        _Glow ("Glow Strength", Range(0,6)) = 1.45
        _FogAmount ("Fog Amount", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor, _MossColor, _ShadowTint, _RimColor;
            half _RimStrength, _Strata, _Glow, _FogAmount;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "ArpeggioLighting.hlsl"

            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; float2 uv : TEXCOORD0; float4 g : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; half4 c : COLOR; float2 uv : TEXCOORD2; float fog : TEXCOORD3; float4 g : TEXCOORD4; };

            V vert(A i)
            {
                V o;
                o.ws = TransformObjectToWorld(i.p.xyz);
                o.cs = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(i.n);
                o.c = i.c; o.uv = i.uv; o.g = i.g;
                o.fog = ComputeFogFactor(o.cs.z);
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                half3 N = normalize(i.n);
                half3 view = GetWorldSpaceNormalizeViewDir(i.ws);
                float3 at = i.g.w > 4.5 ? i.g.xyz : i.ws; // the paint of a living thing moves with it
                half big = ArpNoise(at * 0.55);
                half mid = ArpNoise(at * float3(1.5, 2.9, 1.5) + 7.3);
                half fine = ArpNoise(at * float3(5.0, 8.0, 5.0) + 3.1);

                // Broad brush strokes, plus warped horizontal layers on steep rock.
                half stroke = big * 0.5h + mid * 0.33h + fine * 0.17h;
                half layer = sin(i.ws.y * 3.1 + big * 5.0 + mid * 2.2) * 0.5h + 0.5h;
                half steep = 1.0h - smoothstep(0.35h, 0.8h, abs(N.y));
                half3 col = i.c.rgb * _BaseColor.rgb;
                col *= lerp(0.80h, 1.20h, stroke);
                col *= 1.0h - _Strata * steep * (1.0h - smoothstep(0.05h, 0.40h, layer)) * 0.38h;

                // Cracks: thin dark lines where two noise fields cross, only on rock.
                half crackN = ArpNoise(i.ws * float3(0.9, 1.5, 0.9) + big * 1.7);
                half crack = 1.0h - smoothstep(0.0h, 0.05h, abs(crackN - 0.5h));
                col *= 1.0h - crack * steep * _Strata * 0.30h;
                col *= 1.0h + smoothstep(0.62h, 0.72h, layer) * steep * _Strata * 0.22h;

                // Land falls into shade below the walking line, which keeps the eye on the path.
                col *= lerp(1.0h, 0.34h, smoothstep(0.7h, 4.6h, (half)i.uv.y) * steep);

                // What it is made of. Seen from far away only the broad paint is left.
                half close_ = saturate(1.6h - i.cs.w * 0.022h), shine = 0, glowIn = i.c.a; half3 glowCol = i.c.rgb; float bump = 0;
                if (i.g.w > 1.5)
                {
                    float3 q = i.g.xyz;
                    if (i.g.w < 2.5 || i.g.w > 3.5 && i.g.w < 4.5)
                    {
                        half fibre = ArpNoise(q * float3(1.1, 21, 21)), ring = ArpNoise(q * float3(0.35, 5, 5) + 17), split = 1.0h - smoothstep(0.0h, 0.045h, abs(ArpNoise(q * float3(0.45, 8, 8) + 5) - 0.5h));
                        if (i.g.w < 2.5) { col *= lerp(1.0h, lerp(0.66h, 1.30h, fibre * 0.55h + ring * 0.45h) * (1.0h - 0.45h * split), close_); bump = fibre * 0.012 - split * 0.016; shine = 0.07h; }
                        else
                        {
                            half worn = smoothstep(0.60h, 0.68h, ArpNoise(q * float3(1.1, 3.6, 3.6) + 31) * 0.66h + fibre * 0.34h) * close_; half3 bare = half3(0.50, 0.38, 0.30) * lerp(0.6h, 1.25h, fibre);
                            col = lerp(col * lerp(1.0h, lerp(0.80h, 1.12h, ring), close_), bare, worn * 0.62h) * (1.0h - 0.40h * split * close_); bump = fibre * 0.004 * worn - worn * 0.006 - split * 0.012; shine = 0.42h * (1.0h - worn);
                        }
                    }
                    else if (i.g.w < 3.5)
                    {
                        half grit = ArpNoise(q * 27), pit = smoothstep(0.70h, 0.80h, ArpNoise(q * 11 + 3)), lichen = smoothstep(0.60h, 0.70h, ArpNoise(q * 2.6 + 9) * 0.8h + grit * 0.2h);
                        col *= lerp(1.0h, lerp(0.76h, 1.20h, grit) * (1.0h - 0.40h * pit), close_); col = lerp(col, dot(col, half3(0.3, 0.6, 0.1)) * half3(1.02, 1.12, 0.74), lichen * 0.55h * close_); bump = grit * 0.008 - pit * 0.014;
                    }
                    else if (i.g.w < 5.5)
                    {
                        float2 s = float2(q.x * 3.6, q.y); float row = floor(s.x); float2 f = float2(s.x - row, frac(s.y + 0.5 * fmod(abs(row), 2.0)) - 0.5); half tip = smoothstep(0.98h - 1.7h * f.y * f.y, 0.88h - 1.7h * f.y * f.y, (half)f.x), side = smoothstep(0.50h, 0.40h, abs((half)f.y));
                        half on = lerp(side, 1.0h, 0.45h) * tip; col *= lerp(1.0h, lerp(0.22h, lerp(0.62h, 1.55h, (half)f.x), on), saturate(close_ + 0.35h)); bump = on * f.x * 0.030; shine = 0.50h * on; glowIn *= 1.0h - on * 0.92h; glowCol = _MossColor.rgb;
                    }
                    else { half stain = ArpNoise(q * float3(1.6, 5, 5) + 13), split = 1.0h - smoothstep(0.0h, 0.03h, abs(ArpNoise(q * float3(1.1, 4.2, 4.2) + 23) - 0.5h)); col *= lerp(0.66h, 1.12h, stain) * (1.0h - 0.60h * split); bump = stain * 0.010 - split * 0.020; shine = 0.16h; }
                }

                // Moss creeps over the lip with a ragged edge.
                half grow = i.uv.x * (0.55h + 0.65h * saturate(N.y)) + (stroke - 0.5h) * 0.75h;
                half moss = smoothstep(0.46h, 0.56h, grow) * step(0.02h, i.uv.x);
                half3 mossCol = _MossColor.rgb * lerp(0.72h, 1.28h, mid * 0.6h + fine * 0.4h);
                col = lerp(col, mossCol, moss);

                // The painted layers and cracks get real relief, so rock catches the light instead of looking poured.
                {
                    float height = (layer * 0.050 - crack * 0.028 + stroke * 0.10) * _Strata * steep * (1.0 - moss) + bump * close_ * (1.0 - moss);
                    float3 dx = ddx(i.ws), dy = ddy(i.ws), r1 = cross(dy, N), r2 = cross(N, dx); float det = dot(dx, r1);
                    float3 grad = sign(det) * (ddx(height) * r1 + ddy(height) * r2); float near_ = saturate(1.5 - i.cs.w * 0.02);
                    N = normalize(lerp(N, normalize(abs(det) * N - grad), near_));
                }
                half corner = ArpCorner(i.cs); half3 tuck = lerp(_ShadowTint.rgb * 0.55h, half3(1, 1, 1), corner); // corners sink into the shade color, never into gray
                Light sun = GetMainLight();
                half shadow = ArpSunShadow(i.ws + normalize(i.n) * (0.55 * steep * _Strata)); // a cliff does not throw hard little shadows of its own bumps on itself
                half nl = smoothstep(0.08h, 0.85h, dot(N, sun.direction) * 0.5h + 0.5h);
                half lit = nl * lerp(0.05h, 1.0h, shadow); half floorShade = (1.0h - shadow) * smoothstep(0.55h, 0.9h, N.y); // shadows on the ground are deep enough to read a jump by
                half3 light = lerp(_ShadowTint.rgb, sun.color, lit) * (1.0h - 0.34h * floorShade);
                half3 ambient = SampleSH(N);
                half3 pts = ArpPointLights(i.ws, i.cs, N, 0.35h);

                half rim = pow(1.0h - saturate(dot(N, view)), 3.0h) * saturate(N.y * 0.6h + 0.55h);
                half3 outc = col * ((light * 0.92h + ambient * 0.45h) * tuck + pts * 0.95h * lerp(1.0h, corner, 0.6h)) * (1.0h - 0.8h * glowIn) + _RimColor.rgb * rim * _RimStrength * (0.35h + 0.65h * lit);
                if (shine > 0.0h) { half3 H = normalize(sun.direction + view); shine *= 1.0h - moss; outc += sun.color * (pow(saturate(dot(N, H)), 42.0h) * lit * shine * 1.3h) + SampleSH(reflect(-view, N)) * (pow(1.0h - saturate(dot(N, view)), 4.0h) * shine * 0.8h); }
                outc += glowCol * glowIn * _Glow;
                outc = lerp(outc, MixFog(outc, i.fog), _FogAmount);
                return half4(ArpHush(outc, i.ws), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float3 _LightDirection;
            struct A { float4 p : POSITION; float3 n : NORMAL; };
            float4 vert(A i) : SV_POSITION
            {
                float4 cs = TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(i.p.xyz), TransformObjectToWorldNormal(i.n), _LightDirection));
                return ApplyShadowClamping(cs);
            }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
        // Depth and normals for contact shadows, water and everything else that has to know where this stands.
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            struct A { float4 p : POSITION; float3 n : NORMAL; };
            struct V { float4 cs : SV_POSITION; float3 n : TEXCOORD0; };
            V vert(A i) { V o; o.cs = TransformWorldToHClip(TransformObjectToWorld(i.p.xyz)); o.n = TransformObjectToWorldNormal(i.n); return o; }
            half4 frag(V i) : SV_Target { return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            struct A { float4 p : POSITION; float3 n : NORMAL; };
            struct V { float4 cs : SV_POSITION; float3 n : TEXCOORD0; };
            V vert(A i) { V o; o.cs = TransformWorldToHClip(TransformObjectToWorld(i.p.xyz)); o.n = TransformObjectToWorldNormal(i.n); return o; }
            half4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.n);
                #if defined(_GBUFFER_NORMALS_OCT)
                float2 o = saturate(PackNormalOctQuadEncode(n) * 0.5 + 0.5); return half4(PackFloat2To888(o), 0);
                #else
                return half4(n, 0);
                #endif
            }
            ENDHLSL
        }
    }
}
