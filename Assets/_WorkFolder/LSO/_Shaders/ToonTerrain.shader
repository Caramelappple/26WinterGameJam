Shader "LSO/Toon Terrain"
{
    Properties
    {
        _LayerSharpness("Layer Sharpness", Range(1, 16)) = 6
        _LowBrightness("Low Brightness", Range(0.5, 1.5)) = 0.9
        _HighBrightness("High Brightness", Range(0.5, 1.5)) = 1.2
        _HighHeight("High Height", Range(0.1, 10)) = 2.5
        _GroundSaturation("Ground Saturation", Range(0, 1)) = 0.72
        _SlopeColor("Slope Color", Color) = (0.42, 0.48, 0.66, 1)
        _SlopeShade("Slope Shade", Range(0, 1)) = 0.35
        _SideShade("Side Shade", Range(0, 1)) = 0.5
        _SlopeStart("Slope Start", Range(0, 0.5)) = 0.12
        [HideInInspector] _Control("Control", 2D) = "red" {}
        [HideInInspector] _Splat0("Layer 0", 2D) = "grey" {}
        [HideInInspector] _Splat1("Layer 1", 2D) = "grey" {}
        [HideInInspector] _Splat2("Layer 2", 2D) = "grey" {}
        [HideInInspector] _Splat3("Layer 3", 2D) = "grey" {}

        // 아래는 MK Toon Simple과 똑같이 맞춰야 MK 인스펙터가 동작한다
        [Enum(MK.Toon.Surface)] _Surface ("", int) = 0
        _Blend ("", int) = 0
        [Toggle] _AlphaClipping ("", int) = 0
        [Enum(MK.Toon.RenderFace)] _RenderFace ("", int) = 2
        [MainColor] _AlbedoColor ("", Color) = (1,1,1,1)
        [Enum(UV0,0,UV7,7)] _DetailUVSet ("", int) = 0
        _AlphaCutoff ("", Range(0, 1)) = 0.5
        [MainTexture] _AlbedoMap ("", 2D) = "white" {}
        _AlbedoMapIntensity ("", Range(0, 1)) = 1.0
        [MKToonColorRGB] _SpecularColor ("", Color) = (1, 1, 1, 1)
        _SpecularMap ("", 2D) = "white" {}
        _Smoothness ("", Range(0, 1)) = 0.5
        _NormalMapIntensity ("", Float) = 1
        [Normal] _NormalMap ("", 2D) = "bump" {}
        _EmissionColor ("", Color) = (0, 0, 0, 1)
        _EmissionMap ("", 2D) = "black" {}
        [Enum(MK.Toon.Light)] _Light ("", int) = 1
        _DiffuseRamp ("", 2D) = "grey" {}
        _DiffuseSmoothness ("", Range (0.0, 1.0)) = 0.0
        _DiffuseThresholdOffset ("", Range (0.0, 1.0)) = 0.25
        _SpecularRamp("", 2D) = "grey" {}
        _SpecularSmoothness ("", Range (0.0, 1.0)) = 0.0
        _SpecularThresholdOffset ("", Range (0.0, 1.0)) = 0.25
        _RimRamp ("", 2D) = "grey" {}
        _RimSmoothness ("", Range (0.0, 1.0)) = 0.5
        _RimThresholdOffset ("", Range (0.0, 1.0)) = 0.25
        [MKToonLightBands] _LightBands ("", Range (2, 12)) = 4
        _LightBandsScale ("", Range (0.0, 1.0)) = 0.5
        _LightThreshold ("", Range (0.0, 1.0)) = 0.5
        _AdditionalLightsThreshold ("", Range (0.0, 1.0)) = 0.5
        _AdditionalLightsFalloff ("", Range (0.0, 1.0)) = 1.0
        _ThresholdMap ("", 2D) = "gray" {}
        _ThresholdMapScale ("", Float) = 1
        _GoochRampIntensity ("", Range (0.0, 1.0)) = 0.5
        _GoochRamp ("", 2D) = "white" {}
        _GoochBrightColor ("", Color) = (1, 1, 1, 1)
        _GoochDarkColor ("", Color) = (0, 0, 0, 1)
        _GoochDarkRemapMin ("", Range (0.0, 1.0)) = 0.0
        _GoochDarkRemapMax ("", Range (0.0, 1.0)) = 1.0
        [Toggle] _GoochDarkRemapFadeWithIndirect ("", int) = 0
        _Contrast ("", Float) = 1.0
        _Hue ("", Range(0.0, 1.0)) = 0.0
        [MKToonSaturation] _Saturation ("", Float) = 1.0
        [MKToonBrightness] _Brightness ("",  Float) = 1
        [Enum(MK.Toon.Iridescence)] _Iridescence ("", int) = 0
        _IridescenceRamp ("", 2D) = "white" {}
        _IridescenceSize ("", Range(0.0, 5.0)) = 1.0
        _IridescenceColor ("", Color) = (1, 1, 1, 0.5)
        _IridescenceSmoothness ("", Range (0.0, 1.0)) = 0.5
        _IridescenceThresholdOffset ("", Range (0.0, 1.0)) = 0.0
        [Enum(MK.Toon.Rim)] _Rim ("", int) = 0
        _RimSize ("", Range(0.0, 5.0)) = 1.0
        _RimColor ("", Color) = (1, 1, 1, 1)
        _RimBrightColor ("", Color) = (1, 1, 1, 1)
        _RimDarkColor ("", Color) = (0, 0, 0, 1)
        [Enum(MK.Toon.ColorGrading)] _ColorGrading ("", int) = 0
        [Toggle] _VertexAnimationStutter ("", int) = 0
        [Enum(MK.Toon.VertexAnimation)] _VertexAnimation ("", int) = 0
        _VertexAnimationIntensity ("", Range(0, 1)) = 0.05
        _VertexAnimationMap ("", 2D) = "white" {}
        _NoiseMap ("", 2D) = "white" {}
        [MKToonVector3Drawer] _VertexAnimationFrequency ("", Vector) = (2.5, 2.5, 2.5, 1)
        [Enum(MK.Toon.Dissolve)] _Dissolve ("", int) = 0
        _DissolveMapScale ("", Float) = 1
        _DissolveMap ("", 2D) = "white" {}
        _DissolveAmount ("", Range(0.0, 1.0)) = 0.5
        _DissolveBorderSize ("", Range(0.0, 1.0)) = 0.25
        _DissolveBorderRamp ("", 2D) = "white" {}
        [HDR] _DissolveBorderColor ("", Color) = (1, 1, 1, 1)
        [Enum(MK.Toon.Artistic)] _Artistic ("", int) = 0
        [Enum(MK.Toon.ArtisticProjection)] _ArtisticProjection ("", int) = 0
        _ArtisticFrequency ("", Range(1, 10)) = 1
        _DrawnMapScale ("", Float) = 1
        _DrawnMap ("", 2D) = "white" {}
        _DrawnClampMin ("", Range(0.0, 1.0)) = 0.0
        _DrawnClampMax ("", Range(0.0, 1.0)) = 1.0
        _HatchingMapScale ("", Float) = 1
        _HatchingBrightMap ("", 2D) = "white" {}
        _HatchingDarkMap ("", 2D) = "Black" {}
        _SketchMapScale ("", Float) = 1
        _SketchMap ("", 2D) = "black" {}
        _ArtisticShadowFilter ("", Range(0.0, 0.5)) = 0.0
        [HideInInspector] [Enum(MK.Toon.BlendFactor)] _BlendSrc ("", int) = 1
        [HideInInspector] [Enum(MK.Toon.BlendFactor)] _BlendDst ("", int) = 0
        [HideInInspector] [Enum(MK.Toon.BlendFactor)] _BlendSrcAlpha ("", int) = 1
        [HideInInspector] [Enum(MK.Toon.BlendFactor)] _BlendDstAlpha ("", int) = 0
        [Enum(MK.Toon.ZWrite)] _ZWrite ("", int) = 1.0
        [Enum(MK.Toon.ZTest)] _ZTest ("", int) = 4.0
        [Toggle] _WrappedLighting ("", int) = 1
        _IndirectFade ("", Range(0.0, 1.0)) = 1.0
        [Toggle] _ReceiveShadows("", Int) = 1
        [Enum(MK.Toon.SpecularSimple)] _Specular ("", int) = 0
        [MKToonSpecularIntensity] _SpecularIntensity ("", Float) = 1.0
        [Enum(MK.Toon.EnvironmentReflectionSimple)] _EnvironmentReflections ("", int) = 1
        [MKToonRenderPriority] _RenderPriority ("", Range(-50, 50)) = 0.0
        [Enum(MK.Toon.Stencil)] _Stencil ("", Int) = 1
        [MKToonStencilRef] _StencilRef ("", Range(0, 255)) = 0
        [MKToonStencilReadMask] _StencilReadMask ("", Range(0, 255)) = 255
        [MKToonStencilWriteMask] _StencilWriteMask ("", Range(0, 255)) = 255
        [Enum(MK.Toon.StencilComparison)] _StencilComp ("", Int) = 8
        [Enum(MK.Toon.StencilOperation)] _StencilPass ("", Int) = 0
        [Enum(MK.Toon.StencilOperation)] _StencilFail ("", Int) = 0
        [Enum(MK.Toon.StencilOperation)] _StencilZFail ("", Int) = 0
        [HideInInspector] _AddPrecomputedVelocity("_AddPrecomputedVelocity", Float) = 0.0
        [HideInInspector] _Initialized ("", int) = 0
        [HideInInspector] _OptionsTab ("", int) = 1
        [HideInInspector] _InputTab ("", int) = 1
        [HideInInspector] _StylizeTab ("", int) = 0
        [HideInInspector] _AdvancedTab ("", int) = 0
        [HideInInspector] [Toggle] _AlembicMotionVectors("_AlembicMotionVectors", Float) = 0.0
        [HideInInspector] _Cutoff ("", Range(0, 1)) = 0.5
        [HideInInspector] _MainTex ("", 2D) = "white" {}
        [HideInInspector] _Color ("", Color) = (1,1,1,1)
        [HideInInspector][NoScaleOffset]unity_Lightmaps("unity_Lightmaps", 2DArray) = "" {}
        [HideInInspector][NoScaleOffset]unity_LightmapsInd("unity_LightmapsInd", 2DArray) = "" {}
        [HideInInspector][NoScaleOffset]unity_ShadowMasks("unity_ShadowMasks", 2DArray) = "" {}
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry-100" "TerrainCompatible" = "True" }

        Pass
        {
            Name "ForwardBase"
            Tags { "LightMode" = "UniversalForwardOnly" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ForwardVert
            #pragma fragment GroundFrag

            #pragma shader_feature_local _ _MK_LIGHT_CEL _MK_LIGHT_BANDED _MK_LIGHT_RAMP
            #pragma shader_feature_local _ _MK_THRESHOLD_MAP
            #pragma shader_feature_local _ _MK_ARTISTIC_DRAWN _MK_ARTISTIC_HATCHING _MK_ARTISTIC_SKETCH
            #pragma shader_feature_local _ _MK_ARTISTIC_PROJECTION_SCREEN_SPACE
            #pragma shader_feature_local _ _MK_ENVIRONMENT_REFLECTIONS_AMBIENT
            #pragma shader_feature_local _ _MK_SPECULAR_ISOTROPIC
            #pragma shader_feature_local _ _MK_RIM_DEFAULT _MK_RIM_SPLIT
            #pragma shader_feature_local _ _MK_COLOR_GRADING_ALBEDO _MK_COLOR_GRADING_FINAL_OUTPUT
            #pragma shader_feature_local _ _MK_GOOCH_RAMP
            #pragma shader_feature _ _MK_RECEIVE_SHADOWS

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_LAYERS
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"

            #define MK_URP
            #define MK_SIMPLE
            #define MK_STANDARD
            #define MK_FORWARD_BASE_PASS
            #define _MK_ALBEDO_MAP
            #define _ENVIRONMENTREFLECTIONS_OFF
            #ifndef _MK_RECEIVE_SHADOWS
                #define _RECEIVE_SHADOWS_OFF
            #endif

            #include_with_pragmas "Assets/MK/MKToon/Shader/Lib/Core.hlsl"

            TEXTURE2D(_Control); SAMPLER(sampler_Control);
            TEXTURE2D(_Splat0); SAMPLER(sampler_Splat0);
            TEXTURE2D(_Splat1);
            TEXTURE2D(_Splat2);
            TEXTURE2D(_Splat3);

            CBUFFER_START(_Terrain)
                float4 _Control_TexelSize;
                float4 _Splat0_ST;
                float4 _Splat1_ST;
                float4 _Splat2_ST;
                float4 _Splat3_ST;
                float _LayerSharpness;
                float _LowBrightness;
                float _HighBrightness;
                float _HighHeight;
                float _GroundSaturation;
                half4 _SlopeColor;
                float _SlopeShade;
                float _SideShade;
                float _SlopeStart;
            CBUFFER_END

            static float groundHeight;
            static float3 groundNormal;

            // 비탈을 네 방향으로만 나눠 면마다 한 색으로 칠한다
            float GetSlopeShade()
            {
                float steep = smoothstep(_SlopeStart, _SlopeStart + 0.06, 1 - groundNormal.y);
                float2 side = abs(groundNormal.xz);
                float2 sun = normalize(_MainLightPosition.xz);
                float blend = side.x - side.y;
                float edge = max(fwidth(blend), 0.0001);
                float facing = lerp(sign(groundNormal.z) * sun.y, sign(groundNormal.x) * sun.x, smoothstep(-edge, edge, blend));
                return saturate(steep * (_SlopeShade + _SideShade * (0.5 - facing * 0.5)));
            }

            half4 SampleLayers(float2 uv)
            {
                float2 controlUV = (uv * (_Control_TexelSize.zw - 1) + 0.5) * _Control_TexelSize.xy;
                half4 weight = SAMPLE_TEXTURE2D(_Control, sampler_Control, controlUV);
                weight = pow(max(weight, 0.0001), _LayerSharpness);
                weight /= dot(weight, 1);

                half3 color = SAMPLE_TEXTURE2D(_Splat0, sampler_Splat0, TRANSFORM_TEX(uv, _Splat0)).rgb * weight.r;
                color += SAMPLE_TEXTURE2D(_Splat1, sampler_Splat0, TRANSFORM_TEX(uv, _Splat1)).rgb * weight.g;
                color += SAMPLE_TEXTURE2D(_Splat2, sampler_Splat0, TRANSFORM_TEX(uv, _Splat2)).rgb * weight.b;
                color += SAMPLE_TEXTURE2D(_Splat3, sampler_Splat0, TRANSFORM_TEX(uv, _Splat3)).rgb * weight.a;
                color = lerp(dot(color, half3(0.2126, 0.7152, 0.0722)), color, _GroundSaturation);
                color *= lerp(_LowBrightness, _HighBrightness, saturate(groundHeight / _HighHeight));
                color *= lerp(1, _SlopeColor.rgb, GetSlopeShade() * (1 - weight.r));
                return half4(color, 1);
            }

            // MK가 알베도 맵을 읽는 자리에서 지형 레이어를 대신 읽는다
            #undef SAMPLE_SAMPLER2D_FLIPBOOK
            #define SAMPLE_SAMPLER2D_FLIPBOOK(map, uv, blendUV) SampleLayers(uv)

            #include "Assets/MK/MKToon/Shader/Lib/Forward/ProgramForward.hlsl"

            MKFragmentOutput GroundFrag(VertexOutputLight light, VertexOutputForward input)
            {
                groundHeight = input.positionWorld.y;
                groundNormal = normalize(input.normalWorld.xyz);
                input.normalWorld.xyz = float3(0, 1, 0);
                return ForwardFrag(light, input);
            }
            ENDHLSL
        }

        UsePass "MK/Toon/URP/Standard/Simple/DEPTHONLY"
        UsePass "MK/Toon/URP/Standard/Simple/DEPTHNORMALSONLY"
    }

    Dependency "BaseMapShader" = "Hidden/Universal Render Pipeline/Terrain/Lit (Base Pass)"
    Dependency "BaseMapGenShader" = "Hidden/Universal Render Pipeline/Terrain/Lit (Basemap Gen)"
    CustomEditor "MK.Toon.Editor.URP.StandardSimpleEditor"
}
