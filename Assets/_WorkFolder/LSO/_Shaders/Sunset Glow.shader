// 해가 뜨고 질 때만 수면 위에 겹쳐 그리는 노을 반사
Shader "LSO/Sunset Glow"
{
    Properties
    {
        [Header(Color)]
        _NearColor("Near Color", Color) = (1, 0.42, 0.14, 1)
        _FarColor("Far Color", Color) = (0.85, 0.25, 0.5, 1)
        _SparkleColor("Sparkle Color", Color) = (1, 0.82, 0.48, 1)
        _WashStrength("Wash Strength", Range(0, 1)) = 0.22

        [Header(Road)]
        _RoadCenter("Road Center (Screen X)", Range(0, 1)) = 0.3
        _RoadWidth("Road Width", Range(0.02, 0.6)) = 0.14
        _RoadStrength("Road Strength", Range(0, 3)) = 0.75

        [Header(Sparkle)]
        _SparkleScale("Sparkle Scale", Range(0.5, 6)) = 2
        _SparkleStrength("Sparkle Strength", Range(0, 8)) = 3
        _SparkleSpeed("Sparkle Speed", Range(0.1, 5)) = 1.6
    }

    SubShader
    {
        // 물(Transparent-10) 바로 다음에 그려야 구름과 표시선을 덮지 않는다
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-9" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Noise.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _NearColor;
                half4 _FarColor;
                half4 _SparkleColor;
                float _WashStrength;
                float _RoadCenter;
                float _RoadWidth;
                float _RoadStrength;
                float _SparkleScale;
                float _SparkleStrength;
                float _SparkleSpeed;
            CBUFFER_END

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

            // 낮과 밤이 반쯤 섞였을 때 가장 짙다. 잠깐 스치지 않게 곡선을 넓힌다
            float Dusk()
            {
                return pow(saturate(sin(_Darkness * PI)), 0.6);
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                // 한낮과 한밤에는 면을 접어 아예 그리지 않는다
                if (Dusk() < 0.001)
                    output.positionCS = 0;
                return output;
            }

            // 칸마다 하나씩 제 박자로 번쩍이는 십자 별빛
            float Sparkle(float2 position, float density)
            {
                float2 cell = floor(position);
                float2 center = float2(Hash(cell + 3.1), Hash(cell + 7.7)) * 0.5 + 0.25;
                float2 d = abs(frac(position) - center);

                float blink = pow(saturate(sin(_Time.y * _SparkleSpeed * (0.7 + Hash(cell + 11)) + Hash(cell) * TWO_PI)), 6);
                float core = saturate(1 - length(d) / 0.11);
                float rays = saturate(1 - d.x / 0.24) * saturate(1 - d.y / 0.035)
                           + saturate(1 - d.y / 0.2) * saturate(1 - d.x / 0.035);
                float star = core * core + rays * 0.7;

                // 픽셀보다 잘아지면 지워 지글거림을 막는다
                float fade = saturate(1.5 - length(fwidth(position)) * 4);
                return star * blink * step(Hash(cell + 23), density) * fade;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float dusk = Dusk();
                float2 uv = GetNormalizedScreenSpaceUV(input.positionCS);
                float2 position = input.positionWS.xz;

                float rawDepth = SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                    rawDepth = lerp(UNITY_NEAR_CLIP_VALUE, 1, rawDepth);
                #endif
                // 얕은 해안은 옅게 해서 모래와 거품이 묻히지 않게 한다
                float depth = input.positionWS.y - ComputeWorldSpacePosition(uv, rawDepth, UNITY_MATRIX_I_VP).y;
                float shore = saturate(depth * 3);

                // 화면 위쪽(먼 바다)은 분홍, 아래쪽은 주황
                // 직교 카메라라 뷰 공간 높이가 곧 화면 높이다
                float height = TransformWorldToView(input.positionWS).y * abs(UNITY_MATRIX_P._m11) * 0.5 + 0.5;
                half3 tint = lerp(_NearColor.rgb, _FarColor.rgb, smoothstep(0.15, 0.95, height));

                float drift = Noise(position * 0.18 + _Time.y * 0.08);
                half3 color = tint * (_WashStrength * (0.5 + drift));

                // 해가 물에 길게 비친 빛길. 가장자리는 물결에 흔들린다
                float wobble = (Noise(float2(uv.y * 28, _Time.y * 0.9)) - 0.5) * 0.09;
                float side = (uv.x - _RoadCenter + wobble) / _RoadWidth;
                float road = exp(-side * side);
                float ripple = Noise(position * float2(1.1, 3.4) + float2(_Time.y * 0.5, -_Time.y * 0.9))
                             * Noise(position * float2(2.3, 5.2) - float2(_Time.y * 0.3, _Time.y * 0.6));
                float streak = smoothstep(0.22, 0.55, ripple);
                color += _NearColor.rgb * (road * (0.18 + streak * 1.6) * _RoadStrength);

                float sparkle = Sparkle(position * _SparkleScale, 0.15 + road * 0.3)
                              + Sparkle(position * _SparkleScale * 1.9 + 17.3, road * 0.4) * 0.7;
                color += _SparkleColor.rgb * (sparkle * _SparkleStrength);

                color *= dusk * shore;

                // 더하는 패스라 안개색을 섞지 않고 빛만 줄인다
                #if defined(FOG_LINEAR_KEYWORD_DECLARED)
                if (FOG_LINEAR)
                {
                    float viewDepth = -TransformWorldToView(input.positionWS).z;
                    color *= ComputeFogFactorZ0ToFar(viewDepth);
                }
                #endif

                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
