Shader "LSO/Water"
{
    Properties
    {
        [Header(Color)]
        _DeepColor("Deep Color", Color) = (0.24, 0.55, 0.62, 1)
        _ShallowColor("Shallow Color", Color) = (0.40, 0.75, 0.74, 1)
        _AbyssColor("Abyss Color", Color) = (0.17, 0.42, 0.55, 1)
        _SkyColor("Sky Reflection Color", Color) = (0.66, 0.85, 0.95, 1)
        _LineColor("Foam Color", Color) = (0.80, 0.95, 0.90, 1)
        _ShallowDepth("Shallow Depth", Range(0.05, 2)) = 0.45
        _PatchStrength("Patch Strength", Range(0, 1)) = 0.55

        [Header(Surface)]
        _WaveStrength("Wave Strength", Range(0, 2)) = 1
        _WaveShade("Wave Shade", Range(0, 2)) = 0.7
        _ReflectStrength("Reflect Strength", Range(0, 8)) = 4
        _GlintStrength("Glint Strength", Range(0, 3)) = 1.2
        _GlintSharpness("Glint Sharpness", Range(50, 2000)) = 1100

        [Header(Underwater)]
        _Absorption("Absorption", Range(0.2, 6)) = 2.4
        _Refraction("Refraction", Range(0, 0.5)) = 0.12
        _CausticStrength("Caustic Strength", Range(0, 1)) = 0.3

        [Header(Foam)]
        _LineDepth("Foam Depth", Range(0, 0.3)) = 0.06
        _LineGlow("Foam Glow", Range(0, 4)) = 1.2
        _LineWave("Foam Wave", Range(0, 1)) = 0.7
        _SurfDepth("Surf Depth", Range(0.05, 1)) = 0.35

        [Header(Fog)]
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
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP

            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "Noise.hlsl"
            #include "LocalLights.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _DeepColor;
                half4 _ShallowColor;
                half4 _AbyssColor;
                half4 _SkyColor;
                half4 _LineColor;
                float _ShallowDepth;
                float _PatchStrength;
                float _WaveStrength;
                float _WaveShade;
                float _ReflectStrength;
                float _GlintStrength;
                float _GlintSharpness;
                float _Absorption;
                float _Refraction;
                float _CausticStrength;
                float _LineDepth;
                float _LineGlow;
                float _LineWave;
                float _SurfDepth;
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

            // 방향과 크기가 다른 물결 한 겹의 기울기
            // 격자 무늬가 안 보이게 돌려서 읽고, 픽셀보다 잘아지면 지운다
            float2 WaveLayer(float2 position, float angle, float scale, float speed, float height)
            {
                float s, c;
                sincos(angle, s, c);
                float2 p = float2(c * position.x + s * position.y, c * position.y - s * position.x) * scale;
                float fade = saturate(1.5 - length(fwidth(p)) * 3);
                p.x += _Time.y * speed;

                float2 slope = NoiseGradient(p) * height * fade;
                return float2(c * slope.x - s * slope.y, s * slope.x + c * slope.y);
            }

            float3 WaveNormal(float2 position)
            {
                float2 slope = WaveLayer(position, 0.4, 0.45, 0.22, 0.13)
                             + WaveLayer(position, 2.1, 1.05, 0.38, 0.09)
                             + WaveLayer(position, 4.0, 2.3, 0.6, 0.055)
                             + WaveLayer(position, 5.3, 4.9, 0.9, 0.03);
                slope *= _WaveStrength;
                return normalize(float3(-slope.x, 1, -slope.y));
            }

            float3 GroundPosition(float2 uv)
            {
                float rawDepth = SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                    rawDepth = lerp(UNITY_NEAR_CLIP_VALUE, 1, rawDepth);
                #endif

                // 월드 좌표로 되돌려 재면 Orthographic 카메라에서도 거리가 맞는다
                return ComputeWorldSpacePosition(uv, rawDepth, UNITY_MATRIX_I_VP);
            }

            // 바닥에 비치는 일렁이는 빛 그물
            float Caustic(float2 position)
            {
                float a = Noise(position * 3.1 + _Time.y * float2(0.35, 0.2));
                float b = Noise(position * 3.7 - _Time.y * float2(0.15, 0.4) + 17);
                return pow(saturate(1 - abs(a - b) * 3), 4);
            }

            float Foam(float2 position, float depth)
            {
                float wave = Noise(position * 2.2 + _Time.y * 0.25) * 0.7 + Noise(position * 6 - _Time.y * 0.2) * 0.3;
                float edge = _LineDepth * lerp(1, wave * 2, _LineWave);
                // 바닥이 끊기는 곳에서 깊이 차가 튀어 거품 선이 생기지 않게 상한을 둔다
                float soft = clamp(fwidth(depth), 0.008, 0.03);
                float shore = 1 - smoothstep(edge - soft, edge + soft, depth);

                // 해안으로 밀려오며 부서지는 거품 띠
                float phase = frac(depth / _SurfDepth * 2 + _Time.y * 0.22 + Noise(position * 0.6) * 1.5);
                float band = smoothstep(0, 0.08, phase) * (1 - smoothstep(0.08, 0.4, phase));
                float bubbles = smoothstep(0.35, 0.65, Noise(position * 9 + _Time.y * 0.5) * 0.5 + wave * 0.5);
                float surf = band * bubbles * (1 - smoothstep(_SurfDepth * 0.4, _SurfDepth, depth));

                return saturate(max(shore, surf * 0.85));
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(input.positionCS);
                float depth = max(0, input.positionWS.y - GroundPosition(uv).y);
                float2 position = input.positionWS.xz;
                float3 normal = WaveNormal(position);

                // 물결 기울기만큼 비껴서 바닥을 읽는다. 물 위의 것이 잡히면 원래 자리를 쓴다
                float3 bentWS = input.positionWS;
                bentWS.xz += normal.xz * _Refraction * saturate(depth * 3);
                float2 bentUV = ComputeNormalizedDeviceCoordinates(bentWS, UNITY_MATRIX_VP);
                float3 bentGround = GroundPosition(bentUV);
                if (bentGround.y > input.positionWS.y)
                {
                    bentUV = uv;
                    bentGround = GroundPosition(uv);
                }
                float bentDepth = max(0, input.positionWS.y - bentGround.y);

                Light light = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half3 lighting = light.color * (saturate(light.direction.y) * light.shadowAttenuation) + SampleSH(half3(0, 1, 0));
                lighting += GetLocalLights(input.positionWS, input.positionCS);

                half3 body = lerp(_ShallowColor.rgb, _DeepColor.rgb, smoothstep(0, _ShallowDepth * 2, bentDepth));

                //넓은 색 얼룩
                float patch = Noise(position * 0.09 + _Time.y * 0.02) * 0.65 + Noise(position * 0.23 - _Time.y * 0.03 + 61) * 0.35;
                float offshore = smoothstep(_ShallowDepth, _ShallowDepth * 3, depth);
                body = lerp(body, _AbyssColor.rgb, smoothstep(0.35, 0.75, patch) * offshore * _PatchStrength);

                // 빛을 받는 물결 면은 밝게, 등진 면은 어둡게
                float2 sun = SafeNormalize(float3(light.direction.x, 0, light.direction.z)).xz;
                body *= 1 + dot(normal.xz, sun) * _WaveShade;
                body *= lighting;

                // 붉은 빛부터 먼저 흡수된다. 깊은 곳은 바닥이 끝나는 경계가 안 비치게 완전히 가린다
                half3 transmit = exp(-bentDepth * _Absorption * float3(2.6, 1.1, 0.9));
                transmit *= 1 - smoothstep(0.6, 1.2, bentDepth);

                half3 bed = SampleSceneColor(bentUV);
                float shallow = 1 - smoothstep(0.1, 0.7, bentDepth);
                bed += bed * light.color * (Caustic(bentGround.xz) * shallow * light.shadowAttenuation * _CausticStrength * 2);

                half3 color = lerp(body, bed, transmit);

                float3 view = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float fresnel = 0.02 + 0.98 * pow(1 - saturate(dot(normal, view)), 5);
                color = lerp(color, _SkyColor.rgb * lighting, saturate(fresnel * _ReflectStrength) * saturate(depth * 8));

                // 실제 태양 각도로는 카메라 방향에 따라 반짝임이 사라져서 거의 위에서 비추는 것으로 친다
                float3 glintDirection = normalize(float3(sun.x * 0.22, 1, sun.y * 0.22));
                float sparkle = smoothstep(0.35, 0.75, Noise(position * 1.6 - _Time.y * 0.6));
                // 반짝임이 큰 흰 덩어리로 뭉치지 않게 잘게 쪼갠다. 멀어지면 평균 밝기로 바꿔 지글거림을 막는다
                float2 grainUV = position * 9 + _Time.y * float2(1.3, -0.9);
                float grain = lerp(0.2, smoothstep(0.55, 0.75, Noise(grainUV)), saturate(1.5 - length(fwidth(grainUV)) * 2));
                float glint = pow(saturate(dot(normal, glintDirection)), _GlintSharpness) * sparkle * grain;
                color += light.color * (glint * _GlintStrength * light.shadowAttenuation * saturate(depth * 4));

                color = lerp(color, _LineColor.rgb * _LineGlow * lighting, Foam(position, depth));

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
