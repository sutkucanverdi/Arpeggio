#ifndef ARPEGGIO_HUSH_INCLUDED
#define ARPEGGIO_HUSH_INCLUDED
// The silence: a sphere in the world inside (or outside) which every color sleeps. Driven by Hush.cs. All zero = off.
float4 _ArpHushAt;  // xyz center, w radius
float4 _ArpHush;    // x how gray, y 1 = gray inside / 0 = gray outside, z golden edge, w softness

half3 ArpHush(half3 c, float3 ws)
{
    if (_ArpHush.x + _ArpHush.z < 0.001) return c;
    float wave = sin(ws.x * 1.7 + ws.y * 2.3) * 0.5 + sin(ws.y * 3.1 - ws.z * 1.3 + ws.x * 0.6) * 0.5;
    float soft = max(0.05, _ArpHush.w), d = distance(ws, _ArpHushAt.xyz) - _ArpHushAt.w + wave * soft * 0.45;
    half inside = 1.0 - smoothstep(-soft, soft, d);
    half gray = _ArpHush.x * lerp(1.0h - inside, inside, (half)_ArpHush.y);
    half l = dot(c, half3(0.30, 0.55, 0.15));
    c = lerp(c, l * half3(0.60, 0.66, 0.82), gray);
    half edge = exp(-d * d / (soft * soft * 0.55));
    return c + half3(1.0, 0.70, 0.30) * edge * _ArpHush.z * (0.25h + l);
}
#endif
