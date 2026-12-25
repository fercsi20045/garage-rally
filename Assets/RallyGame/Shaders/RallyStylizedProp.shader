Shader "RallyGame/RallyStylizedProp"
{
    Properties
    {
        _BaseMap ("Texture", 2D) = "white" {}
        _BaseColor ("Color", Color) = (1, 1, 1, 1)
        _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Float) = 1.65
        _RoughnessMap ("Roughness Map", 2D) = "gray" {}
        _UseRoughnessMap ("Use Roughness Map", Float) = 0
        _MetallicMap ("Metallic Map", 2D) = "white" {}
        _UseMetallicMap ("Use Metallic Map", Float) = 0
        _OcclusionMap ("Occlusion Map", 2D) = "white" {}
        _OcclusionStrength ("Occlusion Strength", Range(0, 1)) = 0.85
        _Smoothness ("Smoothness", Range(0, 1)) = 0.28
        _Metallic ("Metallic", Range(0, 1)) = 0.0
        _RimPower ("Fresnel Rim Power", Float) = 3.2
        _RimIntensity ("Fresnel Rim Intensity", Range(0, 2.5)) = 0.35
        _RimColor ("Fresnel Rim Color", Color) = (0.85, 0.92, 1.0, 1)
        _UnderwaterCaustics ("Underwater Caustics", Float) = 0
        _CausticsScale ("Caustics Scale", Float) = 0.42
        _OutlineWidth ("Outline Width", Float) = 0.0
        _OutlineColor ("Outline Color", Color) = (0.05, 0.06, 0.07, 1)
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
            TEXTURE2D(_RoughnessMap); SAMPLER(sampler_RoughnessMap);
            TEXTURE2D(_MetallicMap); SAMPLER(sampler_MetallicMap);
            TEXTURE2D(_OcclusionMap); SAMPLER(sampler_OcclusionMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float _BumpScale;
                float _UseRoughnessMap;
                float _UseMetallicMap;
                float _OcclusionStrength;
                float _Smoothness;
                float _Metallic;
                float _RimPower;
                float _RimIntensity;
                float4 _RimColor;
                float _UnderwaterCaustics;
                float _CausticsScale;
                float _OutlineWidth;
                float4 _OutlineColor;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 41.3);
                return frac(p.x * p.y);
            }

            float SmoothNoise2(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash21(i), Hash21(i + float2(1, 0)), f.x),
                            lerp(Hash21(i + float2(0, 1)), Hash21(i + float2(1, 1)), f.x), f.y);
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
                        float2 p = n + 0.5 + 0.42 * sin(_Time.y * 1.7 + tOffset + 6.2831 * r) - f;
                        md = min(md, dot(p, p));
                    }
                }
                return pow(saturate(md), 2.15);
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
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                OUT.screenPos = ComputeScreenPos(posInputs.positionCS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).rgb;
                float2 wp = IN.positionWS.xz + IN.positionWS.yy * 0.7;
                float grain = (SmoothNoise2(wp * 2.2) * 0.55 + SmoothNoise2(wp * 8.5) * 0.45 - 0.5) * 0.08;
                float3 col = tex * _BaseColor.rgb * (1.0 + grain);

                float3 Ngeom = normalize(IN.normalWS);
                float3 tsN = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, IN.uv), _BumpScale);
                float3 N = PerturbNormalCotangent(Ngeom, IN.positionWS, IN.uv, tsN);

                float roughness = 1.0 - _Smoothness;
                if (_UseRoughnessMap > 0.5)
                    roughness = SAMPLE_TEXTURE2D(_RoughnessMap, sampler_RoughnessMap, IN.uv).r;
                float smoothness = saturate(1.0 - roughness);

                float metallic = _Metallic;
                if (_UseMetallicMap > 0.5)
                    metallic = SAMPLE_TEXTURE2D(_MetallicMap, sampler_MetallicMap, IN.uv).r;

                float texAO = SAMPLE_TEXTURE2D(_OcclusionMap, sampler_OcclusionMap, IN.uv).r;
                float ao = lerp(1.0, texAO, _OcclusionStrength);

                float3 V = normalize(GetWorldSpaceNormalizeViewDir(IN.positionWS));
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(IN.positionWS));
                float3 L = normalize(mainLight.direction);
                float ndotl = saturate(dot(N, L));
                float wrapDiffuse = saturate(dot(N, L) * 0.72 + 0.28);
                float shadow = lerp(0.48, 1.0, mainLight.shadowAttenuation);

                float3 H = normalize(L + V);
                float specPow = lerp(12.0, 220.0, smoothness * smoothness);
                float specStr = _UseRoughnessMap > 0.5 ? lerp(0.04, 1.35, smoothness) : lerp(0.02, 0.85, smoothness);
                float spec = pow(saturate(dot(N, H)), specPow) * specStr * mainLight.shadowAttenuation;

                float3 R = reflect(-V, N);
                float3 probeEnv = GlossyEnvironmentReflection(R, roughness, ao);
                float3 gradEnv = lerp(float3(0.20, 0.23, 0.26), float3(0.56, 0.72, 0.88), saturate(R.y * 0.5 + 0.5));
                float3 env = lerp(gradEnv, probeEnv, 0.72);
                float reflF = pow(1.0 - saturate(dot(N, V)), 4.2) * lerp(0.02, 0.78, smoothness);

                // Fresnel rim light éles élek / tüskék kontúrján!
                float spikeRim = pow(1.0 - saturate(dot(N, V)), _RimPower) * _RimIntensity * lerp(0.45, 1.0, saturate(dot(Ngeom, L) * 0.5 + 0.5));

                float hemi = N.y * 0.5 + 0.5;
                float3 skyFill = lerp(float3(0.24, 0.26, 0.28), float3(0.46, 0.52, 0.60), hemi);
                float3 ambient = max(SampleSH(N) * 0.80, skyFill);

                #if defined(_SCREEN_SPACE_OCCLUSION)
                    float2 suv = IN.screenPos.xy / IN.screenPos.w;
                    AmbientOcclusionFactor aoFactor = GetScreenSpaceAmbientOcclusion(suv);
                    ao *= lerp(1.0, aoFactor.directAmbientOcclusion, 0.65);
                    ambient *= lerp(1.0, aoFactor.indirectAmbientOcclusion, 0.82);
                #endif

                float3 specTint = lerp(mainLight.color, col * mainLight.color * 1.45, metallic * 0.82);
                float3 envTint = lerp(env, env * col * 1.35, metallic * 0.75);

                float3 lit = col * ao * (1.0 - metallic * 0.72) * (mainLight.color * lerp(ndotl, wrapDiffuse, 0.35) * shadow + ambient)
                           + specTint * spec
                           + envTint * (reflF + metallic * smoothness * 0.62) * ao
                           + _RimColor.rgb * mainLight.color * spikeRim;

                // Víz alatti hullámzó kausztika (Caustics) az elsüllyedt köveken / sziklákon!
                if (_UnderwaterCaustics > 0.5)
                {
                    float2 cuv = IN.positionWS.xz * _CausticsScale;
                    float cR = CausticCell(cuv + float2(_Time.y * 0.14, 0.015), 0.0) + CausticCell(cuv * 1.55 - float2(0.0, _Time.y * 0.11), 2.1);
                    float cG = CausticCell(cuv + float2(_Time.y * 0.14, 0.0), 0.0) + CausticCell(cuv * 1.55 - float2(0.0, _Time.y * 0.11), 2.1);
                    float cB = CausticCell(cuv + float2(_Time.y * 0.14, -0.015), 0.0) + CausticCell(cuv * 1.55 - float2(0.0, _Time.y * 0.11), 2.1);
                    float3 causticCol = float3(cR, cG * 1.05, cB * 1.12) * float3(0.45, 0.88, 1.0) * (0.35 + 0.65 * saturate(N.y)) * 0.62;
                    lit = lit * float3(0.62, 0.82, 0.88) + causticCol;
                }

                lit = MixFog(lit, IN.fogFactor);
                return half4(lit, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vertOut
            #pragma fragment fragOut

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings vertOut(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                return OUT;
            }

            half4 fragOut(Varyings IN) : SV_Target
            {
                discard;
                return half4(0, 0, 0, 1);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
