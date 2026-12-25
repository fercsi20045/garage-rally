Shader "RallyGame/RallyWater"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.14, 0.46, 0.48, 0.46)
        _DeepColor ("Deep Color", Color) = (0.04, 0.18, 0.30, 0.72)
        _WaveScale ("Wave Scale", Float) = 0.24
        _WaveSpeed ("Wave Speed", Float) = 0.90
        _Smoothness ("Smoothness", Range(0, 1)) = 0.94
        _CausticsIntensity ("Caustics Intensity", Range(0, 2)) = 0.92
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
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
                float2 uv         : TEXCOORD1;
                float  fogFactor  : TEXCOORD2;
                float4 screenPos  : TEXCOORD3;
            };

            TEXTURE2D(_PlanarReflectionTex); SAMPLER(sampler_PlanarReflectionTex);
            float _HasPlanarReflection;

            CBUFFER_START(UnityPerMaterial)
                float4 _ShallowColor;
                float4 _DeepColor;
                float _WaveScale;
                float _WaveSpeed;
                float _Smoothness;
                float _CausticsIntensity;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.5);
                return frac(p.x * p.y);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash21(i), Hash21(i + float2(1, 0)), f.x),
                            lerp(Hash21(i + float2(0, 1)), Hash21(i + float2(1, 1)), f.x), f.y);
            }

            float CausticCell(float2 uv, float tOff)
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
                        float2 p = n + 0.5 + 0.42 * sin(_Time.y * 1.7 + tOff + 6.2831 * r) - f;
                        md = min(md, dot(p, p));
                    }
                }
                return pow(saturate(md), 2.15);
            }

            float WaveHeight(float2 xz)
            {
                float t = _Time.y * _WaveSpeed;
                float w1 = Noise(xz * _WaveScale + float2(t * 0.7, t * 0.4));
                float w2 = Noise(xz * (_WaveScale * 2.4) + float2(-t * 0.55, t * 0.85)) * 0.5;
                float w3 = sin(xz.x * 1.15 + xz.y * 0.75 + t * 2.1) * 0.14;
                return w1 + w2 + w3;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                posInputs.positionWS.y += sin(posInputs.positionWS.x * 0.5 + _Time.y * 1.8) * 0.03;
                OUT.positionWS = posInputs.positionWS;
                OUT.positionCS = TransformWorldToHClip(posInputs.positionWS);
                OUT.uv = IN.uv;
                OUT.fogFactor = ComputeFogFactor(OUT.positionCS.z);
                OUT.screenPos = ComputeScreenPos(OUT.positionCS);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 p = IN.positionWS.xz;
                float eps = 0.25;
                float hC = WaveHeight(p);
                float hX = WaveHeight(p + float2(eps, 0));
                float hZ = WaveHeight(p + float2(0, eps));
                float3 N = normalize(float3((hC - hX) * 0.55, 1.0, (hC - hZ) * 0.55));
                float3 V = normalize(GetWorldSpaceNormalizeViewDir(IN.positionWS));

                Light mainLight = GetMainLight();
                float3 L = normalize(mainLight.direction);
                float3 H = normalize(L + V);

                float fresnel = 0.06 + 0.94 * pow(1.0 - saturate(dot(N, V)), 3.6);
                float edgeDist = length((IN.uv - 0.5) * 2.0);
                float edgeFade = smoothstep(1.0, 0.70, edgeDist);
                float depthT = smoothstep(0.95, 0.25, edgeDist);

                float3 baseCol = lerp(_ShallowColor.rgb, _DeepColor.rgb, depthT);

                float2 cuv = p * 0.36;
                float cR = CausticCell(cuv + float2(_Time.y * 0.14, 0.02), 0.0) + CausticCell(cuv * 1.5 - float2(0, _Time.y * 0.11), 2.1);
                float cG = CausticCell(cuv + float2(_Time.y * 0.14, 0.0), 0.0) + CausticCell(cuv * 1.5 - float2(0, _Time.y * 0.11), 2.1);
                float cB = CausticCell(cuv + float2(_Time.y * 0.14, -0.02), 0.0) + CausticCell(cuv * 1.5 - float2(0, _Time.y * 0.11), 2.1);
                float3 caustics = float3(cR, cG * 1.06, cB * 1.15) * float3(0.45, 0.92, 1.0) * _CausticsIntensity * lerp(1.0, 0.55, depthT);

                float3 R = reflect(-V, N);
                float3 skyRefl = lerp(float3(0.45, 0.58, 0.68), float3(0.24, 0.48, 0.78), saturate(R.y * 0.5 + 0.5));
                if (_HasPlanarReflection > 0.5)
                {
                    float2 suv = IN.screenPos.xy / IN.screenPos.w;
                    float2 reflUV = saturate(suv + N.xz * 0.032);
                    float3 planar = SAMPLE_TEXTURE2D(_PlanarReflectionTex, sampler_PlanarReflectionTex, reflUV).rgb;
                    skyRefl = lerp(skyRefl, planar, 0.86);
                }

                float spec = pow(saturate(dot(N, H)), lerp(40.0, 260.0, _Smoothness)) * 1.55;
                float3 col = lerp(baseCol * (0.65 + 0.35 * saturate(dot(N, L))) + caustics, skyRefl, fresnel * 0.82)
                           + mainLight.color * spec;

                float alpha = lerp(_ShallowColor.a, _DeepColor.a, depthT);
                alpha = saturate(lerp(alpha, 0.94, fresnel * 0.65)) * lerp(0.40, 1.0, edgeFade);

                col = MixFog(col, IN.fogFactor);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
