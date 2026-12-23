// Turns a photograph of the world into watercolor with an ink line. Used only while the map is painted in the editor.
Shader "Hidden/Arpeggio/MapInk"
{
    Properties { _MainTex ("", 2D) = "black" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex; float4 _MainTex_TexelSize;
        struct V { float4 cs : SV_POSITION; float2 uv : TEXCOORD0; };
        V vert(appdata_img i) { V o; o.cs = UnityObjectToClipPos(i.vertex); o.uv = i.texcoord; return o; }
        ENDCG
        Pass // 0: brush strokes (the calmest of four neighbourhoods wins)
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            float4 frag(V i) : SV_Target
            {
                const int R = 4; float4 best = 0; float low = 1e9;
                for (int q = 0; q < 4; q++)
                {
                    float2 d = float2(q % 2 == 0 ? 1 : -1, q < 2 ? 1 : -1); float4 m = 0; float3 s = 0;
                    for (int y = 0; y <= R; y++) for (int x = 0; x <= R; x++) { float4 c = tex2Dlod(_MainTex, float4(i.uv + float2(x, y) * d * _MainTex_TexelSize.xy, 0, 0)); m += c; s += c.rgb * c.rgb; }
                    m /= 25.0; s = abs(s / 25.0 - m.rgb * m.rgb); float v = s.r + s.g + s.b; if (v < low) { low = v; best = m; }
                }
                return best;
            }
            ENDCG
        }
        Pass // 1: ink where the shape or the tone changes
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            float4 S(float2 uv, float x, float y) { float4 c = tex2D(_MainTex, uv + float2(x, y) * _MainTex_TexelSize.xy); return float4(dot(c.rgb, float3(0.3, 0.55, 0.15)), c.a, 0, 0); }
            float4 frag(V i) : SV_Target
            {
                float4 c = tex2D(_MainTex, i.uv); float2 e = 0;
                for (int k = 1; k <= 2; k++) { float2 gx = S(i.uv, k, 0).xy - S(i.uv, -k, 0).xy, gy = S(i.uv, 0, k).xy - S(i.uv, 0, -k).xy; e += sqrt(gx * gx + gy * gy); }
                float ink = saturate(smoothstep(0.55, 1.4, e.y) * 0.95 + smoothstep(0.30, 0.95, e.x) * 0.55);
                float3 col = c.rgb / max(c.a, 0.05); float l = dot(col, float3(0.3, 0.55, 0.15));
                col = lerp(l.xxx, col, 1.42); col = pow(saturate(col * 1.10 + 0.01), 0.92);
                col = lerp(col, float3(0.17, 0.11, 0.16), ink); return float4(col, saturate(c.a));
            }
            ENDCG
        }
    }
}
