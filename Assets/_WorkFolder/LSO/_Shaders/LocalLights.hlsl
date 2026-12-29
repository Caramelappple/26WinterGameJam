#ifndef LSO_LOCAL_LIGHTS_INCLUDED
#define LSO_LOCAL_LIGHTS_INCLUDED

// 등불처럼 해가 아닌 빛을 모두 더한다. 바닥처럼 법선을 위로 본다
half3 GetLocalLights(float3 positionWS, float4 positionCS)
{
    half3 sum = 0;

    #if defined(_ADDITIONAL_LIGHTS) || defined(_CLUSTER_LIGHT_LOOP)
    InputData inputData = (InputData)0;
    inputData.positionWS = positionWS;
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);

    uint count = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(count)
        Light light = GetAdditionalLight(lightIndex, positionWS);
        sum += light.color * (light.distanceAttenuation * saturate(light.direction.y + 0.2));
    LIGHT_LOOP_END
    #endif

    return sum;
}

#endif
