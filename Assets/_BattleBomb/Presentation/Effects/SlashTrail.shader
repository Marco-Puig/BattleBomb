Shader "BattleBomb/SlashTrail"
{
    Properties
    {
        [MainTexture] _BaseMap("Slash strip", 2D) = "white" {}
        _MaskMap("Mask", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1, 1, 1, 1)
        _MaskTiling("Mask tiles per strip tile", Float) = 1
        _MaskPan("Mask pan toward the blade, tiles per second", Float) = 2.5
        _CentreFlow("How far the mask narrows to the centre at the tail", Float) = 0.6
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }

        Pass
        {
            Name "SlashTrail"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float4 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_MaskMap);
            SAMPLER(sampler_MaskMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _MaskMap_ST;
                half4 _BaseColor;
                float _MaskTiling;
                float _MaskPan;
                float _CentreFlow;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = IN.uv;
                OUT.color = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 strip = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv.xy * _BaseMap_ST.xy + _BaseMap_ST.zw);
                float across = 0.5 + (IN.uv.y - 0.5) * (1.0 + _CentreFlow * (1.0 - IN.uv.z));
                float along = IN.uv.x * _MaskTiling - _Time.y * _MaskPan;
                half mask = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, float2(along, saturate(across))).r;
                half4 color = strip * _BaseColor * IN.color;
                color.a *= mask;
                return color;
            }
            ENDHLSL
        }
    }
}
