Shader "Curug/WaterSurface"
{
    Properties
    {
        _BaseMap ("Albedo & Foam Mask (RGBA)", 2D) = "white" {}
        _BaseColor ("Base Tint (Weather)", Color) = (1, 1, 1, 0.88)
        _DeepColor ("Deep Water Color", Color) = (0.06, 0.32, 0.38, 1.0)
        _FoamColor ("Foam Color", Color) = (0.95, 0.98, 1.0, 1.0)
        [Normal] _BumpMap ("Normal Map", 2D) = "bump" {}
        _FlowOffset ("Flow Offset (WaterFlow.cs)", Vector) = (0, 0, 0, 0)
        _NormalStrength ("Normal Strength", Range(0, 2.5)) = 1.15
        _Smoothness ("Smoothness", Range(0, 1)) = 0.92
        _Layer2Scale ("Layer 2 Scale", Float) = 1.7
        _Layer2Speed ("Layer 2 Speed", Float) = -0.6
        _FresnelPower ("Fresnel Power", Range(0.5, 8)) = 3.2
        _FresnelAlpha ("Fresnel Alpha", Range(0, 1)) = 0.35
        _ReflectionStrength ("Reflection Strength", Range(0, 1.5)) = 0.75
        _FoamStrength ("Foam Strength", Range(0, 2)) = 0.65
        _FoamThreshold ("Foam Threshold", Range(0, 1)) = 0.42
        _EdgeFade ("Horizontal Edge Fade (Waterfall)", Range(0, 0.45)) = 0.0
        _WaveAmp ("Vertex Ripple Amplitude", Range(0, 0.5)) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex WaterVert
            #pragma fragment WaterFrag

            #pragma multi_compile_fog
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);

            // Semua properti material di dalam UnityPerMaterial agar kompatibel SRP Batcher
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _FlowOffset;
                half4 _BaseColor;
                half4 _DeepColor;
                half4 _FoamColor;
                half _NormalStrength;
                half _Smoothness;
                half _Layer2Scale;
                half _Layer2Speed;
                half _FresnelPower;
                half _FresnelAlpha;
                half _ReflectionStrength;
                half _FoamStrength;
                half _FoamThreshold;
                half _EdgeFade;
                half _WaveAmp;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                float2 rawUV      : TEXCOORD6;
                float3 positionWS : TEXCOORD1;
                half3  normalWS   : TEXCOORD2;
                half4  tangentWS  : TEXCOORD3;
                half3  vertexSH   : TEXCOORD4;
                #ifdef _ADDITIONAL_LIGHTS_VERTEX
                    half4 fogAndVertexLight : TEXCOORD5;
                #else
                    half  fogFactor         : TEXCOORD5;
                #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings WaterVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 posOS = input.positionOS.xyz;

                // Riak permukaan ringan berbasis _FlowOffset (tanpa _Time agar konsisten dengan WaterFlow.cs)
                if (_WaveAmp > 0.0001h)
                {
                    float phase = (input.uv.x * 18.0 + input.uv.y * 22.0) + (_FlowOffset.y * 6.28318);
                    float phase2 = (input.uv.x * 11.0 - input.uv.y * 15.0) - (_FlowOffset.y * 4.71238);
                    float wave = (sin(phase) * 0.6 + cos(phase2) * 0.4) * (float)_WaveAmp;
                    posOS += input.normalOS * wave;
                }

                VertexPositionInputs posInputs = GetVertexPositionInputs(posOS);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS, input.tangentOS);

                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.rawUV = input.uv;
                output.normalWS = normInputs.normalWS;

                real sign = input.tangentOS.w * GetOddNegativeScale();
                output.tangentWS = half4(normInputs.tangentWS.xyz, sign);
                output.vertexSH = SampleSHVertex(normInputs.normalWS);

                half fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                #ifdef _ADDITIONAL_LIGHTS_VERTEX
                    half3 vLight = VertexLighting(posInputs.positionWS, normInputs.normalWS);
                    output.fogAndVertexLight = half4(fogFactor, vLight);
                #else
                    output.fogFactor = fogFactor;
                #endif

                return output;
            }

            half4 WaterFrag(Varyings input, bool isFrontFace : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                // Dual-layer UV offset dikendalikan penuh oleh WaterFlow.cs lewat _FlowOffset (tanpa _Time)
                float2 flow = _FlowOffset.xy;
                float2 uv1 = input.uv + flow;
                float2 uv2 = input.uv * _Layer2Scale + flow * _Layer2Speed + float2(0.17, 0.31);

                // Sampel 2 lapisan albedo untuk efek kedalaman/parallax dan buih berinterferensi
                half4 tex1 = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv1);
                half4 tex2 = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv2);
                half3 texColor = lerp(tex1.rgb, tex2.rgb, 0.38h);
                half texAlpha = lerp(tex1.a, tex2.a, 0.38h);

                // Sampel dan gabungkan 2 lapisan normal map (Whiteout blend)
                half3 n1 = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv1), _NormalStrength);
                half3 n2 = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv2), _NormalStrength * 0.78h);
                half3 normalTS = normalize(half3(n1.xy + n2.xy, max(0.001h, n1.z * n2.z)));

                // Transformasi ke world space + balik normal pada back-face (Cull Off)
                half3 nWS = normalize(input.normalWS);
                half3 tWS = normalize(input.tangentWS.xyz);
                half3 bWS = input.tangentWS.w * cross(nWS, tWS);
                half3x3 tangentToWorld = half3x3(tWS, bWS, nWS);

                half3 normalWS = NormalizeNormalPerPixel(TransformTangentToWorld(normalTS, tangentToWorld));
                normalWS = isFrontFace ? normalWS : -normalWS;

                half3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                half NdotV = saturate(dot(normalWS, viewDirWS));
                half fresnel = pow(1.0h - NdotV, _FresnelPower);

                // Masker buih putih dinamis dari interferensi puncak terang + turbulensi normal
                half luma1 = dot(tex1.rgb, half3(0.299h, 0.587h, 0.114h));
                half luma2 = dot(tex2.rgb, half3(0.299h, 0.587h, 0.114h));
                half crest = saturate((luma1 * 0.6h + luma2 * 0.4h) + length(normalTS.xy) * 0.22h);
                half foamMask = smoothstep(_FoamThreshold, min(0.98h, _FoamThreshold + 0.32h), crest) * _FoamStrength;
                foamMask = saturate(foamMask);

                // Gradasi warna air dalam -> dangkal -> buih putih (lebih dalam & kontras di bawah cahaya)
                half3 deepCol = _DeepColor.rgb * _BaseColor.rgb;
                half3 shallowCol = texColor * _BaseColor.rgb;
                half depthBlend = saturate(0.28h + fresnel * 0.55h + texAlpha * 0.20h);
                half3 waterAlbedo = lerp(deepCol, shallowCol, depthBlend);
                half3 weatherFoam = _FoamColor.rgb * lerp(half3(1.0h, 1.0h, 1.0h), _BaseColor.rgb, 0.48h);
                half3 albedo = lerp(waterAlbedo, weatherFoam, foamMask);

                // Smoothness lebih rendah pada bagian buih agar buih terlihat berbusa alami, airnya mengilap
                half effectiveSmoothness = lerp(_Smoothness, 0.35h, foamMask * 0.8h);

                // Refleksi environment (Skybox/Probe) via GlossyEnvironmentReflection URP 17.3
                half3 reflectVec = reflect(-viewDirWS, normalWS);
                half perceptualRoughness = 1.0h - effectiveSmoothness;
                half3 envReflection = GlossyEnvironmentReflection(reflectVec, perceptualRoughness, 1.0h);

                // Opasitas meningkat pada buih dan sudut pandang landai (Fresnel)
                half baseAlpha = saturate(texAlpha * _BaseColor.a);
                half finalAlpha = saturate(baseAlpha + fresnel * _FresnelAlpha + foamMask * 0.28h);

                // Pelembutan tepi kiri-kanan untuk pita air terjun agar tidak tampak kaku seperti pita kertas
                if (_EdgeFade > 0.001h)
                {
                    half edgeL = smoothstep(0.0h, _EdgeFade, (half)input.rawUV.x);
                    half edgeR = smoothstep(0.0h, _EdgeFade, 1.0h - (half)input.rawUV.x);
                    finalAlpha *= edgeL * edgeR;
                }

                // Siapkan InputData URP (tanpa menerima shadow untuk efisiensi mobile)
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.positionCS = input.positionCS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = viewDirWS;
                inputData.shadowCoord = float4(0, 0, 0, 0);
                inputData.shadowMask = half4(1, 1, 1, 1);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.bakedGI = SampleSHPixel(input.vertexSH, normalWS);

                #ifdef _ADDITIONAL_LIGHTS_VERTEX
                    inputData.fogCoord = InitializeInputDataFog(float4(input.positionWS, 1.0), input.fogAndVertexLight.x);
                    inputData.vertexLighting = input.fogAndVertexLight.yzw;
                #else
                    inputData.fogCoord = InitializeInputDataFog(float4(input.positionWS, 1.0), input.fogFactor);
                #endif

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = albedo;
                surfaceData.metallic = 0.0h;
                surfaceData.specular = half3(0.0h, 0.0h, 0.0h);
                surfaceData.smoothness = effectiveSmoothness;
                surfaceData.normalTS = normalTS;
                surfaceData.occlusion = 1.0h;
                surfaceData.alpha = finalAlpha;
                surfaceData.emission = envReflection * (fresnel * _ReflectionStrength * 0.55h)
                                     + weatherFoam * (foamMask * 0.08h);

                half4 color = UniversalFragmentPBR(inputData, surfaceData);
                color.rgb = MixFog(color.rgb, inputData.fogCoord);
                color.a = finalAlpha;

                return color;
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}
