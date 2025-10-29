Shader "Queen/HeadDissolve"
{
    Properties
    {
        [Header(Base)]
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _BaseMap ("Base Map (Optional)", 2D) = "white" {}

        [Header(Dissolve Effect)]
        [Range(0,1)] _DissolveAmount ("Dissolve Amount", Range(0,1)) = 0
        _DissolveDirection ("Dissolve Direction", Vector) = (0,1,0,0)
        _DissolveSpread ("Dissolve Spread", Range(0.01,2)) = 0.5

        [Header(Edge Effect)]
        _EdgeColor ("Edge Color", Color) = (0,1,1,1)
        [Range(0,0.5)] _EdgeWidth ("Edge Width", Range(0,0.5)) = 0.1
        [Range(0,10)] _EdgeEmission ("Edge Emission", Range(0,10)) = 2

        [Header(Surface Properties)]
        [Range(0,1)] _Smoothness ("Smoothness", Range(0,1)) = 0.5
        [Range(0,1)] _Metallic ("Metallic", Range(0,1)) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        LOD 300

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float fogFactor : TEXCOORD3;
                float dissolveValue : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _BaseMap_ST;
                float _DissolveAmount;
                float4 _DissolveDirection;
                float _DissolveSpread;
                float4 _EdgeColor;
                float _EdgeWidth;
                float _EdgeEmission;
                float _Smoothness;
                float _Metallic;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInput = GetVertexNormalInputs(input.normalOS);

                output.positionCS = vertexInput.positionCS;
                output.positionWS = vertexInput.positionWS;
                output.normalWS = normalInput.normalWS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fogFactor = ComputeFogFactor(vertexInput.positionCS.z);

                // Вычисляем значение растворения
                float3 dissolveDir = normalize(_DissolveDirection.xyz);
                output.dissolveValue = dot(input.positionOS.xyz, dissolveDir);

                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                // Базовый цвет
                half4 baseMap = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half4 baseColor = baseMap * _BaseColor;

                // Вычисляем растворение
                float dissolveEdge = _DissolveAmount * 2.0 - 1.0;
                float dissolveFactor = (input.dissolveValue - dissolveEdge) / _DissolveSpread;

                // Отсечение пикселей
                clip(dissolveFactor);

                // Расчет цветного края
                float edgeFactor = saturate(dissolveFactor / _EdgeWidth);
                half3 edgeGlow = _EdgeColor.rgb * (1.0 - edgeFactor) * _EdgeEmission;

                // Получаем главный свет
                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                // Lambert освещение
                half3 normalWS = normalize(input.normalWS);
                half NdotL = saturate(dot(normalWS, mainLight.direction));
                half3 diffuse = mainLight.color * mainLight.shadowAttenuation * NdotL;

                // Ambient
                half3 ambient = half3(0.2, 0.2, 0.2);

                // Финальный цвет
                half3 finalColor = baseColor.rgb * (diffuse + ambient) + edgeGlow;

                // Туман
                finalColor = MixFog(finalColor, input.fogFactor);

                return half4(finalColor, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float dissolveValue : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _BaseMap_ST;
                float _DissolveAmount;
                float4 _DissolveDirection;
                float _DissolveSpread;
                float4 _EdgeColor;
                float _EdgeWidth;
                float _EdgeEmission;
                float _Smoothness;
                float _Metallic;
            CBUFFER_END

            float3 _LightDirection;
            float3 _LightPosition;

            float4 GetShadowPositionHClip(Attributes input)
            {
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);

                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDirectionWS = normalize(_LightPosition - positionWS);
                #else
                    float3 lightDirectionWS = _LightDirection;
                #endif

                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));

                #if UNITY_REVERSED_Z
                    positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif

                return positionCS;
            }

            Varyings ShadowPassVertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);

                output.positionCS = GetShadowPositionHClip(input);

                float3 dissolveDir = normalize(_DissolveDirection.xyz);
                output.dissolveValue = dot(input.positionOS.xyz, dissolveDir);

                return output;
            }

            half4 ShadowPassFragment(Varyings input) : SV_Target
            {
                float dissolveEdge = _DissolveAmount * 2.0 - 1.0;
                float dissolveFactor = (input.dissolveValue - dissolveEdge) / _DissolveSpread;
                clip(dissolveFactor);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float dissolveValue : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _BaseMap_ST;
                float _DissolveAmount;
                float4 _DissolveDirection;
                float _DissolveSpread;
                float4 _EdgeColor;
                float _EdgeWidth;
                float _EdgeEmission;
                float _Smoothness;
                float _Metallic;
            CBUFFER_END

            Varyings DepthOnlyVertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);

                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);

                float3 dissolveDir = normalize(_DissolveDirection.xyz);
                output.dissolveValue = dot(input.positionOS.xyz, dissolveDir);

                return output;
            }

            half4 DepthOnlyFragment(Varyings input) : SV_Target
            {
                float dissolveEdge = _DissolveAmount * 2.0 - 1.0;
                float dissolveFactor = (input.dissolveValue - dissolveEdge) / _DissolveSpread;
                clip(dissolveFactor);
                return 0;
            }
            ENDHLSL
        }
    }

    FallBack "Hidden/Universal Render Pipeline/FallbackError"
}
