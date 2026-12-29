Shader "LSO/Grass"
{
    Properties
    {
        _GrassColor("Grass Color", Color) = (0.557, 0.705, 0.448, 1)
        _HillColor("Hill Color", Color) = (0.416, 0.599, 0.381, 1)
        _TipBrightness("Tip Brightness", Range(1, 2)) = 1.12
        _RootBrightness("Root Brightness", Range(0.5, 1.5)) = 0.98
        _ShadowFloor("Shadow Floor", Range(0, 1)) = 0.4

        [Header(Wind)]
        _WindDirection("Wind Direction", Vector) = (1, 0, 0.4, 0)
        _SwayStrength("Sway Strength", Range(0, 0.15)) = 0.025
        _SwaySpeed("Sway Speed", Range(0, 5)) = 1.6
        _GustScale("Gust Scale", Range(0.05, 2)) = 0.45

        // GrassField가 채우는 값. 여기 선언해야 머티리얼 에셋에 저장된다
        [HideInInspector] _CellMap("Cell Map", 2D) = "white" {}
        [HideInInspector] _Area("Area", Vector) = (0, 0, 1, 1)
        [HideInInspector] _GroundTint("Ground Tint", Color) = (1, 1, 1, 1)
        [HideInInspector] _GroundSaturation("Ground Saturation", Float) = 1
        [HideInInspector] _LowBrightness("Low Brightness", Float) = 1
        [HideInInspector] _HighBrightness("High Brightness", Float) = 1
        [HideInInspector] _HighHeight("High Height", Float) = 1
    }

    SubShader
    {
        // 건설 격자가 깊이 텍스처로 바닥 위치를 읽으므로, 깊이를 복사한 뒤에 그려 풀이 섞이지 않게 한다
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+501" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite On

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP

            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Noise.hlsl"
            #include "LocalLights.hlsl"

            TEXTURE2D(_CellMap);

            CBUFFER_START(UnityPerMaterial)
                half4 _GrassColor;
                half4 _HillColor;
                float _TipBrightness;
                float _RootBrightness;
                float4 _WindDirection;
                float _SwayStrength;
                float _SwaySpeed;
                float _GustScale;
                float _ShadowFloor;
                float4 _Area;
                // 아래 값은 GrassField가 지형 머티리얼에서 옮겨 온다
                half4 _GroundTint;
                float _GroundSaturation;
                float _LowBrightness;
                float _HighBrightness;
                float _HighHeight;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                // x, y: 뿌리의 xz 위치
                float2 root : TEXCOORD0;
                // x: 뿌리 0에서 끝 1, y: 언덕 색 비율, z: 뿌리 높이
                float3 blade : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 color : TEXCOORD1;
                float fogFactor : TEXCOORD2;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 position = TransformObjectToWorld(input.positionOS.xyz);
                float tip = input.blade.x;

                float2 wind = normalize(_WindDirection.xz);
                float gust = Noise(input.root * _GustScale - wind * _Time.y * _SwaySpeed * 0.5);
                float wave = sin(dot(input.root, wind) * 2.2 - _Time.y * _SwaySpeed + Hash(input.root) * 2);
                float sway = (wave * 0.5 + gust * 1.6 - 0.6) * _SwayStrength * tip * tip;
                position.xz += wind * sway;
                position.y -= sway * sway * 4;

                // 건물이 있는 칸의 풀은 한 점으로 접어서 숨긴다
                int2 cell = int2(floor(input.root) - _Area.xy);
                if (LOAD_TEXTURE2D(_CellMap, cell).r < 0.5)
                    position = float3(input.root.x, input.blade.z - 1, input.root.y);

                half3 color = lerp(_GrassColor.rgb, _HillColor.rgb, input.blade.y);
                color = lerp(dot(color, half3(0.2126, 0.7152, 0.0722)), color, _GroundSaturation);
                color *= lerp(_LowBrightness, _HighBrightness, saturate(input.blade.z / _HighHeight));
                color *= _GroundTint.rgb;
                color *= lerp(_RootBrightness, _TipBrightness, tip);
                // 바람결이 눈에 보이게 눕는 풀은 살짝 밝아진다
                color *= 1 + saturate(sway / max(_SwayStrength, 0.0001)) * tip * 0.08;

                output.positionWS = position;
                output.positionCS = TransformWorldToHClip(position);
                output.color = color;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                // 지형처럼 법선을 위로 고정해야 바닥과 밝기가 이어진다
                Light light = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half3 lighting = light.color * lerp(_ShadowFloor, 1, light.shadowAttenuation) + SampleSH(half3(0, 1, 0));
                lighting += GetLocalLights(input.positionWS, input.positionCS);

                half3 color = input.color * lighting;
                color = MixFog(color, input.fogFactor);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
