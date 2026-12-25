Shader "RallyGame/RallySkybox"
{
    Properties
    {
        _SkyTop ("Sky Top", Color) = (0.10, 0.34, 0.72, 1)
        _SkyHorizon ("Sky Horizon", Color) = (0.64, 0.79, 0.92, 1)
        _GroundColor ("Ground Color", Color) = (0.20, 0.26, 0.16, 1)
        _RainFactor ("Rain Overcast", Range(0, 1)) = 0
        _SunColor ("Sun Color", Color) = (1, 0.94, 0.80, 1)
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dir        : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                float4 _SkyTop;
                float4 _SkyHorizon;
                float4 _GroundColor;
                float _RainFactor;
                float4 _SunColor;
            CBUFFER_END

            float Hash(float2 p)
            {
                p = frac(p * float2(234.34, 435.345));
                p += dot(p, p + 34.23);
                return frac(p.x * p.y);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x),
                            lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            float Fbm(float2 p)
            {
                float v = 0.0;
                float a = 0.5;
                for (int i = 0; i < 5; i++)
                {
                    v += a * Noise(p);
                    p *= 2.03;
                    a *= 0.5;
                }
                return v;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.dir = IN.positionOS.xyz;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 d = normalize(IN.dir);
                float y = d.y;

                Light mainLight = GetMainLight();
                float sunDot = saturate(dot(d, mainLight.direction));

                float3 topCol = lerp(_SkyTop.rgb, float3(0.22, 0.27, 0.32), _RainFactor);
                float3 horCol = lerp(_SkyHorizon.rgb, float3(0.42, 0.47, 0.52), _RainFactor);
                float3 grdCol = lerp(_GroundColor.rgb, float3(0.15, 0.19, 0.16), _RainFactor);

                // Atmoszférikus horizont-szóródás
                float3 mieGlow = _SunColor.rgb * pow(sunDot, 5.0) * 0.24 * (1.0 - _RainFactor);
                float3 sky = y >= 0.0
                    ? lerp(horCol + mieGlow, topCol, pow(saturate(y), 0.52))
                    : lerp(horCol, grdCol, pow(saturate(-y), 0.42));

                if (y > 0.01)
                {
                    float2 cloudUV = d.xz / (y + 0.16) * 0.85;
                    float c1 = Fbm(cloudUV + float2(0.4, -0.2));
                    float c2 = Fbm(cloudUV * 2.1 + float2(-0.8, 0.6));
                    float density = smoothstep(0.48 - _RainFactor * 0.20, 0.78, c1 * 0.75 + c2 * 0.25);
                    float horizonFade = smoothstep(0.01, 0.18, y);

                    float3 cloudLit = lerp(float3(1.0, 0.98, 0.95), float3(0.36, 0.40, 0.44), _RainFactor);
                    float3 cloudShadow = lerp(float3(0.66, 0.73, 0.82), float3(0.22, 0.25, 0.29), _RainFactor);
                    float3 cloudCol = lerp(cloudShadow, cloudLit, saturate(0.35 + sunDot * 0.5 + (1.0 - c1) * 0.3));
                    sky = lerp(sky, cloudCol, density * horizonFade * lerp(0.88, 0.96, _RainFactor));
                }

                float sunDisc = smoothstep(0.9985, 0.9996, sunDot) * (1.0 - _RainFactor);
                float sunHalo = pow(sunDot, 22.0) * 0.38 * (1.0 - _RainFactor);
                sky += _SunColor.rgb * (sunDisc * 2.0 + sunHalo);

                return half4(sky, 1.0);
            }
            ENDHLSL
        }
    }
}
