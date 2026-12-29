//닫힌 메시를 수면 위에서 잘라 병에 담긴 물처럼 보이게 한다. 수면은 월드 기준이라 병이 기울어도 수평을 유지한다
Shader "LSO/Bottle Liquid"
{
    Properties
    {
        _Color("Body Color", Color) = (0.20, 0.55, 0.75, 0.6)
        _SurfaceColor("Surface Color", Color) = (0.55, 0.85, 0.90, 0.75)
        _FoamColor("Edge Color", Color) = (0.90, 0.98, 1, 0.95)
        _Center("Center (Object Space)", Vector) = (0, 0, 0, 0)
        _Level("Level From Center", Float) = 0
        _EdgeWidth("Edge Width", Range(0, 0.1)) = 0.025

        [Header(Slosh)]
        //아래 세 값은 IntroBottle이 병의 움직임에 맞춰 넣는다
        _Slope("Slope", Vector) = (0, 0, 0, 0)
        _Agitation("Agitation", Float) = 0.3
        _Phase("Ripple Phase", Float) = 0
        _RippleHeight("Ripple Height", Range(0, 0.1)) = 0.02
        _RippleScale("Ripple Scale", Range(0, 30)) = 9
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-5" }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _Color;
            half4 _SurfaceColor;
            half4 _FoamColor;
            float4 _Center;
            float _Level;
            float _EdgeWidth;
            float4 _Slope;
            float _Agitation;
            float _Phase;
            float _RippleHeight;
            float _RippleScale;
        CBUFFER_END

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 offset : TEXCOORD0;
        };

        Varyings Vert(float4 positionOS : POSITION)
        {
            Varyings output;
            float3 positionWS = TransformObjectToWorld(positionOS.xyz);
            output.positionCS = TransformWorldToHClip(positionWS);
            output.offset = positionWS - TransformObjectToWorld(_Center.xyz);
            return output;
        }

        // 수면까지의 깊이. 음수면 수면 위라서 버린다
        float Depth(float3 offset)
        {
            float tilt = dot(offset.xz, _Slope.xy);
            float ripple = (sin(offset.x * _RippleScale + _Phase * 2) + sin(offset.x * _RippleScale * 0.57 - _Phase * 1.3)
                + sin(offset.z * _RippleScale * 1.6 - _Phase * 2.7)) / 3 * _RippleHeight * _Agitation;
            float depth = _Level + tilt + ripple - offset.y;
            clip(depth);
            return depth;
        }
        ENDHLSL

        // 잘린 틈으로 보이는 안쪽 면을 수면색으로 칠해 윗면처럼 보이게 한다
        Pass
        {
            Name "Surface"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Varyings input) : SV_Target
            {
                Depth(input.offset);
                return _SurfaceColor;
            }
            ENDHLSL
        }

        Pass
        {
            Name "Body"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            half4 Frag(Varyings input) : SV_Target
            {
                float depth = Depth(input.offset);
                return depth < _EdgeWidth ? _FoamColor : _Color;
            }
            ENDHLSL
        }
    }
}
