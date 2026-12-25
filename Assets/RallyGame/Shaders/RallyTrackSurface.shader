Shader "RallyGame/RallyTrackSurface"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}
        _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Float) = 1.45
        _OcclusionMap ("Occlusion Map", 2D) = "white" {}
        _OcclusionStrength ("Occlusion Strength", Range(0, 1)) = 0.78
        _BaseColor ("Tint Color", Color) = (1, 1, 1, 1)
        _Tiling ("UV Tiling", Vector) = (1, 1, 0, 0)
        _Smoothness ("Base Smoothness", Range(0, 1)) = 0.25
        _Wetness ("Rain Wetness", Range(0, 1)) = 0
        _PlanarReflectivity ("Planar Reflectivity", Range(0, 1)) = 0.26
        _NoiseScale ("Detail Noise Scale", Float) = 0.26
        _NoiseStrength ("Detail Contrast", Range(0, 0.5)) = 0.18
        _IsTerrain ("Is Terrain (0=Road, 1=Terrain)", Float) = 0
        _GroundColA ("Terrain Primary Color", Color) = (0.14, 0.27, 0.08, 1)
        _GroundColB ("Terrain Secondary Color", Color) = (0.24, 0.31, 0.12, 1)
        _CliffCol ("Terrain Cliff Color", Color) = (0.29, 0.28, 0.27, 1)
        _SnowAmount ("Snow Blend", Range(0, 1)) = 0
        _YardGrid ("Concrete/Stadium Grid", Range(0, 1)) = 0
        _UnderwaterCaustics ("Underwater Caustics", Float) = 0
        _CausticsMaxY ("Caustics Water Floor Y", Float) = -999.0
        _RimPower ("Cliff Rim Power", Float) = 3.5
        _RimIntensity ("Cliff Rim Intensity", Range(0, 1.5)) = 0.28
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float2 uv         : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
                float4 screenPos  : TEXCOORD4;
            };

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_OcclusionMap); SAMPLER(sampler_OcclusionMap);
            TEXTURE2D(_PlanarReflectionTex); SAMPLER(sampler_PlanarReflectionTex);
            float _HasPlanarReflection;

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float _BumpScale;
                float _OcclusionStrength;
                float4 _BaseColor;
                float4 _Tiling;
                float _Smoothness;
                float _Wetness;
                float _PlanarReflectivity;
                float _NoiseScale;
                float _NoiseStrength;
                float _IsTerrain;
                float4 _GroundColA;
                float4 _GroundColB;
                float4 _CliffCol;
                float _SnowAmount;
                float _YardGrid;
                float _UnderwaterCaustics;
                float _CausticsMaxY;
                float _RimPower;
                float _RimIntensity;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1, 0));
                float c = Hash21(i + float2(0, 1));
                float d = Hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float CausticCell(float2 uv, float tOffset)
            {
                float2 i = floor(uv);
                float2 f = frac(uv);
                float md = 1.0;
                [unroll]
                for (int y = -1; y <= 1; y++)
                {
                    [unroll]
                    for (int x = -1; x <= 1; x++)
                    {
                        float2 n = float2(x, y);
                        float2 r = frac(sin(float2(dot(i + n, float2(127.1, 311.7)), dot(i + n, float2(269.5, 183.3)))) * 43758.5453);
                        float2 p = n + 0.5 + 0.42 * sin(_Time.y * 1.65 + tOffset + 6.2831 * r) - f;
                        md = min(md, dot(p, p));
                    }
                }
                return pow(saturate(md), 2.1);
            }

            float TerrainFbm(float2 xz)
            {
                return ValueNoise(xz * 0.06) * 0.50 + ValueNoise(xz * 0.24) * 0.30 + ValueNoise(xz * 0.95) * 0.20;
            }

            float3 PerturbNormalCotangent(float3 N, float3 pWS, float2 uv, float3 tsNormal)
            {
                float3 dp1 = ddx(pWS);
                float3 dp2 = ddy(pWS);
                float2 duv1 = ddx(uv);
                float2 duv2 = ddy(uv);
                float3 dp2perp = cross(dp2, N);
                float3 dp1perp = cross(N, dp1);
                float3 T = dp2perp * duv1.x + dp1perp * duv2.x;
                float3 B = dp2perp * duv1.y + dp1perp * duv2.y;
                float maxLen = max(dot(T, T), dot(B, B));
                if (maxLen < 1e-8) return N;
                float invmax = rsqrt(maxLen);
                float3x3 TBN = float3x3(T * invmax, B * invmax, N);
                return normalize(mul(tsNormal, TBN));
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normInputs.normalWS;
                OUT.uv = IN.uv;
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                OUT.screenPos = ComputeScreenPos(posInputs.positionCS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 uv = IN.uv * _Tiling.xy;
                float3 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb;
                float2 wp = IN.positionWS.xz;

                float n1 = ValueNoise(wp * _NoiseScale);
                float n2 = ValueNoise(wp * (_NoiseScale * 4.5));
                float n3 = ValueNoise(wp * (_NoiseScale * 15.0));
                float variation = (n1 * 0.50 + n2 * 0.32 + n3 * 0.18 - 0.5) * _NoiseStrength;

                float3 Ngeom = normalize(IN.normalWS);
                float3 col = tex * _BaseColor.rgb * (1.0 + variation);
                float cliff = 0.0;

                if (_IsTerrain > 0.5)
                {
                    float patchN = TerrainFbm(wp);
                    cliff = 1.0 - smoothstep(0.66, 0.88, Ngeom.y + (patchN - 0.5) * 0.12);

                    float3 meadow = lerp(_GroundColA.rgb, _GroundColB.rgb, patchN);
                    meadow = lerp(meadow, tex * lerp(_GroundColA.rgb, float3(1.0, 1.0, 1.0), 0.32), 0.22);

                    if (_YardGrid > 0.5 && _YardGrid < 1.5)
                    {
                        float stripe = step(0.0, sin(wp.x * 0.28));
                        meadow = lerp(_GroundColA.rgb, _GroundColB.rgb, stripe * 0.85 + patchN * 0.15);
                    }
                    else if (_YardGrid >= 1.5)
                    {
                        float seam = (frac(wp.x * 0.14) < 0.04 || frac(wp.y * 0.14) < 0.04) ? 0.72 : 1.0;
                        meadow = lerp(_GroundColA.rgb, _GroundColB.rgb, patchN * 0.5) * seam;
                    }

                    if (_SnowAmount > 0.1)
                    {
                        float3 snow = float3(0.84, 0.88, 0.94) * (0.90 + variation * 0.28);
                        meadow = lerp(meadow, snow, saturate((1.0 - cliff * 1.15) * _SnowAmount));
                    }

                    col = lerp(meadow, _CliffCol.rgb * (0.80 + n2 * 0.40), cliff);

                    if (IN.positionWS.y < 0.0)
                    {
                        float sub = saturate(-IN.positionWS.y / 1.5);
                        col = lerp(col, float3(0.28, 0.24, 0.19) * (0.85 + n3 * 0.3), smoothstep(0.05, 0.45, sub));
                    }
                }

                // Valódi Normal Map + mikro-domborzat az aszfalton, térkövön és sziklákon
                float2 bumpUV = (_IsTerrain > 0.5 && cliff > 0.35) ? (wp * 0.08) : uv;
                float3 tsN = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, bumpUV), _BumpScale);
                float3 N = PerturbNormalCotangent(Ngeom, IN.positionWS, bumpUV, tsN);

                float scaleBump = _IsTerrain > 0.5 ? 1.8 : 4.2;
                float hC = ValueNoise(wp * scaleBump) * 0.6 + ValueNoise(wp * (scaleBump * 3.1)) * 0.4;
                float hX = ValueNoise((wp + float2(0.12, 0.0)) * scaleBump) * 0.6 + ValueNoise((wp + float2(0.12, 0.0)) * (scaleBump * 3.1)) * 0.4;
                float hZ = ValueNoise((wp + float2(0.0, 0.12)) * scaleBump) * 0.6 + ValueNoise((wp + float2(0.0, 0.12)) * (scaleBump * 3.1)) * 0.4;
                float bumpStr = _IsTerrain > 0.5 ? 0.22 : 0.18;
                N = normalize(N + float3((hC - hX) * bumpStr, 0.0, (hC - hZ) * bumpStr));

                float texAO = SAMPLE_TEXTURE2D(_OcclusionMap, sampler_OcclusionMap, bumpUV).r;
                float ao = lerp(1.0, texAO, _OcclusionStrength);

                float puddle = smoothstep(0.48, 0.75, n1) * _Wetness * (_IsTerrain < 0.5 ? 1.0 : 0.45);
                col *= lerp(1.0, 0.66, _Wetness * 0.72 + puddle * 0.32);

                float3 V = normalize(GetWorldSpaceNormalizeViewDir(IN.positionWS));
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(IN.positionWS));
                float3 L = normalize(mainLight.direction);
                float ndotl = saturate(dot(N, L));
                float shadow = lerp(0.52, 1.0, mainLight.shadowAttenuation);

                float smooth = saturate(_Smoothness + puddle * 0.76 + _Wetness * 0.24);
                float3 H = normalize(L + V);
                float spec = pow(saturate(dot(N, H)), lerp(14.0, 140.0, smooth)) * lerp(0.05, 0.72, smooth) * mainLight.shadowAttenuation;

                float3 R = reflect(-V, N);
                float3 probeEnv = GlossyEnvironmentReflection(R, 1.0 - smooth * 0.85, ao);
                float3 skyGrad = lerp(float3(0.32, 0.38, 0.44), float3(0.55, 0.66, 0.78), saturate(R.y));
                float3 envSky = lerp(skyGrad, probeEnv, 0.72);
                float fresnel = pow(1.0 - saturate(dot(N, V)), 3.6);

                float2 suv = IN.screenPos.xy / IN.screenPos.w;
                float reflAmount = saturate(max(_PlanarReflectivity * (0.45 + 0.55 * fresnel), puddle * 0.82 + _Wetness * 0.30));
                if (_HasPlanarReflection > 0.5 && _IsTerrain < 0.5 && reflAmount > 0.02)
                {
                    float2 reflUV = suv + N.xz * lerp(0.025, 0.008, smooth);
                    float3 planarCol = SAMPLE_TEXTURE2D(_PlanarReflectionTex, sampler_PlanarReflectionTex, saturate(reflUV)).rgb;
                    envSky = lerp(envSky, planarCol, saturate(reflAmount));
                }

                float envWeight = max(puddle * 0.75, _PlanarReflectivity * lerp(0.28, 0.92, fresnel));
                float hemi = N.y * 0.5 + 0.5;
                float3 ambient = max(SampleSH(N) * 0.72, float3(0.22, 0.24, 0.23)) + lerp(float3(0.08, 0.09, 0.08), float3(0.20, 0.24, 0.29), hemi);

                #if defined(_SCREEN_SPACE_OCCLUSION)
                    AmbientOcclusionFactor aoFactor = GetScreenSpaceAmbientOcclusion(suv);
                    ao *= lerp(1.0, aoFactor.directAmbientOcclusion, 0.58);
                    ambient *= lerp(1.0, aoFactor.indirectAmbientOcclusion, 0.78);
                #endif

                float rimCliff = pow(1.0 - saturate(dot(N, V)), _RimPower) * _RimIntensity * cliff;
                float3 lit = col * ao * (mainLight.color * ndotl * shadow + ambient)
                           + mainLight.color * spec
                           + envSky * envWeight * ao
                           + mainLight.color * rimCliff;

                if (_UnderwaterCaustics > 0.5 || (_IsTerrain > 0.5 && IN.positionWS.y < _CausticsMaxY))
                {
                    float subFade = _UnderwaterCaustics > 0.5 ? 1.0 : saturate((_CausticsMaxY - IN.positionWS.y) / 0.55);
                    float2 cuv = IN.positionWS.xz * 0.38;
                    float cR = CausticCell(cuv + float2(_Time.y * 0.13, 0.015), 0.0) + CausticCell(cuv * 1.5 - float2(0, _Time.y * 0.10), 1.9);
                    float cG = CausticCell(cuv + float2(_Time.y * 0.13, 0.0), 0.0) + CausticCell(cuv * 1.5 - float2(0, _Time.y * 0.10), 1.9);
                    float cB = CausticCell(cuv + float2(_Time.y * 0.13, -0.015), 0.0) + CausticCell(cuv * 1.5 - float2(0, _Time.y * 0.10), 1.9);
                    float3 cLight = float3(cR, cG * 1.06, cB * 1.15) * float3(0.45, 0.90, 1.0) * (0.58 * subFade);
                    lit = lerp(lit, lit * float3(0.65, 0.84, 0.90) + cLight, subFade);
                }

                lit = MixFog(lit, IN.fogFactor);
                return half4(lit, 1.0);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
