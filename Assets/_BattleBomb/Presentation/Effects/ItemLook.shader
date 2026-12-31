// An item's drawing as its quality leaves it, on the ground and in the sack. _Quality is -1 at the bottom of the ladder, 0 for one
// that is as drawn and 1 at the top. The second pass lays it on a texture, for a weapon in a hand.
Shader "BattleBomb/ItemLook"
{
    Properties
    {
        [MainTexture] _MainTex("Drawing", 2D) = "white" {}
        _Quality("Quality", Range(-1, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        ZWrite Off
        Cull Off

        HLSLINCLUDE
        #include "UnityCG.cginc"

        struct Attributes
        {
            float4 positionOS : POSITION;
            fixed4 color : COLOR;
            float2 uv : TEXCOORD0;
        };

        struct Varyings
        {
            float4 positionHCS : SV_POSITION;
            fixed4 color : COLOR;
            float2 uv : TEXCOORD0;
        };

        sampler2D _MainTex;
        float _Quality;

        Varyings vert(Attributes IN)
        {
            Varyings OUT;
            OUT.positionHCS = UnityObjectToClipPos(IN.positionOS);
            OUT.color = IN.color;
            OUT.uv = IN.uv;
            return OUT;
        }

        float Hash(float2 p)
        {
            return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
        }

        float Noise(float2 p)
        {
            float2 cell = floor(p);
            float2 t = frac(p);
            t = t * t * (3.0 - 2.0 * t);
            return lerp(lerp(Hash(cell), Hash(cell + float2(1, 0)), t.x), lerp(Hash(cell + float2(0, 1)), Hash(cell + 1.0), t.x), t.y);
        }

        fixed4 Look(float2 uv)
        {
            fixed4 color = tex2D(_MainTex, uv);
            float worn = saturate(-_Quality);
            float fine = saturate(_Quality);
            float grey = dot(color.rgb, float3(0.2126, 0.7152, 0.0722));

            // Stains spread over it, and what they leave is dull and dark.
            float grain = 0.6 * Noise(uv * 8.0) + 0.4 * Noise(uv * 21.0);
            float stain = smoothstep(0.0, 0.1, grain - 1.0 + 0.62 * worn);
            color.rgb = lerp(color.rgb, grey.xxx, 0.6 * worn) * (1.0 - 0.45 * worn);
            color.rgb = lerp(color.rgb, float3(0.16, 0.07, 0.03) * (0.35 + 1.6 * grey), 0.8 * stain);

            color.rgb = max(0.0, lerp(grey.xxx, color.rgb, 1.0 + 0.9 * fine)) * (1.0 + 0.4 * fine);
            return color;
        }
        ENDHLSL

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            fixed4 frag(Varyings IN) : SV_Target
            {
                fixed4 color = Look(IN.uv);
                float best = saturate(1.6 * _Quality - 0.5);
                float across = IN.uv.x + 0.5 * IN.uv.y - 3.5 * frac(_Time.y * 0.35 + 0.13 * unity_ObjectToWorld._m03) + 0.3;
                color.rgb += best * 0.65 * smoothstep(0.13, 0.05, abs(across));
                return color * IN.color;
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "Laid" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            fixed4 frag(Varyings IN) : SV_Target
            {
                return Look(IN.uv);
            }
            ENDHLSL
        }
    }
}
