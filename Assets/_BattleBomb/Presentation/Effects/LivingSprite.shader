Shader "BattleBomb/LivingSprite"
{
    Properties
    {
        [MainTexture] _BaseMap("Drawing, its frames side by side", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1, 1, 1, 1)
        _Frames("Frames across the drawing", Float) = 1
        _FrameRate("Frames per second, slowest and fastest", Vector) = (0, 0, 0, 0)
        _Flip("Mirrored at random each frame (0 or 1)", Float) = 0
        _Sway("Sway: width, sways per second", Vector) = (0, 0, 0, 0)
        _Jitter("Scale jitter: amount, cycles per second", Vector) = (0, 0, 0, 0)
        _Shake("Shake: width, shakes per second, still by this share of its life", Vector) = (0, 0, 0, 0)
        _Tumble("Tumble: turns per second", Float) = 0
        _Reveal("Drawn from the middle out by this share of its life (0: drawn whole)", Float) = 0
        [NoScaleOffset] _Mark("A floor mark: red its three greys, green how solid. The drawing is then its colours, a grey across, its age up", 2D) = "black" {}
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" "PreviewType" = "Plane" }

        Pass
        {
            Name "LivingSprite"
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _FLOOR_MARK
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                half4 color : COLOR;
                float4 uvCentre : TEXCOORD0;
                float4 centreRandomAge : TEXCOORD1; // and one over its life in seconds
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                half4 color : COLOR;
                float4 uv : TEXCOORD0;
                float2 revealAge : TEXCOORD1;
                float3 positionWS : TEXCOORD2;
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_Mark);
            SAMPLER(sampler_Mark);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float _Frames;
                float4 _FrameRate;
                float _Flip;
                float4 _Sway;
                float4 _Jitter;
                float4 _Shake;
                float _Tumble;
                float _Reveal;
            CBUFFER_END

            float Hash(float n)
            {
                return frac(sin(n * 12.9898) * 43758.5453);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float2 uv = IN.uvCentre.xy;
                float3 centre = float3(IN.uvCentre.zw, IN.centreRandomAge.x);
                float seed = IN.centreRandomAge.y;
                float age = IN.centreRandomAge.z;
                float t = age / max(IN.centreRandomAge.w, 0.0001); // its own clock, so a paused piece holds still
                float3 right = normalize(TransformWorldToObjectDir(UNITY_MATRIX_V[0].xyz));
                float3 up = normalize(TransformWorldToObjectDir(UNITY_MATRIX_V[1].xyz));

                float3 d = IN.positionOS.xyz - centre;
                float across = dot(d, right);
                float tall = dot(d, up);
                float wobble = 0.6 * sin(TWO_PI * (_Jitter.y * t + seed * 7.0))
                    + 0.4 * sin(TWO_PI * (_Jitter.y * 1.7 * t + seed * 3.0));
                float stretch = _Jitter.x * wobble;
                float slim = -0.5 * stretch;
                if (_Tumble != 0.0)
                {
                    slim = (1.0 + slim) * cos(TWO_PI * (_Tumble * t + seed)) - 1.0;
                }

                d += right * across * slim + up * uv.y * stretch * 2.0 * abs(tall);

                float sway = _Sway.x * sin(TWO_PI * (seed - _Sway.y * t));
                float shake = _Shake.x * saturate(1.0 - age / max(_Shake.z, 0.0001))
                    * sin(TWO_PI * (_Shake.y * t + seed * 5.0));
                float3 positionOS = centre + d + right * (sway + shake);

                float frames = max(_Frames, 1.0);
                float rate = lerp(_FrameRate.x, _FrameRate.y, Hash(seed * 91.0 + 3.0));
                float tick = floor(t * rate + seed * 31.0);
                float frame = fmod(tick, frames);
                float mirrored = _Flip * step(0.5, Hash(fmod(tick, 251.0) + seed * 17.0));
                float u = lerp(uv.x, 1.0 - uv.x, mirrored);

                OUT.positionWS = TransformObjectToWorld(positionOS);
                OUT.positionHCS = TransformWorldToHClip(OUT.positionWS);
                OUT.uv.xy = float2((frame + u) / frames, uv.y) * _BaseMap_ST.xy + _BaseMap_ST.zw;
                OUT.uv.zw = uv;
                OUT.revealAge = float2(_Reveal > 0.0 ? saturate(age / _Reveal) : 2.0, age);
                OUT.color = IN.color;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                #if defined(_FLOOR_MARK)
                    // Drawn out from the caster's end, and as dark in a shadow as the lit floor around it.
                    half2 mark = SAMPLE_TEXTURE2D(_Mark, sampler_Mark, IN.uv.zw).rg;
                    half4 color = SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, float2((2.0 * mark.r + 0.5) / 3.0, IN.revealAge.y), 0);
                    color.a *= mark.g;
                    Light sun = GetMainLight(TransformWorldToShadowCoord(IN.positionWS));
                    half3 sunlit = sun.color * saturate(sun.direction.y);
                    half3 ambient = SampleSH(half3(0, 1, 0));
                    color.rgb *= (ambient + sunlit * sun.shadowAttenuation) / max(ambient + sunlit, 0.0001);
                    float drawnAt = IN.uv.z;
                #else
                    half4 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv.xy) * _BaseColor * IN.color;
                    float drawnAt = length(IN.uv.zw - 0.5) * 1.4142;
                #endif
                color.a *= saturate((IN.revealAge.x * 1.1 - drawnAt) * 10.0);
                return color;
            }
            ENDHLSL
        }
    }
}
