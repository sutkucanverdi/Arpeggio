// Leaf and blossom cards that sway in the wind. Vertex color rgb = tint, a = how freely the card moves.
Shader "Arpeggio/Foliage"
{
    Properties
    {
        _MainTex ("Leaves", 2D) = "white" {}
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _ShadeColor ("Underside", Color) = (0.55, 0.42, 0.66, 1)
        _Cutoff ("Cutoff", Range(0,1)) = 0.42
        _Wind ("Wind", Range(0,1)) = 0.16
        _Translucency ("Back Light", Range(0,2)) = 0.6
        _FogAmount ("Fog Amount", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
        CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            half4 _BaseColor, _ShadeColor;
            half _Cutoff, _Wind, _Translucency, _FogAmount;
        CBUFFER_END
        float4 _ArpWinds[4]; // rising winds near the camera: x, foot, top, reach
        float3 Sway(float3 ws, half weight)
        {
            float t = _Time.y;
            for (int k = 0; k < 4; k++)
            {
                float4 w = _ArpWinds[k]; if (w.w <= 0.0) continue;
                float dx = ws.x - w.x, pull = exp(-dx * dx / (w.w * w.w)) * smoothstep(w.y - 2.0, w.y + 1.5, ws.y) * (1.0 - smoothstep(w.z, w.z + 4.0, ws.y)) * exp(-max(0.0, ws.z - 3.0) * 0.10) * weight;
                ws.y += pull * (0.62 + 0.20 * sin(t * 6.5 + ws.x * 1.7 - ws.y * 1.9));
                ws.x -= clamp(dx, -1.0, 1.0) * pull * 0.45 - pull * 0.12 * sin(t * 8.3 - ws.y * 1.3 + ws.x);
            }
            float gust = sin(t * 0.7 + ws.x * 0.12) * 0.5 + 0.5;
            ws.x += (sin(t * 1.7 + ws.x * 0.55 + ws.y * 0.4) * 0.6 + sin(t * 3.9 + ws.x * 1.9 + ws.z) * 0.22) * weight * _Wind * (0.45 + gust);
            ws.y += sin(t * 2.6 + ws.x * 1.3 + ws.z * 0.8) * weight * _Wind * 0.22;
            return ws;
        }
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
            #pragma multi_compile_fog
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "ArpeggioLighting.hlsl"
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; half4 c : COLOR; float2 uv : TEXCOORD2; float fog : TEXCOORD3; };
            V vert(A i)
            {
                V o;
                o.ws = Sway(TransformObjectToWorld(i.p.xyz), i.c.a);
                o.cs = TransformWorldToHClip(o.ws);
                o.n = TransformObjectToWorldNormal(i.n);
                o.c = i.c; o.uv = i.uv;
                o.fog = ComputeFogFactor(o.cs.z);
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                clip(tex.a - _Cutoff);
                half3 N = normalize(i.n); // points out of the crown, so the whole tree shades as one soft volume
                half3 col = tex.rgb * i.c.rgb * _BaseColor.rgb;
                Light sun = GetMainLight();
                half shadow = ArpSunShadow(i.ws + N * 0.4);
                half top = smoothstep(-0.55h, 0.75h, N.y);
                half nl = smoothstep(0.05h, 0.9h, dot(N, sun.direction) * 0.5h + 0.5h) * lerp(0.30h, 1.0h, shadow);
                half3 light = lerp(_ShadeColor.rgb, sun.color, nl * 0.7h + top * 0.3h);
                half3 view = GetWorldSpaceNormalizeViewDir(i.ws);
                half back = pow(saturate(dot(-view, sun.direction) * 0.5h + 0.5h), 3.0h) * _Translucency;
                half3 pts = ArpPointLights(i.ws, i.cs, N, 0.6h);
                half corner = ArpCorner(i.cs); half3 outc = col * lerp(_ShadeColor.rgb * 0.75h, half3(1, 1, 1), corner) * (light * 0.86h + SampleSH(N) * 0.35h + pts * 0.7h + sun.color * back * 0.2h);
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
            struct A { float4 p : POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(A i) { V o; o.cs = TransformWorldToHClip(Sway(TransformObjectToWorld(i.p.xyz), i.c.a)); o.uv = i.uv; return o; }
            half4 frag(V i) : SV_Target { clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a - _Cutoff); return 0; }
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
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float3 n : TEXCOORD0; float2 uv : TEXCOORD1; };
            V vert(A i) { V o; o.cs = TransformWorldToHClip(Sway(TransformObjectToWorld(i.p.xyz), i.c.a)); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; return o; }
            half4 frag(V i) : SV_Target { clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a - _Cutoff); return i.cs.z; }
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
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float3 n : TEXCOORD0; float2 uv : TEXCOORD1; };
            V vert(A i) { V o; o.cs = TransformWorldToHClip(Sway(TransformObjectToWorld(i.p.xyz), i.c.a)); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; return o; }
            half4 frag(V i) : SV_Target
            {
                clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a - _Cutoff); float3 n = normalize(i.n);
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
