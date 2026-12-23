// Light, petals and dust. Premultiplied: _Add moves from ordinary see-through paint (0) to pure light (1).
Shader "Arpeggio/Fx"
{
    Properties
    {
        _MainTex ("Shape (alpha)", 2D) = "white" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        _Boost ("Brightness", Range(0,8)) = 1.6
        _Add ("Light", Range(0,1)) = 0.8
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+120" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST; half4 _Tint; half _Boost, _Add;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; };
            struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; half4 c : COLOR; };
            V vert(A i) { V o; o.cs = TransformObjectToHClip(i.p.xyz); o.uv = i.uv; o.c = i.c * _Tint; return o; }
            half4 frag(V i) : SV_Target
            {
                half a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a * i.c.a;
                return half4(i.c.rgb * a * _Boost, a * (1.0h - _Add));
            }
            ENDHLSL
        }
    }
}
