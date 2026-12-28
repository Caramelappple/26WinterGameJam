Shader "LSO/Tilt Shift"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZTest Always
        ZWrite Off
        Cull Off

        Pass
        {
            Name "Depth Blur"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            #define SAMPLES 48
            #define GOLDEN_ANGLE 2.39996323

            TEXTURE2D_X_FLOAT(_TiltShiftDepth);

            float _Radius;
            float _FocusDistance;
            float _Width;
            float _Falloff;

            // 멀리 볼 땐 화면 높이 기준으로, 확대할 땐 선명한 범위가 좁아지지 않게
            float BlurPixels(float2 uv)
            {
                float raw = SAMPLE_TEXTURE2D_X_LOD(_TiltShiftDepth, sampler_PointClamp, uv, 0).r;
                float offset = abs(LinearDepthToEyeDepth(raw) - _FocusDistance) / (2 * max(unity_OrthoParams.y, 6));
                return smoothstep(_Width, _Width + _Falloff, offset) * _Radius * _ScreenParams.y / 1080;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = input.texcoord;
                float radius = BlurPixels(uv);
                half4 sum = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, 0);
                if (radius < 0.5) return sum;

                float total = 1;

                [unroll]
                for (int i = 1; i < SAMPLES; i++)
                {
                    float distance = sqrt((float)i / SAMPLES) * radius;
                    float2 direction;
                    sincos(i * GOLDEN_ANGLE, direction.y, direction.x);
                    float2 tap = uv + direction * distance / _ScreenParams.xy;

                    // 선명한 물체가 흐린 배경으로 번지지 않게
                    float weight = saturate(BlurPixels(tap) - distance + 1);
                    sum += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, tap, 0) * weight;
                    total += weight;
                }

                return sum / total;
            }
            ENDHLSL
        }
    }
}
