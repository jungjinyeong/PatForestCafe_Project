// 프롤로그 밤거리의 불빛. PrologueLights가 넘긴 빛 웅덩이 안팎을 다른 색으로 그린다.
//   따뜻한 그림: 웅덩이 안에서만 보인다(_DarkTint의 알파 0).
//   캐릭터:      웅덩이 밖은 밤 색, 안은 불빛 색.
//   빛번짐:      웅덩이 모양의 빛을 화면에 더한다(_Additive 1).
// 웅덩이는 네 단계로 밝아지고, 도트에 맞춘 격자무늬로 경계를 흩는다.
Shader "World/PrologueLight"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Sprite Texture", 2D) = "white" {}
        _DarkTint ("Outside Light", Color) = (1, 1, 1, 0)
        _LitTint ("Inside Light", Color) = (1, 1, 1, 1)
        _Additive ("Additive", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }

        Blend One OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"

            #pragma vertex LightVertex
            #pragma fragment LightFragment

            #define PIXELS_PER_UNIT 32.0
            // PrologueLights.MAX_COUNT와 같다.
            #define MAX_LIGHTS 32

            struct Attributes
            {
                COMMON_2D_INPUTS
                half4 color : COLOR;
                UNITY_SKINNED_VERTEX_INPUTS
            };

            struct Varyings
            {
                COMMON_2D_OUTPUTS
                half4 color : COLOR;
                float2 worldPosition : TEXCOORD4;
            };

            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/2DCommon.hlsl"

            #pragma multi_compile_instancing
            #pragma multi_compile _ SKINNED_SPRITE

            CBUFFER_START(UnityPerMaterial)
                half4 _DarkTint;
                half4 _LitTint;
                half _Additive;
            CBUFFER_END

            // xy = 가운데(월드), z = 반지름(월드), w = 세기.
            float4 _PrologueLights[MAX_LIGHTS];
            int _PrologueLightCount;

            Varyings LightVertex(Attributes input)
            {
                UNITY_SKINNED_VERTEX_COMPUTE(input);
                SetUpSpriteInstanceProperties();
                input.positionOS = UnityFlipSprite(input.positionOS, unity_SpriteProps.xy);

                Varyings o = CommonUnlitVertex(input);
                o.color = input.color * unity_SpriteColor;
                o.worldPosition = TransformObjectToWorld(input.positionOS).xy;
                return o;
            }

            half GetLight(float2 worldPosition)
            {
                float2 pixel = floor(worldPosition * PIXELS_PER_UNIT);
                float checker = fmod(abs(pixel.x + pixel.y), 2.0) - 0.5;
                float2 center = (pixel + 0.5) / PIXELS_PER_UNIT;

                half light = 0;
                for (int i = 0; i < _PrologueLightCount; i++)
                {
                    float4 pool = _PrologueLights[i];
                    float q = distance(center, pool.xy) / pool.z + checker * 0.035;
                    half level = q < 0.42 ? 0.92 : q < 0.62 ? 0.67 : q < 0.8 ? 0.41 : q < 0.97 ? 0.18 : 0;
                    light += level * pool.w * (1 - light);
                }
                return light;
            }

            half4 LightFragment(Varyings input) : SV_Target
            {
                half4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv) * input.color;
                color *= lerp(_DarkTint, _LitTint, GetLight(input.worldPosition));
                return half4(color.rgb * color.a, color.a * (1 - _Additive));
            }
            ENDHLSL
        }
    }
}
