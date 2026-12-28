Shader "LSO/Ink Line"
{
    Properties
    {
        _InkColor("Ink Color", Color) = (0.02, 0.03, 0.06, 1)
        _Thickness("Thickness", Range(0.5, 6)) = 1.6
        _DepthEdge("Depth Edge", Range(0.01, 1)) = 0.12
        _NormalEdge("Normal Edge", Range(0.01, 1)) = 0.25
        _Wobble("Wobble", Range(0, 8)) = 2.5
        _WobbleScale("Wobble Scale", Range(0.1, 10)) = 2.5
        _SketchAlpha("Sketch Alpha", Range(0, 1)) = 0.7
        _WaterFade("Water Fade", Range(0.01, 2)) = 0.25
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-5" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Front
            ZTest Always
            ZWrite Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"
            #include "Noise.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _InkColor;
                float _Thickness;
                float _DepthEdge;
                float _NormalEdge;
                float _Wobble;
                float _WobbleScale;
                float _SketchAlpha;
                float _WaterFade;
            CBUFFER_END

            float4 Vert(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }

            float3 GetWorldPosition(float2 uv)
            {
                float rawDepth = SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                    rawDepth = lerp(UNITY_NEAR_CLIP_VALUE, 1, rawDepth);
                #endif
                return ComputeWorldSpacePosition(uv, rawDepth, UNITY_MATRIX_I_VP);
            }

            float IsEdge(float3 position, float3 normal, float3 sidePosition, float3 sideNormal)
            {
                float drop = -dot(normal, sidePosition - position);
                float bend = 1 - dot(normal, sideNormal);
                return max(step(_DepthEdge, drop), step(_NormalEdge, bend) * step(-0.02, drop));
            }

            float GetEdge(float2 uv, float2 texel)
            {
                float3 position = GetWorldPosition(uv);
                float3 normal = SampleSceneNormals(uv);
                if (dot(normal, normal) < 0.5) return 0;

                const float2 offsets[4] = { float2(1, 0), float2(-1, 0), float2(0, 1), float2(0, -1) };
                float edge = 0;

                [unroll]
                for (int i = 0; i < 4; i++)
                {
                    float2 sideUV = uv + offsets[i] * texel;
                    float3 sidePosition = GetWorldPosition(sideUV);
                    float3 sideNormal = SampleSceneNormals(sideUV);
                    float side = IsEdge(position, normal, sidePosition, sideNormal);

                    // 꺾인 모서리는 양쪽 면에서 다 잡혀 두 배로 굵어지니 한쪽 면에만 긋는다
                    if (dot(sideNormal, sideNormal) > 0.5 && IsEdge(sidePosition, sideNormal, position, normal) > 0)
                        side *= step(0, dot(normal - sideNormal, float3(0.37, 0.83, 0.42)));

                    edge = max(edge, side);
                }

                return edge * saturate(1 + position.y / _WaterFade);
            }

            half4 Frag(float4 positionCS : SV_POSITION) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(positionCS);
                float2 pixel = _ScreenParams.y / 1080 / _ScreenParams.xy;

                // 월드 기준으로 흔들어야 카메라를 움직여도 선이 화면에 붙어 다니지 않는다
                float3 position = GetWorldPosition(uv);
                float2 seed = (position.xz + position.y) * _WobbleScale;
                float2 wobble = float2(Noise(seed), Noise(seed + 37)) - 0.5;

                float ink = GetEdge(uv + wobble * _Wobble * pixel, pixel * _Thickness);

                float2 slide = (float2(Noise(seed * 0.6 + 71), Noise(seed * 0.6 + 113)) - 0.5) * 3;
                float sketch = GetEdge(uv + slide * _Wobble * pixel, pixel * _Thickness * 0.6);
                sketch *= smoothstep(0.35, 0.5, Noise(seed * 0.8 + 19)) * _SketchAlpha;

                return half4(_InkColor.rgb, max(ink, sketch) * _InkColor.a);
            }
            ENDHLSL
        }
    }
}
