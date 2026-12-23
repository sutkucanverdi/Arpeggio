// The map scroll. _Mode 0: the paper itself. _Mode 1: one painted piece of the world, visible where the cat has been.
Shader "Arpeggio/Map"
{
    Properties
    {
        _MainTex ("Painting", 2D) = "white" {}
        _Seen ("Explored, along x", 2D) = "white" {}
        _Mode ("Paper / Painting", Float) = 0
        _Area ("World x, y, width, height of this quad", Vector) = (0,0,1,1)
        _SeenArea ("World x, width, y, height of the explored picture", Vector) = (0,1,0,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            sampler2D _MainTex, _Seen; float _Mode; float4 _Area, _SeenArea, _ClipRect;
            struct A { float4 p : POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; float2 p : TEXCOORD1; };
            V vert(A i) { V o; o.cs = UnityObjectToClipPos(i.p); o.c = i.c; o.uv = i.uv; o.p = i.p.xy; return o; }
            float H(float2 p) { float3 q = frac(p.xyx * 0.1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
            float N(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(H(i), H(i + float2(1,0)), f.x), lerp(H(i + float2(0,1)), H(i + 1), f.x), f.y); }
            float F(float2 p) { return N(p) * 0.5 + N(p * 2.1 + 7.1) * 0.3 + N(p * 4.3 + 3.7) * 0.2; }
            float4 frag(V i) : SV_Target
            {
                float2 w = _Area.xy + i.uv * _Area.zw; float wob = (F(w * 0.16) - 0.5) * 16 + (N(w * 0.9) - 0.5) * 3;
                float seen = tex2D(_Seen, float2((w.x + wob * 0.6 - _SeenArea.x) / _SeenArea.y, (w.y + (N(w * 0.13 + 9) - 0.5) * 9 - _SeenArea.z) / _SeenArea.w)).r; seen = smoothstep(0.30, 0.62, seen); float4 o;
                if (_Mode < 0.5)
                {
                    float2 px = i.uv * float2(1720, 800); // paper grain stays with the sheet, not with the painting
                    float3 paper = float3(0.905, 0.835, 0.690) * lerp(0.90, 1.06, F(px * 0.006)); paper *= 1 - 0.10 * smoothstep(0.55, 0.95, N(px * float2(0.02, 0.55))) - 0.05 * H(floor(px));
                    paper = lerp(paper, float3(0.74, 0.58, 0.40), 0.55 * smoothstep(0.60, 0.80, F(px * 0.0032 + 4)));
                    // far mountains in thin ink, three washes deep, and a red sun over the summit
                    float way = lerp(10, 66, saturate((w.x - 60) / 840)); float2 sun = (w - float2(790, 98)) / 11; paper = lerp(paper, float3(0.80, 0.24, 0.17), 0.80 * smoothstep(1.03, 0.97, length(sun)) * (0.85 + 0.15 * F(w * 0.8)));
                    for (int m = 0; m < 3; m++) { float2 mp = float2(w.x * (0.020 + m * 0.013) + m * 31.7, m * 5.1); float top = way + 40 - m * 13 + (N(mp) * 34 + N(mp * 3.1) * 11 + N(mp * 9) * 3) * (1 - m * 0.18) - 12; float in1 = smoothstep(-0.25, 0.35, top - w.y), deep = saturate((top - w.y) / (26 - m * 4)); paper = lerp(paper, paper * lerp(float3(0.52, 0.52, 0.62), float3(0.60, 0.50, 0.50), m * 0.5), in1 * (1 - deep) * (1 - deep) * (0.50 + m * 0.10)); }
                    // unknown country: rows of ink clouds
                    float2 c = w * 0.085; c.y += sin(c.x * 1.3) * 0.25; float row = floor(c.y); float2 cell = float2(frac(c.x + 0.5 * fmod(abs(row), 2.0)) - 0.5, frac(c.y)); float rr = length(cell * float2(1, 1.0)); float rings = 0;
                    for (int k = 0; k < 3; k++) rings = max(rings, 1 - smoothstep(0.012, 0.030, abs(rr - (0.46 - k * 0.12)))); rings *= step(0, cell.y) * (0.55 + 0.45 * N(w * 0.5));
                    float3 wash = paper * float3(0.80, 0.77, 0.80); wash = lerp(wash, float3(0.36, 0.30, 0.36), rings * 0.42); paper = lerp(wash, paper, seen); paper *= 1 - 0.22 * (1 - abs(seen * 2 - 1)) ;
                    float2 e = abs(i.uv * 2 - 1); paper *= 1 - 0.42 * pow(max(e.x, e.y * 0.94), 7); o = float4(paper, 1);
                }
                else
                {
                    o = tex2D(_MainTex, i.uv); float grain = F(w * 1.7); o.rgb = lerp(o.rgb, float3(0.93, 0.86, 0.73), 0.02 + 0.07 * grain); o.a *= seen;
                }
                o *= i.c;
                #ifdef UNITY_UI_CLIP_RECT
                o.a *= UnityGet2DClipping(i.p, _ClipRect);
                #endif
                return o;
            }
            ENDCG
        }
    }
}
