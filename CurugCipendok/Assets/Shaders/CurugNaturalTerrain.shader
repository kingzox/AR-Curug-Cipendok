Shader "Curug/NaturalTerrain"
{
    Properties
    {
        _BaseMap ("Ground Albedo", 2D) = "white" {}
        _BaseColor ("Base Color (Wetness)", Color) = (0.95, 1.0, 0.90, 1.0)
        [Normal] _BumpMap ("Ground Normal", 2D) = "bump" {}
        _BumpScale ("Normal Strength", Range(0, 2.5)) = 1.65
        _Smoothness ("Smoothness (Wetness)", Range(0, 1)) = 0.14
        _DetailScale ("Secondary Detail Scale", Float) = 2.63
        _SlopeMossColor ("Mossy Slope Tint", Color) = (0.64, 0.88, 0.50, 1.0)
        _CliffRockColor ("Steep Cliff Tint", Color) = (0.50, 0.48, 0.44, 1.0)
        _SlopeBlend ("Cliff Slope Blend", Range(0, 1)) = 0.68
        _ValleyAO ("Canyon & Valley Depth AO", Range(0, 1)) = 0.55
        _CavityAO ("Micro Cavity AO", Range(0, 1)) = 0.45
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex TerrainVert
            #pragma fragment TerrainFrag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);
            SAMPLER(sampler_BumpMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _SlopeMossColor;
                half4 _CliffRockColor;
                half _BumpScale;
                half _Smoothness;
                half _DetailScale;
                half _SlopeBlend;
                half _ValleyAO;
                half _CavityAO;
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
                float3 positionWS : TEXCOORD1;
                half3  normalWS   : TEXCOORD2;
                half4  tangentWS  : TEXCOORD3;
                half3  vertexSH   : TEXCOORD4;
                half   fogFactor  : TEXCOORD5;
                half   heightAO   : TEXCOORD7;
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    float4 shadowCoord : TEXCOORD6;
                #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings TerrainVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS, input.tangentOS);

                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.normalWS = normInputs.normalWS;

                // Analytical Canyon AO: dasar ngarai sungai & cekungan air terjun (Y=-36..30) jauh lebih teduh daripada puncak bukit (Y=140+)
                float hNorm = saturate((input.positionOS.y + 36.0) / 145.0);
                // Sisi ngarai dekat sungai (|X| < 45) mendapat bayangan ambien lebih dalam
                float gorgeMask = 1.0 - smoothstep(10.0, 75.0, abs(input.positionOS.x));
                float rawValleyAO = saturate(lerp(0.42, 1.05, pow(hNorm, 0.7)) - gorgeMask * (1.0 - hNorm) * 0.25);
                output.heightAO = (half)lerp(1.0, rawValleyAO, (float)_ValleyAO);

                real sign = input.tangentOS.w * GetOddNegativeScale();
                output.tangentWS = half4(normInputs.tangentWS.xyz, sign);
                output.vertexSH = SampleSHVertex(normInputs.normalWS);
                output.fogFactor = ComputeFogFactor(posInputs.positionCS.z);

                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    output.shadowCoord = GetShadowCoord(posInputs);
                #endif

                return output;
            }

            half4 TerrainFrag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                // Dual-scale rotated sampling untuk memecah pola tiling kotak di lereng luas
                float2 uv1 = input.uv;
                float2 uvRot = float2(uv1.x * 0.7986 - uv1.y * 0.6018, uv1.x * 0.6018 + uv1.y * 0.7986);
                float2 uv2 = uvRot * (float)_DetailScale + float2(0.37, 0.71);

                half3 col1 = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv1).rgb;
                half3 col2 = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv2).rgb;

                half macro = 0.5h + 0.5h * sin(uv1.x * 0.55h + cos(uv1.y * 0.47h) * 2.1h);
                half3 baseTex = lerp(col1, col2, lerp(0.35h, 0.65h, macro));

                half3 n1 = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv1), _BumpScale);
                half3 n2 = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uv2), _BumpScale * 0.70h);
                half3 normalTS = normalize(half3(n1.xy + n2.xy, max(0.001h, n1.z * n2.z)));

                half3 nWS = normalize(input.normalWS);
                half3 tWS = normalize(input.tangentWS.xyz);
                half3 bWS = input.tangentWS.w * cross(nWS, tWS);
                half3x3 tangentToWorld = half3x3(tWS, bWS, nWS);
                half3 normalWS = NormalizeNormalPerPixel(TransformTangentToWorld(normalTS, tangentToWorld));

                // Pemisahan warna tebing curam (batu gelap bertekstur) vs lereng landai (lumut/tanah subur)
                half upFactor = saturate(nWS.y);
                half cliffMask = smoothstep(0.48h, 0.85h, upFactor);
                half3 slopeTint = lerp(_CliffRockColor.rgb, _SlopeMossColor.rgb, cliffMask);
                half3 macroTint = lerp(half3(0.84h, 0.88h, 0.82h), half3(1.12h, 1.14h, 1.02h), macro);

                // Micro-Cavity AO dari detail tekstur + normal relief + Canyon Height AO
                half texLuma = dot(baseTex, half3(0.299h, 0.587h, 0.114h));
                half microCavity = lerp(1.0h, saturate(texLuma * 1.6h + 0.20h), _CavityAO);
                half slopeCrevice = lerp(0.72h, 1.0h, upFactor);
                half totalAO = saturate(input.heightAO * microCavity * slopeCrevice);

                half3 albedo = baseTex * lerp(half3(1.0h, 1.0h, 1.0h), slopeTint, _SlopeBlend) * macroTint * _BaseColor.rgb;
                albedo *= lerp(0.62h, 1.0h, totalAO);

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.positionCS = input.positionCS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                inputData.fogCoord = InitializeInputDataFog(float4(input.positionWS, 1.0), input.fogFactor);
                inputData.bakedGI = SampleSHPixel(input.vertexSH, normalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask = half4(1, 1, 1, 1);

                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    inputData.shadowCoord = input.shadowCoord;
                #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                    inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                #else
                    inputData.shadowCoord = float4(0, 0, 0, 0);
                #endif

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = albedo;
                surfaceData.metallic = 0.0h;
                surfaceData.specular = half3(0.0h, 0.0h, 0.0h);
                surfaceData.smoothness = _Smoothness;
                surfaceData.normalTS = normalTS;
                surfaceData.occlusion = totalAO;
                surfaceData.alpha = 1.0h;
                surfaceData.emission = half3(0.0h, 0.0h, 0.0h);

                half4 color = UniversalFragmentPBR(inputData, surfaceData);
                color.rgb = MixFog(color.rgb, inputData.fogCoord);
                color.a = 1.0h;
                return color;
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
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct ShadowAttributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct ShadowVaryings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            ShadowVaryings ShadowVert(ShadowAttributes input)
            {
                ShadowVaryings output = (ShadowVaryings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));
                output.positionCS = ApplyShadowClamping(positionCS);
                return output;
            }

            half4 ShadowFrag(ShadowVaryings input) : SV_TARGET
            {
                return 0;
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}
