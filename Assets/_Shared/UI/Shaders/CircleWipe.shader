Shader "UI/CircleWipe"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _Softness ("Softness", Range(0.001, 0.1)) = 0.005
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float4 color : COLOR;
                float4 screen : TEXCOORD0;
            };

            float _Softness;

            v2f vert(appdata input)
            {
                v2f output;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.color = input.color;
                output.screen = ComputeScreenPos(output.vertex);
                return output;
            }

            fixed4 frag(v2f input) : SV_Target
            {
                float aspect = _ScreenParams.x / _ScreenParams.y;
                float2 offset = input.screen.xy / input.screen.w - 0.5;
                offset.x *= aspect;

                float corner = length(float2(aspect, 1.0)) * 0.5;
                float radius = (1.0 - input.color.a) * (corner + _Softness);
                float cover = smoothstep(radius - _Softness, radius, length(offset));

                return fixed4(input.color.rgb, cover);
            }
            ENDCG
        }
    }
}
