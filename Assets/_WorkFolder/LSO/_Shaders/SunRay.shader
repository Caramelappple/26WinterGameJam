//인트로에서 병을 비추는 햇살. Light Beam 메시에 입히고 천천히 일렁인다
Shader "LSO/Sun Ray"
{
    Properties
    {
        [HDR] _Color("Color", Color) = (1, 0.86, 0.6, 1)
        _Strength("Strength", Range(0, 2)) = 0.3
        _Softness("Softness", Range(0.5, 6)) = 2.5
        _Shimmer("Shimmer", Range(0, 1)) = 0.3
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
                float _Shimmer;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                // y: 꼭지에서 0, 빛줄기 끝에서 1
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
                //양 끝은 흐리게, 병이 있는 아래쪽은 밝게 남긴다
                float fade = smoothstep(0, 0.4, input.along) * (1 - smoothstep(0.55, 0.86, input.along));
                //줄기마다 위치가 달라서 서로 다른 박자로 일렁인다
                float3 origin = TransformObjectToWorld(float3(0, 0, 0));
                float shimmer = 1 + sin(_Time.y * 0.9 + origin.x * 3.1 + origin.z * 1.7) * _Shimmer;
                //수면에 닿는 자리가 타원으로 잘려 보이지 않게 낮은 곳은 지운다
                fade *= smoothstep(0, 0.45, input.positionWS.y);
                return half4(_Color.rgb * (edge * fade * shimmer * _Strength), 1);
            }
            ENDHLSL
        }
    }
}
