Shader "LSO/Tilt Shift"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZTest Always
        ZWrite Off
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

        #define SAMPLES 12

        float _Radius;
        float _Center;
        float _Width;
        float _Height;
        float _Falloff;

        half4 Blur(float2 uv, float2 direction)
        {
            float edge = length((uv - float2(0.5, _Center)) / float2(_Width, _Height));
            float amount = smoothstep(1, 1 + _Falloff, edge);
            float2 stride = direction * (amount * _Radius * _ScreenParams.y / 1080 / SAMPLES) / _ScreenParams.xy;

            half4 sum = 0;
            float total = 0;

            [unroll]
            for (int i = -SAMPLES; i <= SAMPLES; i++)
            {
                float weight = exp(-3.0 * i * i / (SAMPLES * SAMPLES));
                sum += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv + stride * i, 0) * weight;
                total += weight;
            }

            return sum / total;
        }
        ENDHLSL

        Pass
        {
            Name "Horizontal"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Varyings input) : SV_Target
            {
                return Blur(input.texcoord, float2(1, 0));
            }
            ENDHLSL
        }

        Pass
        {
            Name "Vertical"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Varyings input) : SV_Target
            {
                return Blur(input.texcoord, float2(0, 1));
            }
            ENDHLSL
        }
    }
}
