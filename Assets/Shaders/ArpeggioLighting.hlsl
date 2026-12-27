#ifndef ARPEGGIO_LIGHTING_INCLUDED
#define ARPEGGIO_LIGHTING_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "ArpeggioHush.hlsl"

float ArpHash(float3 p)
{
    p = frac(p * 0.1031);
    p += dot(p, p.yzx + 33.33);
    return frac((p.x + p.y) * p.z);
}

float ArpNoise(float3 p)
{
    float3 i = floor(p), f = saturate(p - i); // from the same floor, or a flat sheet on a whole number tears into stripes
    f = f * f * (3.0 - 2.0 * f);
    float a = lerp(lerp(ArpHash(i), ArpHash(i + float3(1,0,0)), f.x), lerp(ArpHash(i + float3(0,1,0)), ArpHash(i + float3(1,1,0)), f.x), f.y);
    float b = lerp(lerp(ArpHash(i + float3(0,0,1)), ArpHash(i + float3(1,0,1)), f.x), lerp(ArpHash(i + float3(0,1,1)), ArpHash(i + float3(1,1,1)), f.x), f.y);
    return lerp(a, b, f.z);
}

// Lanterns, wells and shrines. Works with both Forward and Forward+.
half3 ArpPointLights(float3 positionWS, float4 positionCS, half3 N, half wrap)
{
    half3 sum = 0;
#if defined(_ADDITIONAL_LIGHTS) || USE_CLUSTER_LIGHT_LOOP
    InputData inputData = (InputData)0;
    inputData.positionWS = positionWS;
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);
    uint pixelLightCount = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(pixelLightCount)
        Light l = GetAdditionalLight(lightIndex, positionWS);
        half n = saturate(dot(N, l.direction) * (1.0h - wrap) + wrap);
        sum += l.color * (l.distanceAttenuation * n);
    LIGHT_LOOP_END
#endif
    // Soft shoulder: a lantern next to a wall should glow, not burn out.
    return sum / (1.0h + 0.55h * max(sum.r, max(sum.g, sum.b)));
}

// How deep in a corner this pixel sits: 1 in the open, less where things touch.
half ArpCorner(float4 positionCS)
{
#if defined(_SCREEN_SPACE_OCCLUSION)
    return SampleAmbientOcclusion(GetNormalizedScreenSpaceUV(positionCS));
#else
    return 1.0h;
#endif
}

half ArpSunShadow(float3 positionWS)
{
#if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
    return MainLightRealtimeShadow(TransformWorldToShadowCoord(positionWS));
#else
    return 1.0h;
#endif
}
#endif
