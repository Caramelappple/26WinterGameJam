Shader "LSO/Build Grid"
{
    Properties
    {
        [NoScaleOffset] _CellMap("Cell Map", 2D) = "black" {}
        [HideInInspector] _Area("Area", Vector) = (0, 0, 0, 0)
        [HideInInspector] _Hover("Hover", Vector) = (0, 0, 0, 0)
        _LineWidth("Line Width", Range(0.01, 0.2)) = 0.04
        _LineAlpha("Line Alpha", Range(0, 1)) = 0.55
        _FillAlpha("Fill Alpha", Range(0, 1)) = 0.18
        _HoverAlpha("Hover Alpha", Range(0, 1)) = 0.6
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Front
            ZTest Always
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_CellMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _Area;
                float4 _Hover;
                float _LineWidth;
                float _LineAlpha;
                float _FillAlpha;
                float _HoverAlpha;
            CBUFFER_END

            float4 Vert(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }

            half4 Frag(float4 positionCS : SV_POSITION) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(positionCS);
                float rawDepth = SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                    rawDepth = lerp(UNITY_NEAR_CLIP_VALUE, 1, rawDepth);
                #endif

                float2 ground = ComputeWorldSpacePosition(uv, rawDepth, UNITY_MATRIX_I_VP).xz;
                float2 cell = floor(ground);
                float2 pixel = cell - _Area.xy;
                if (any(pixel < 0) || any(pixel >= _Area.zw)) discard;

                half4 color = LOAD_TEXTURE2D(_CellMap, int2(pixel));
                if (color.a <= 0) discard;

                float2 edge = 0.5 - abs(frac(ground) - 0.5);
                float isLine = step(min(edge.x, edge.y), _LineWidth * 0.5);
                float isValid = step(0.75, color.a);
                float isHover = _Hover.z * all(cell == _Hover.xy);

                float fill = max(_FillAlpha * isValid, _HoverAlpha * isHover);
                float border = _LineAlpha * lerp(0.35, 1, isValid);
                return half4(color.rgb, max(fill, border * isLine));
            }
            ENDHLSL
        }
    }
}
