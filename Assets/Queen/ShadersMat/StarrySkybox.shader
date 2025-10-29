Shader "Skybox/Starry Sky URP"
{
    Properties
    {
        [Header(Sky Colors)]
        _SkyColor1 ("Sky Color Top", Color) = (0.05, 0.05, 0.15, 1)
        _SkyColor2 ("Sky Color Bottom", Color) = (0.15, 0.1, 0.25, 1)

        [Header(Stars)]
        _StarDensity ("Star Density", Range(0, 100)) = 50
        _StarBrightness ("Star Brightness", Range(0, 2)) = 1
        _StarSize ("Star Size", Range(0.001, 0.1)) = 0.01
        _StarTwinkleSpeed ("Star Twinkle Speed", Range(0, 10)) = 1
        _StarTwinkleAmount ("Star Twinkle Amount", Range(0, 1)) = 0.5

        [Header(Big Stars)]
        _BigStarDensity ("Big Star Density", Range(0, 50)) = 10
        _BigStarBrightness ("Big Star Brightness", Range(0, 3)) = 1.5
        _BigStarSize ("Big Star Size", Range(0.001, 0.2)) = 0.03
        _BigStarGlow ("Big Star Glow", Range(0, 1)) = 0.5

        [Header(Nebula)]
        _NebulaColor ("Nebula Color", Color) = (0.3, 0.1, 0.5, 0.3)
        _NebulaScale ("Nebula Scale", Range(0.1, 10)) = 2
        _NebulaIntensity ("Nebula Intensity", Range(0, 1)) = 0.3
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 viewDir : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _SkyColor1;
                half4 _SkyColor2;
                float _StarDensity;
                float _StarBrightness;
                float _StarSize;
                float _StarTwinkleSpeed;
                float _StarTwinkleAmount;
                float _BigStarDensity;
                float _BigStarBrightness;
                float _BigStarSize;
                float _BigStarGlow;
                half4 _NebulaColor;
                float _NebulaScale;
                float _NebulaIntensity;
            CBUFFER_END

            // Hash function
            float hash(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            // 3D Noise
            float noise3D(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);

                return lerp(lerp(lerp(hash(i + float3(0,0,0)), hash(i + float3(1,0,0)), f.x),
                                lerp(hash(i + float3(0,1,0)), hash(i + float3(1,1,0)), f.x), f.y),
                           lerp(lerp(hash(i + float3(0,0,1)), hash(i + float3(1,0,1)), f.x),
                                lerp(hash(i + float3(0,1,1)), hash(i + float3(1,1,1)), f.x), f.y), f.z);
            }

            // FBM for nebula
            float fbm(float3 p)
            {
                float value = 0.0;
                float amplitude = 0.5;
                for (int i = 0; i < 4; i++)
                {
                    value += amplitude * noise3D(p);
                    p *= 2.0;
                    amplitude *= 0.5;
                }
                return value;
            }

            // Generate stars
            float3 generateStars(float3 dir, float time)
            {
                float3 stars = float3(0, 0, 0);

                // Regular stars
                float3 starCoord = dir * _StarDensity;
                float3 starCell = floor(starCoord);
                float3 starFrac = frac(starCoord);

                for (int x = -1; x <= 1; x++)
                {
                    for (int y = -1; y <= 1; y++)
                    {
                        for (int z = -1; z <= 1; z++)
                        {
                            float3 cell = starCell + float3(x, y, z);
                            float cellHash = hash(cell);

                            float3 starPos = float3(
                                hash(cell + float3(1, 0, 0)),
                                hash(cell + float3(0, 1, 0)),
                                hash(cell + float3(0, 0, 1))
                            );

                            float3 toStar = starPos - starFrac + float3(x, y, z);
                            float dist = length(toStar);

                            float twinkle = sin(time * _StarTwinkleSpeed + cellHash * 100.0) * 0.5 + 0.5;
                            twinkle = lerp(1.0, twinkle, _StarTwinkleAmount);

                            float star = smoothstep(_StarSize, 0.0, dist) * _StarBrightness * twinkle;
                            stars += star;
                        }
                    }
                }

                // Big stars
                float3 bigStarCoord = dir * _BigStarDensity;
                float3 bigStarCell = floor(bigStarCoord);
                float3 bigStarFrac = frac(bigStarCoord);

                for (int bx = -1; bx <= 1; bx++)
                {
                    for (int by = -1; by <= 1; by++)
                    {
                        for (int bz = -1; bz <= 1; bz++)
                        {
                            float3 cell = bigStarCell + float3(bx, by, bz);
                            float cellHash = hash(cell);

                            if (cellHash > 0.7)
                            {
                                float3 starPos = float3(
                                    hash(cell + float3(10, 0, 0)),
                                    hash(cell + float3(0, 10, 0)),
                                    hash(cell + float3(0, 0, 10))
                                );

                                float3 toStar = starPos - bigStarFrac + float3(bx, by, bz);
                                float dist = length(toStar);

                                float twinkle = sin(time * _StarTwinkleSpeed * 0.5 + cellHash * 50.0) * 0.5 + 0.5;

                                float starCore = smoothstep(_BigStarSize, 0.0, dist);
                                float starGlow = smoothstep(_BigStarSize * 3.0, 0.0, dist) * _BigStarGlow;

                                float bigStar = (starCore + starGlow) * _BigStarBrightness * twinkle;

                                float3 starColor = lerp(float3(1, 1, 1), float3(0.8, 0.9, 1.0), cellHash);
                                stars += bigStar * starColor;
                            }
                        }
                    }
                }

                return stars;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.viewDir = IN.positionOS.xyz;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 dir = normalize(IN.viewDir);
                float time = _Time.y;

                // Sky gradient
                float skyGradient = saturate(dir.y * 0.5 + 0.5);
                half3 skyColor = lerp(_SkyColor2.rgb, _SkyColor1.rgb, skyGradient);

                // Nebula
                float3 nebulaDir = dir * _NebulaScale;
                float nebula = fbm(nebulaDir + float3(time * 0.01, time * 0.005, 0));
                nebula = pow(nebula, 2.0);
                half3 nebulaColor = _NebulaColor.rgb * nebula * _NebulaIntensity;

                // Stars
                float3 stars = generateStars(dir, time);

                // Combine
                half3 finalColor = skyColor + nebulaColor + stars;

                return half4(finalColor, 1.0);
            }
            ENDHLSL
        }
    }

    Fallback Off
}
