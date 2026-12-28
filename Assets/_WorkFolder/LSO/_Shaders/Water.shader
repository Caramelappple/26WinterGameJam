Shader "LSO/Water"
{
    Properties
    {
        _DeepColor("Deep Color", Color) = (0.24, 0.55, 0.62, 1)
        _ShallowColor("Shallow Color", Color) = (0.40, 0.75, 0.74, 1)
        _LineColor("Line Color", Color) = (0.80, 0.95, 0.90, 1)
        _ShallowDepth("Shallow Depth", Range(0.05, 2)) = 0.45
        _LineDepth("Line Depth", Range(0, 0.3)) = 0.06
        _LineGlow("Line Glow", Range(0, 4)) = 1.4
        _LineWave("Line Wave", Range(0, 1)) = 0.7
        _PaintStrength("Paint Strength", Range(0, 1)) = 0.2
        _FogExponent("Fog Exponent", Range(0.1, 5)) = 2.22
        _FogMaxStrength("Fog Max Strength", Range(0, 1)) = 0.978
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-10" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Noise.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor;
                half4 _ShallowColor;
                half4 _LineColor;
                float _ShallowDepth;
                float _LineDepth;
                float _LineGlow;
                float _LineWave;
                float _PaintStrength;
                float _FogExponent;
                float _FogMaxStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(input.positionCS);
                float rawDepth = SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                    rawDepth = lerp(UNITY_NEAR_CLIP_VALUE, 1, rawDepth);
                #endif

                // 월드 좌표로 되돌려 재면 Orthographic 카메라에서도 거리가 맞는다
                float3 groundWS = ComputeWorldSpacePosition(uv, rawDepth, UNITY_MATRIX_I_VP);
                float depth = max(0, input.positionWS.y - groundWS.y);

                half3 color = lerp(_ShallowColor.rgb, _DeepColor.rgb, smoothstep(0, _ShallowDepth, depth));

                float2 position = input.positionWS.xz;
                float paint = Noise(position * 0.35) * 0.6 + Noise(position * 1.1 + 40) * 0.4;
                color *= 1 + (paint - 0.5) * _PaintStrength;

                float wave = Noise(position * 2.2 + _Time.y * 0.25) * 0.7 + Noise(position * 6 - _Time.y * 0.2) * 0.3;
                float lineDepth = _LineDepth * lerp(1, wave * 2, _LineWave);
                float foam = step(depth, lineDepth);
                float ripple = step(abs(depth - _LineDepth * 2.6 - wave * _LineDepth), _LineDepth * 0.12) * step(0.55, Noise(position * 1.3 + 90));
                foam = max(foam, ripple);

                Light light = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half3 lighting = light.color * (saturate(light.direction.y) * light.shadowAttenuation) + SampleSH(half3(0, 1, 0));
                color *= lighting;
                color = lerp(color, _LineColor.rgb * _LineGlow, foam);

                #if defined(FOG_LINEAR_KEYWORD_DECLARED)
                if (FOG_LINEAR)
                {
                    float viewDepth = -TransformWorldToView(input.positionWS).z;
                    float fog = 1 - ComputeFogFactorZ0ToFar(viewDepth);
                    color = lerp(color, unity_FogColor.rgb, min(pow(fog, _FogExponent), _FogMaxStrength));
                }
                #endif

                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
