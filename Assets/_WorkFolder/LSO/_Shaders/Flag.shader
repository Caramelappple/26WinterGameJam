Shader "LSO/Flag"
{
    // 메시의 원점이 깃발 윗변이고, z가 위, y가 천의 앞뒤여야 한다
    Properties
    {
        [MainTexture] _BaseMap("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor("Color", Color) = (1, 1, 1, 1)
        _Smoothness("Smoothness", Range(0, 1)) = 0.15
        _Metallic("Metallic", Range(0, 1)) = 0

        [Header(Wind)]
        _WaveStrength("Wave Strength", Range(0, 0.5)) = 0.18
        _WaveSpeed("Wave Speed", Range(0, 10)) = 4
        _WaveDensity("Wave Density", Range(0, 20)) = 8
        _SwingStrength("Swing Strength", Range(0, 0.5)) = 0.12
        _SwingSpeed("Swing Speed", Range(0, 5)) = 1.3
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "UniversalMaterialType" = "Lit" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"

        CBUFFER_START(_Flag)
            float _WaveStrength;
            float _WaveSpeed;
            float _WaveDensity;
            float _SwingStrength;
            float _SwingSpeed;
        CBUFFER_END

        // 윗변은 고정하고 아래로 갈수록 크게 흔든다. x, y: 천의 x, z 방향 기울기, z: 앞뒤로 밀린 거리
        float3 GetWave(float3 position)
        {
            float drop = max(-position.z, 0);
            float3 origin = GetObjectToWorldMatrix()._m03_m13_m23;
            // 깃발마다 흔들리는 때가 다르게
            float offset = dot(origin.xz, float2(2.3, 3.7));

            float side = _WaveDensity * 0.4;
            float phase = drop * _WaveDensity + position.x * side - _Time.y * _WaveSpeed + offset;
            float wave = sin(phase) * _WaveStrength;
            float slope = cos(phase) * _WaveStrength;
            float swing = sin(_Time.y * _SwingSpeed + offset) * _SwingStrength;

            return float3(drop * slope * side, -(wave + swing + drop * slope * _WaveDensity), drop * (wave + swing));
        }

        void Wave(inout float4 position)
        {
            position.y += GetWave(position.xyz).z;
        }

        void Wave(inout float4 position, inout float3 normal)
        {
            float3 wave = GetWave(position.xyz);
            position.y += wave.z;
            normal = normalize(normal - float3(wave.x, 0, wave.y) * normal.y);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment LitPassFragment

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

            Varyings Vert(Attributes input)
            {
                Wave(input.positionOS, input.normalOS);
                return LitPassVertex(input);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"

            Varyings Vert(Attributes input)
            {
                Wave(input.positionOS, input.normalOS);
                return ShadowPassVertex(input);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment DepthOnlyFragment

            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"

            Varyings Vert(Attributes input)
            {
                Wave(input.position);
                return DepthOnlyVertex(input);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment DepthNormalsFragment
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitDepthNormalsPass.hlsl"

            Varyings Vert(Attributes input)
            {
                Wave(input.positionOS, input.normal);
                return DepthNormalsVertex(input);
            }
            ENDHLSL
        }
    }
}
