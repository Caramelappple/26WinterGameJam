Shader "LSO/Light Beam"
{
    Properties
    {
        [HDR] _Color("Color", Color) = (1, 0.82, 0.5, 1)
        _Strength("Strength", Range(0, 2)) = 0.45
        _Softness("Softness", Range(0.5, 6)) = 2
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+10" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Strength;
                float _Softness;
            CBUFFER_END

            // DayCycle이 채우는 값
            float _Darkness;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                // y: 등에서 0, 빛줄기 끝에서 1
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float along : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.along = input.uv.y;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float edge = pow(saturate(dot(normalize(input.normalWS), view)), _Softness);
                float fade = (1 - input.along) * (1 - input.along);
                return half4(_Color.rgb * (edge * fade * _Strength * _Darkness), 1);
            }
            ENDHLSL
        }
    }
}
