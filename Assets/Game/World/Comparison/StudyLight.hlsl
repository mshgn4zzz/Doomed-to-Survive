#ifndef LANDING_STUDY_LIGHT_INCLUDED
#define LANDING_STUDY_LIGHT_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
#pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
#pragma multi_compile _ _CLUSTER_LIGHT_LOOP
#pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
#pragma multi_compile_fragment _ _LIGHT_COOKIES
#pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
#pragma multi_compile_fog

half3 StudyDiffuse(Light lamp, half3 albedo, half3 normal, half3 eye)
{
    half incidence = dot(normal, lamp.direction);
    half lightness = saturate((incidence + .16h) / 1.16h);
    half bands = .31h * smoothstep(.03h, .19h, lightness)
        + .41h * smoothstep(.24h, .53h, lightness)
        + .28h * smoothstep(.57h, .90h, lightness);
    half diffuse = lerp(lightness, bands, .42h);
    half edge = 1.h - saturate(dot(normal, eye));
    half rim = edge * edge * saturate(incidence + .6h);
    float3 flux = lamp.color * lamp.distanceAttenuation;
    float power = max(flux.r, max(flux.g, flux.b));
    flux *= rsqrt(1.0 + power * power * .145);
    return (albedo * diffuse + .20h * rim * sqrt(albedo)) * flux * lamp.shadowAttenuation;
}

half4 StudyShade(float3 world, float4 pixel, half3 normal, half3 paint, half occlusion, half contour, half fog)
{
    half3 eye = GetWorldSpaceNormalizeViewDir(world);
    half3 ambient = half3(.285h, .321h, .393h) * (.93h + .16h * normal.y);
    half3 color = paint * ambient;
    half4 shadowMask = half4(1, 1, 1, 1);
#if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
    float4 shadowPosition = ComputeScreenPos(TransformWorldToHClip(world));
#else
    float4 shadowPosition = TransformWorldToShadowCoord(world);
#endif
    Light sun = GetMainLight(shadowPosition, world, shadowMask);
    color += StudyDiffuse(sun, paint, normal, eye) * .85h;
#if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX)
    #if USE_CLUSTER_LIGHT_LOOP
        InputData inputData = (InputData)0;
        inputData.positionWS = world;
        inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(pixel);
        [loop] for (uint j = 0; j < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); j++)
        {
            color += StudyDiffuse(GetAdditionalLight(j, world, shadowMask), paint, normal, eye);
        }
    #endif
    uint lightCount = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(lightCount)
        Light source = GetAdditionalLight(lightIndex, world, shadowMask);
        color += StudyDiffuse(source, paint, normal, eye) * .86h;
    LIGHT_LOOP_END
#endif
    color *= occlusion;
    color = lerp(color, paint * .74h, contour);
    return half4(MixFog(color, fog), 1.h);
}

#endif
