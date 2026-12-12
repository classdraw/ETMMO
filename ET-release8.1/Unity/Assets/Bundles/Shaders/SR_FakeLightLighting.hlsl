#ifndef SR_FAKE_LIGHT_LIGHTING_INCLUDED
#define SR_FAKE_LIGHT_LIGHTING_INCLUDED

#define LIGHT_DISTANCE_ATTENUATION_AFFECT_BY_RANGE 1
#include "../../Scripts/ThirdParty/FakeLight/ShaderLibrary/FakeLightEnv.hlsl"

half3 SR_GetCappedFakeIrradiance(
    float3 positionWS,
    half3 normalWS,
    half maxIrradiance,
    half3 mainLightDirection,
    half mainShadowAttenuation)
{
    half3 irradiance = GetFakeLight(positionWS, normalWS, mainLightDirection, mainShadowAttenuation);
    half peak = max(irradiance.r, max(irradiance.g, irradiance.b));
    irradiance *= maxIrradiance / (maxIrradiance + peak);
    return irradiance;
}

half SR_FakeLightFillMaskFromLuminance(half luminance)
{
    return 1.0h - smoothstep(0.12h, 0.52h, luminance);
}

half3 SR_ApplyFakeLight(
    half3 litColor,
    half3 albedo,
    float3 positionWS,
    half3 normalWS,
    half3 mainLightDirection,
    half mainShadowAttenuation)
{
    half3 irradiance = SR_GetCappedFakeIrradiance(
        positionWS, normalWS, 0.75h, mainLightDirection, mainShadowAttenuation);
    return litColor + albedo * irradiance;
}

half3 SR_ApplyFakeLightShadowFill(
    half3 litColor,
    half3 albedo,
    float3 positionWS,
    half3 normalWS,
    half3 mainLightDirection,
    half mainShadowAttenuation)
{
    half3 irradiance = SR_GetCappedFakeIrradiance(
        positionWS, normalWS, 0.42h, mainLightDirection, mainShadowAttenuation);
    half lum = dot(litColor, half3(0.2126h, 0.7152h, 0.0722h));
    half fillMask = SR_FakeLightFillMaskFromLuminance(lum);
    return litColor + albedo * irradiance * fillMask;
}

half4 SR_ApplyFakeLightToPreRampLight(
    half4 preRampLight,
    float3 positionWS,
    half3 normalWS,
    half3 mainLightDirection,
    half mainShadowAttenuation)
{
    half3 irradiance = SR_GetCappedFakeIrradiance(
        positionWS, normalWS, 0.38h, mainLightDirection, mainShadowAttenuation);
    half lum = dot(preRampLight.rgb, half3(0.2126h, 0.7152h, 0.0722h));
    half fillMask = SR_FakeLightFillMaskFromLuminance(lum);
    preRampLight.rgb += irradiance * fillMask;
    return preRampLight;
}

#endif