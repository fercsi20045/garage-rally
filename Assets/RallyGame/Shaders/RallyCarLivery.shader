Shader "RallyGame/RallyCarLivery"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _BaseMap ("Base Map", 2D) = "white" {}
        _RoughnessMap ("Roughness Map", 2D) = "gray" {}
        _UseRoughnessSplit ("Use Chrome/Rust Split", Float) = 0
        _BaseColor ("Body Color", Color) = (0.88, 0.10, 0.10, 1)
        _PatternColor ("Pattern Color", Color) = (1, 1, 1, 1)
        _AccentColor ("Accent Color", Color) = (1, 0.80, 0.10, 1)
        _Pattern ("Livery Pattern", Float) = 1
        _Finish ("Paint Finish (0=Gloss,1=Metal,2=Matte)", Float) = 0
        _UseVertexMask ("Use Vertex Mask", Float) = 1
        _RimPower ("Fresnel Rim Power", Float) = 3.2
        _RimIntensity ("Fresnel Rim Intensity", Range(0, 2)) = 0.55
        _RimColor ("Fresnel Rim Color", Color) = (0.88, 0.94, 1.0, 1)
        _BrakeIntensity ("Brake Intensity", Float) = 0
        _HeadlightIntensity ("Headlight Intensity", Float) = 1
        _OutlineWidth ("Outline Width", Float) = 0.0
        _OutlineColor ("Outline Color", Color) = (0.04, 0.04, 0.05, 1)
        _CarBoundsMin ("Bounds Min", Vector) = (-0.7, 0, -1.5, 0)
        _CarBoundsSize ("Bounds Size", Vector) = (1.4, 1.0, 3.0, 0)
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
                float4 color      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 localPos   : TEXCOORD2;
                float2 uv         : TEXCOORD3;
                float4 vertColor  : TEXCOORD4;
                float  fogFactor  : TEXCOORD5;
                float4 screenPos  : TEXCOORD6;
            };

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_RoughnessMap); SAMPLER(sampler_RoughnessMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float _UseRoughnessSplit;
                float4 _BaseColor;
                float4 _PatternColor;
                float4 _AccentColor;
                float _Pattern;
                float _Finish;
                float _UseVertexMask;
                float _RimPower;
                float _RimIntensity;
                float4 _RimColor;
                float _BrakeIntensity;
                float _HeadlightIntensity;
                float _OutlineWidth;
                float4 _OutlineColor;
                float4 _CarBoundsMin;
                float4 _CarBoundsSize;
            CBUFFER_END

            float Hash12(float2 p)
            {
                float3 p3 = frac(float3(p.xyx) * 0.1031);
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.x + p3.y) * p3.z);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normInputs.normalWS;
                OUT.localPos = IN.positionOS.xyz;
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                OUT.vertColor = IN.color;
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                OUT.screenPos = ComputeScreenPos(posInputs.positionCS);
                return OUT;
            }

            float3 EvaluateLivery(float3 normPos, int pat)
            {
                float ax = abs(normPos.x);
                float3 col = _BaseColor.rgb;
                float3 patCol = _PatternColor.rgb;
                float3 accCol = _AccentColor.rgb;

                if (pat == 1)
                {
                    if ((ax > 0.04 && ax < 0.20) || (ax > 0.23 && ax < 0.27))
                        col = (ax > 0.22) ? accCol : patCol;
                }
                else if (pat == 2)
                {
                    float stripe = smoothstep(0.18, 0.20, normPos.y + normPos.z * 0.14) - smoothstep(0.42, 0.44, normPos.y + normPos.z * 0.14);
                    float lowStripe = step(normPos.y, 0.22) * step(0.10, normPos.y);
                    if (ax > 0.72)
                    {
                        if (stripe > 0.5) col = patCol;
                        else if (lowStripe > 0.5) col = accCol;
                    }
                    if (normPos.z > 0.25 && ax < 0.42 && normPos.y < 0.65)
                        col = lerp(col, patCol, step(0.32, ax));
                }
                else if (pat == 3)
                {
                    float diag = frac((normPos.z * 1.15 - ax * 0.9 + 4.0) * 1.2);
                    if (diag < 0.22) col = patCol;
                    else if (diag < 0.30) col = accCol;
                }
                else if (pat == 4)
                {
                    float band = frac((normPos.z * 1.4 + normPos.x * 1.1 + 4.0) * 1.25);
                    if (band < 0.28) col = patCol;
                    else if (band < 0.36) col = accCol;
                }
                else if (pat == 5)
                {
                    if (normPos.y > 0.64 || (normPos.z > 0.25 && ax < 0.58))
                        col = patCol;
                    else if (abs(normPos.y - 0.64) < 0.05)
                        col = accCol;
                }
                else if (pat == 6)
                {
                    float v = normPos.z + ax * 0.85;
                    float zband = frac((v + 4.0) * 1.35);
                    if (zband < 0.26) col = patCol;
                    else if (zband > 0.26 && zband < 0.34) col = accCol;
                }
                else if (pat == 7)
                {
                    if (normPos.x > -0.32 && normPos.x < -0.10) col = patCol;
                    else if (normPos.x >= -0.10 && normPos.x <= 0.10) col = accCol;
                    else if (normPos.x > 0.10 && normPos.x < 0.32) col = lerp(patCol, float3(0.08, 0.08, 0.10), 0.7);
                }
                // Valósághű autóipari festék-árnyalás (nem ég ki tiszta fehérben sem)
                return col * 0.74;
            }

            float3 SampleEnvReflection(float3 R, float3 groundTint, float roughness, float ao)
            {
                float3 probe = GlossyEnvironmentReflection(R, roughness, ao);
                float horizon = smoothstep(-0.10, 0.14, R.y);
                float3 sky = lerp(float3(0.58, 0.70, 0.84), float3(0.16, 0.38, 0.72), pow(saturate(R.y), 0.65));
                float3 grd = lerp(groundTint * 0.24, float3(0.12, 0.13, 0.14), 0.55);
                float3 fallback = lerp(grd, sky, horizon);
                return lerp(fallback, probe, 0.78);
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float4 texCol = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv);
                float3 N = normalize(IN.normalWS);
                float3 V = normalize(GetWorldSpaceNormalizeViewDir(IN.positionWS));

                Light mainLight = GetMainLight(TransformWorldToShadowCoord(IN.positionWS));
                float3 L = normalize(mainLight.direction);
                float ndotl = saturate(dot(N, L));
                float shadow = lerp(0.40, 1.0, mainLight.shadowAttenuation);

                float3 baseRgb = texCol.rgb;
                float specPow = 64.0;
                float specStr = 0.40;
                float clearcoatStr = 0.55;
                float envStr = 0.38;
                float metallic = 0.18;
                float panelAO = 1.0;
                float3 emission = float3(0, 0, 0);

                if (_UseVertexMask > 0.5)
                {
                    float4 m = IN.vertColor;
                    float3 sz = max(_CarBoundsSize.xyz, float3(0.1, 0.1, 0.1));
                    float3 rel = (IN.localPos - _CarBoundsMin.xyz) / sz;
                    float3 normPos = float3(rel.x * 2.0 - 1.0, rel.y, rel.z * 2.0 - 1.0);

                    // Alsó küszöb & ajtó/motorháztető panel-hézag AO részletesség
                    float lowerShadow = lerp(0.58, 1.0, smoothstep(0.02, 0.26, normPos.y));
                    float doorSeam = (abs(normPos.z - 0.32) < 0.010 || abs(normPos.z + 0.30) < 0.010) && abs(normPos.x) > 0.65 && normPos.y < 0.62 ? 0.72 : 1.0;
                    float hoodSeam = (abs(normPos.z - 0.38) < 0.010 && abs(normPos.x) < 0.72 && normPos.y > 0.40 && normPos.y < 0.64) ? 0.76 : 1.0;
                    panelAO = lowerShadow * doorSeam * hoodSeam;

                    if (m.r > 0.5)
                    {
                        baseRgb = EvaluateLivery(normPos, (int)round(_Pattern));
                        float flake = (Hash12(IN.localPos.xz * 180.0 + IN.localPos.y * 90.0) - 0.5) * 0.05;
                        if (_Finish < 0.5)      { specPow = 128.0; specStr = 0.85; clearcoatStr = 0.78; envStr = 0.54; metallic = 0.26; }
                        else if (_Finish < 1.5) { specPow = 76.0;  specStr = 1.00; clearcoatStr = 0.65; envStr = 0.64; metallic = 0.72; baseRgb += flake; }
                        else                    { specPow = 18.0;  specStr = 0.16; clearcoatStr = 0.08; envStr = 0.12; metallic = 0.08; }
                    }
                    else if (m.g > 0.5)
                    {
                        baseRgb = float3(0.06, 0.09, 0.12);
                        specPow = 180.0; specStr = 1.25; clearcoatStr = 0.90; envStr = 0.75;
                    }
                    else if (m.b > 0.5)
                    {
                        if (normPos.z > 0.0)
                        {
                            baseRgb = float3(0.98, 0.96, 0.86);
                            emission = baseRgb * (1.1 + _HeadlightIntensity * 1.1);
                        }
                        else
                        {
                            baseRgb = float3(0.88, 0.08, 0.06);
                            emission = float3(1.0, 0.10, 0.06) * (0.42 + _BrakeIntensity * 2.5);
                        }
                    }
                    else
                    {
                        // Lökhárító / műanyag / szatén sötét burkolat
                        float micro = (Hash12(IN.localPos.xz * 260.0 + IN.localPos.y * 140.0) - 0.5) * 0.015;
                        baseRgb = texCol.rgb * 0.78 + micro;
                        specPow = 28.0; specStr = 0.20; clearcoatStr = 0.10; envStr = 0.14;
                    }
                }
                else
                {
                    baseRgb = texCol.rgb * _BaseColor.rgb * 0.86;
                    if (_Finish < 0.5)      { specPow = 110.0; specStr = 0.75; clearcoatStr = 0.65; envStr = 0.45; metallic = 0.35; }
                    else if (_Finish < 1.5) { specPow = 70.0;  specStr = 0.95; clearcoatStr = 0.55; envStr = 0.62; metallic = 0.78; }
                    else                    { specPow = 16.0;  specStr = 0.14; clearcoatStr = 0.06; envStr = 0.10; metallic = 0.05; }

                    if (_UseRoughnessSplit > 0.5)
                    {
                        float rough = SAMPLE_TEXTURE2D(_RoughnessMap, sampler_RoughnessMap, IN.uv * 2.0).r;
                        float rustMask = smoothstep(0.32, 0.72, rough);
                        float3 rustCol = lerp(float3(0.45, 0.18, 0.07), float3(0.68, 0.30, 0.10), rough);
                        baseRgb = lerp(baseRgb, rustCol, rustMask);
                        metallic = lerp(0.95, 0.06, rustMask);
                        specPow = lerp(180.0, 14.0, rustMask);
                        specStr = lerp(1.35, 0.08, rustMask);
                        clearcoatStr = lerp(0.85, 0.0, rustMask);
                        envStr = lerp(0.82, 0.08, rustMask);
                    }
                }

                float3 H = normalize(L + V);
                float ndoth = saturate(dot(N, H));
                float spec = pow(ndoth, specPow) * specStr * mainLight.shadowAttenuation;
                float clearcoatSpec = pow(ndoth, 240.0) * clearcoatStr * mainLight.shadowAttenuation;
                float fresnel = 0.04 + 0.96 * pow(1.0 - saturate(dot(N, V)), 4.5);
                float rimSpike = pow(1.0 - saturate(dot(N, V)), _RimPower) * _RimIntensity;

                float3 R = reflect(-V, N);
                float roughness = clamp(1.0 - specPow / 200.0, 0.06, 0.75);
                float3 env = SampleEnvReflection(R, baseRgb, roughness, panelAO);

                float hemi = N.y * 0.5 + 0.5;
                float3 hemiAmb = lerp(float3(0.08, 0.09, 0.10), float3(0.22, 0.26, 0.32), hemi);
                float3 ambient = SampleSH(N) * 0.50 + hemiAmb;

                #if defined(_SCREEN_SPACE_OCCLUSION)
                    float2 suv = IN.screenPos.xy / IN.screenPos.w;
                    AmbientOcclusionFactor aoFactor = GetScreenSpaceAmbientOcclusion(suv);
                    panelAO *= lerp(1.0, aoFactor.directAmbientOcclusion, 0.80);
                    ambient *= lerp(1.0, aoFactor.indirectAmbientOcclusion, 0.92);
                #endif

                float3 diffuse = baseRgb * panelAO * (1.0 - metallic * 0.52) * (mainLight.color * ndotl * shadow + ambient);
                float3 specTint = lerp(mainLight.color, baseRgb * mainLight.color * 1.35, metallic * 0.72);
                float3 envTint = lerp(env, env * baseRgb * 1.45, metallic * (1.0 - fresnel * 0.55));
                float3 lit = diffuse
                           + specTint * spec
                           + mainLight.color * clearcoatSpec
                           + envTint * (envStr * lerp(0.20, 1.0, fresnel) + metallic * 0.28) * panelAO
                           + _RimColor.rgb * mainLight.color * rimSpike
                           + emission;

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
            #pragma vertex vertOutline
            #pragma fragment fragOutline

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings vertOutline(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                return OUT;
            }

            half4 fragOutline(Varyings IN) : SV_Target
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
