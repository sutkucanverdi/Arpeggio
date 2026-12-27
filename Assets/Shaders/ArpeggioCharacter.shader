// Living things: soft two-tone light, a bright edge that lifts them off the painting, and a thin ink line.
Shader "Arpeggio/Character"
{
    Properties
    {
        _BaseColor ("Tint", Color) = (1,1,1,1)
        _ShadowTint ("Shadow Tint", Color) = (0.50, 0.46, 0.68, 1)
        _RimColor ("Edge Light", Color) = (1, 0.90, 0.78, 1)
        _RimStrength ("Edge Strength", Range(0,3)) = 0.9
        _Glow ("Glow", Range(0,6)) = 1.6
        _InkColor ("Ink", Color) = (0.09, 0.05, 0.10, 1)
        _InkWidth ("Ink Width", Range(0,0.05)) = 0.011
        _Flash ("Hit Flash (alpha = amount)", Color) = (1,1,1,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor, _ShadowTint, _RimColor, _InkColor, _Flash;
            half _RimStrength, _Glow, _InkWidth;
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
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; half4 c : COLOR; float3 os : TEXCOORD2; float fog : TEXCOORD3; };
            V vert(A i)
            {
                V o; o.ws = TransformObjectToWorld(i.p.xyz); o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(i.n);
                o.c = i.c; o.os = i.p.xyz; o.fog = ComputeFogFactor(o.cs.z); return o;
            }
            half4 frag(V i) : SV_Target
            {
                half3 N = normalize(i.n), view = GetWorldSpaceNormalizeViewDir(i.ws);
                // Brush grain sticks to the body, so it never swims while moving.
                half grain = ArpNoise(i.os * 17.0) * 0.6h + ArpNoise(i.os * 46.0) * 0.4h;
                half3 paint = pow(max(i.c.rgb, 0.0h), 1.9h); // colors were picked on screen, lighting happens in linear light
                half3 col = paint * _BaseColor.rgb * lerp(0.90h, 1.12h, grain);
                Light sun = GetMainLight();
                half shadow = ArpSunShadow(i.ws + N * 0.05);
                half nl = dot(N, sun.direction) * 0.5h + 0.5h;
                half lit = smoothstep(0.34h, 0.62h, nl + (grain - 0.5h) * 0.08h) * lerp(0.45h, 1.0h, shadow);
                half3 light = lerp(_ShadowTint.rgb, sun.color, lit);
                half3 pts = ArpPointLights(i.ws, i.cs, N, 0.35h);
                half fres = pow(1.0h - saturate(dot(N, view)), 2.6h);
                half rim = fres * saturate(N.y * 0.55h + 0.6h);
                half corner = ArpCorner(i.cs); half3 outc = col * lerp(_ShadowTint.rgb * 0.7h, half3(1, 1, 1), corner) * (light * 0.95h + SampleSH(N) * 0.5h + pts * 0.9h) * (1.0h - 0.75h * i.c.a);
                outc += _RimColor.rgb * rim * _RimStrength * (0.4h + 0.6h * lit) * (0.35h + col * 0.9h);
                outc += paint * i.c.a * _Glow;
                outc = lerp(outc, MixFog(outc, i.fog), 0.45h);
                { half lit = dot(outc, half3(0.3, 0.55, 0.15)); outc = lerp(outc, _Flash.rgb * (lerp(lit * 1.5h + 0.12h, 0.95h, _Flash.a * _Flash.a) + 0.9h * fres), _Flash.a); }
                return half4(ArpHush(outc, i.ws), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Ink"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            struct A { float4 p : POSITION; float3 n : NORMAL; half4 c : COLOR; };
            struct V { float4 cs : SV_POSITION; half3 c : COLOR; float fog : TEXCOORD0; };
            V vert(A i)
            {
                V o; float3 ws = TransformObjectToWorld(i.p.xyz); float3 n = TransformObjectToWorldNormal(i.n);
                float far = distance(ws, _WorldSpaceCameraPos);
                ws += n * _InkWidth * clamp(far * 0.06, 0.6, 1.8); // about the same on screen at any distance
                o.cs = TransformWorldToHClip(ws); o.c = lerp(_InkColor.rgb * 0.5, pow(max(i.c.rgb, 0), 1.9) * 0.16, 0.5); o.fog = ComputeFogFactor(o.cs.z); return o;
            }
            half4 frag(V i) : SV_Target { return half4(lerp(i.c, MixFog(i.c, i.fog), 0.5), 1); }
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
            float4 vert(A i) : SV_POSITION { return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(i.p.xyz), TransformObjectToWorldNormal(i.n), _LightDirection))); }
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
