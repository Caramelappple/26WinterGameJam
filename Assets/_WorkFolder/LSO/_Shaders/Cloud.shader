Shader "LSO/Cloud"
{
    Properties
    {
        _Color("Color", Color) = (0.97, 0.98, 0.97, 0.95)
        _ShadeColor("Shade Color", Color) = (0.68, 0.86, 0.90, 0.75)
        _NightColor("Night Color", Color) = (0.2, 0.25, 0.42, 1)
        _Scale("Scale", Range(0.02, 1)) = 0.16
        _Cover("Cover", Range(0, 1)) = 0.5
        _InnerRadius("Inner Radius", Float) = 25
        _FadeWidth("Fade Width", Float) = 6
        _Drift("Drift", Vector) = (0.12, 0.05, 0, 0)
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Noise.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half4 _ShadeColor;
                half4 _NightColor;
                float _Scale;
                float _Cover;
                float _InnerRadius;
                float _FadeWidth;
                float4 _Drift;
            CBUFFER_END

            // DayCycle이 채우는 값
            float _Darkness;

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

            float Puff(float2 p)
            {
                return Noise(p) * 0.6 + Noise(p * 2.3 + 17) * 0.3 + Noise(p * 5.1 + 41) * 0.1;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 offset = input.positionWS.xz - TransformObjectToWorld(float3(0, 0, 0)).xz;
                float mask = smoothstep(_InnerRadius, _InnerRadius + _FadeWidth, length(offset));
                float2 position = (input.positionWS.xz + _Drift.xy * _Time.y) * _Scale;

                float density = Puff(position) + (mask - 1) * 0.6;
                float core = Puff(position + float2(0.12, 0.2)) + (mask - 1) * 0.6;

                float body = smoothstep(_Cover, _Cover + 0.015, density);
                float light = smoothstep(_Cover + 0.04, _Cover + 0.055, core);

                half4 color = lerp(_ShadeColor, _Color, light);
                color.a *= body;
                color.rgb *= lerp(1, _NightColor.rgb, _Darkness);
                return color;
            }
            ENDHLSL
        }
    }
}
