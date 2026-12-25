Shader "RallyGame/RallyFlag"
{
    Properties
    {
        _BaseMap ("Flag Texture", 2D) = "white" {}
        _BaseColor ("Tint Color", Color) = (1, 1, 1, 1)
        _WindSpeed ("Wind Speed", Float) = 5.4
        _WindAmp ("Wind Amplitude", Float) = 0.24
        _BacklightStrength ("Backlit Translucency", Range(0, 3)) = 1.85
        _SubsurfaceTint ("Translucency Tint", Color) = (1.0, 0.94, 0.80, 1)
        _RimPower ("Fresnel Rim Power", Float) = 3.2
        _RimIntensity ("Fresnel Rim Intensity", Range(0, 2)) = 0.48
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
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

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float _WindSpeed;
                float _WindAmp;
                float _BacklightStrength;
                float4 _SubsurfaceTint;
                float _RimPower;
                float _RimIntensity;
            CBUFFER_END

            float FlagWave(float2 uv, float worldPhase)
            {
                float pinMask = smoothstep(0.02, 0.35, uv.x);
                float t = _Time.y * _WindSpeed + worldPhase;
                float w1 = sin(t - uv.x * 7.2 + uv.y * 1.4);
                float w2 = cos(t * 1.65 - uv.x * 13.0) * 0.28;
                return (w1 + w2) * _WindAmp * pinMask;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                float3 objRoot = TransformObjectToWorld(float3(0, 0, 0));
                float phase = (objRoot.x * 0.37 + objRoot.z * 0.29);

                float3 posOS = IN.positionOS.xyz;
                float zOff = FlagWave(IN.uv, phase);
                float dzdx = (FlagWave(IN.uv + float2(0.03, 0), phase) - zOff) / 0.03;
                posOS.z += zOff;
                posOS.y += sin(_Time.y * (_WindSpeed * 0.7) + phase - IN.uv.x * 5.0) * (_WindAmp * 0.14) * smoothstep(0.04, 0.4, IN.uv.x);

                float3 waveNormalOS = normalize(float3(-dzdx * 0.32, IN.normalOS.y, 1.0));
                VertexPositionInputs posInputs = GetVertexPositionInputs(posOS);
                VertexNormalInputs normInputs = GetVertexNormalInputs(waveNormalOS);

                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normInputs.normalWS;
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                OUT.screenPos = ComputeScreenPos(posInputs.positionCS);
                return OUT;
            }

            half4 frag(Varyings IN, half facing : VFACE) : SV_Target
            {
                float3 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).rgb;
                float3 col = tex * _BaseColor.rgb;
                float weave = 0.94 + 0.06 * sin(IN.uv.x * 220.0) * sin(IN.uv.y * 160.0);
                col *= weave;

                float3 N = normalize(IN.normalWS) * (facing > 0 ? 1.0 : -1.0);
                float3 V = normalize(GetWorldSpaceNormalizeViewDir(IN.positionWS));

                Light mainLight = GetMainLight(TransformWorldToShadowCoord(IN.positionWS));
                float3 L = normalize(mainLight.direction);
                float shadow = lerp(0.32, 1.0, mainLight.shadowAttenuation);

                // Elülső diffúz + HÁTULRÓL ÁTVILÁGÍTÓ lágy napfény transzlucencia (subsurface transmission!)
                float ndotlFront = saturate(dot(N, L));
                float ndotlBack = saturate(dot(-N, L));
                float viewAlignBack = pow(saturate(dot(V, -L) * 0.72 + 0.38), 1.85);
                float backlitTransmission = (ndotlBack * 0.75 + viewAlignBack * 0.95) * _BacklightStrength * lerp(0.45, 1.0, mainLight.shadowAttenuation);

                float rim = pow(1.0 - saturate(dot(abs(N), V)), _RimPower) * _RimIntensity;
                float3 ambient = SampleSH(N) * 0.65 + float3(0.14, 0.17, 0.21);

                #if defined(_SCREEN_SPACE_OCCLUSION)
                    float2 suv = IN.screenPos.xy / IN.screenPos.w;
                    AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(suv);
                    ambient *= lerp(1.0, ao.indirectAmbientOcclusion, 0.70);
                #endif

                float seamAO = lerp(0.68, 1.0, smoothstep(0.0, 0.12, IN.uv.x));
                float3 lit = col * seamAO * (mainLight.color * (ndotlFront * shadow + backlitTransmission * _SubsurfaceTint.rgb) + ambient)
                           + mainLight.color * rim;

                lit = MixFog(lit, IN.fogFactor);
                return half4(lit, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float _WindSpeed;
                float _WindAmp;
                float _BacklightStrength;
                float4 _SubsurfaceTint;
                float _RimPower;
                float _RimIntensity;
            CBUFFER_END

            Varyings vertShadow(Attributes IN)
            {
                Varyings OUT;
                float3 objRoot = TransformObjectToWorld(float3(0, 0, 0));
                float phase = (objRoot.x * 0.37 + objRoot.z * 0.29);
                float3 posOS = IN.positionOS.xyz;
                float pinMask = smoothstep(0.02, 0.35, IN.uv.x);
                posOS.z += sin(_Time.y * _WindSpeed + phase - IN.uv.x * 7.2 + IN.uv.y * 1.4) * _WindAmp * pinMask;

                float3 posWS = TransformObjectToWorld(posOS);
                float3 normWS = TransformObjectToWorldNormal(IN.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDir = normalize(_LightPosition - posWS);
                #else
                    float3 lightDir = _LightDirection;
                #endif
                OUT.positionCS = TransformWorldToHClip(ApplyShadowBias(posWS, normWS, lightDir));
                #if UNITY_REVERSED_Z
                    OUT.positionCS.z = min(OUT.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    OUT.positionCS.z = max(OUT.positionCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                return OUT;
            }

            half4 fragShadow(Varyings IN) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Off

            HLSLPROGRAM
            #pragma vertex vertDepth
            #pragma fragment fragDepth

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _BaseColor;
                float _WindSpeed;
                float _WindAmp;
                float _BacklightStrength;
                float4 _SubsurfaceTint;
                float _RimPower;
                float _RimIntensity;
            CBUFFER_END

            Varyings vertDepth(Attributes IN)
            {
                Varyings OUT;
                float3 objRoot = TransformObjectToWorld(float3(0, 0, 0));
                float phase = (objRoot.x * 0.37 + objRoot.z * 0.29);
                float3 posOS = IN.positionOS.xyz;
                posOS.z += sin(_Time.y * _WindSpeed + phase - IN.uv.x * 7.2 + IN.uv.y * 1.4) * _WindAmp * smoothstep(0.02, 0.35, IN.uv.x);
                OUT.positionCS = TransformObjectToHClip(posOS);
                return OUT;
            }

            half fragDepth(Varyings IN) : SV_Target { return IN.positionCS.z; }
            ENDHLSL
        }
    }
}
