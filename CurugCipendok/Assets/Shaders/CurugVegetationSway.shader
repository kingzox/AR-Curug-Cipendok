Shader "Curug/VegetationSway"
{
    Properties
    {
        _BaseMap ("Albedo (RGBA)", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        [Normal] _BumpMap ("Normal Map (Opsional)", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Range(0, 2)) = 1.0
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.5
        _Smoothness ("Smoothness", Range(0, 1)) = 0.16
        _UpNormalBlend ("Upward Canopy Normal Blend", Range(0, 1)) = 0.30
        _Translucency ("Sunlit Leaf Translucency", Range(0, 1)) = 0.26
        _GreenBoost ("Tropical Foliage Green Lift", Range(0, 1)) = 0.0
        _BaseAO ("Root-to-Crown Contact AO", Range(0, 0.85)) = 0.62
        _SwayAmount ("Sway Amount", Range(0, 1)) = 0.2
        _SwayHeight ("Sway Height (Object Space)", Float) = 5.0
        _SwayFrequency ("Sway Frequency", Float) = 1.8
        [Enum(ObjectY,0,UV_Y,1,VertexColorR,2)] _SwayMaskMode ("Sway Mask Mode", Float) = 0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "TransparentCutout"
            "Queue" = "AlphaTest"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        TEXTURE2D(_BumpMap);
        SAMPLER(sampler_BumpMap);

        // Global float dikendalikan oleh CurugWindController.cs (DI LUAR UnityPerMaterial agar SRP Batcher aman)
        float _CurugWindStrength;

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _BumpScale;
            half _Cutoff;
            half _Smoothness;
            half _UpNormalBlend;
            half _Translucency;
            half _GreenBoost;
            half _BaseAO;
            half _SwayAmount;
            half _SwayHeight;
            half _SwayFrequency;
            half _SwayMaskMode;
        CBUFFER_END

        float ComputeHeightFactor(float3 positionOS, float2 uv, half4 vertexColor)
        {
            if (_SwayMaskMode > 1.5h) return vertexColor.r;
            if (_SwayMaskMode > 0.5h) return saturate(uv.y);
            return saturate(positionOS.y / max(0.01, (float)_SwayHeight));
        }

        // Fungsi goyangan angin bersama untuk ForwardLit dan ShadowCaster agar bayangan ikut bergoyang
        float3 ApplyVegetationSway(float3 positionOS, float2 uv, half4 vertexColor)
        {
            float wind = max(0.0, _CurugWindStrength);
            float h = ComputeHeightFactor(positionOS, uv, vertexColor);
            float mask = h * h;

            float3 rootPosWS = unity_ObjectToWorld._m03_m13_m23;
            float phase = dot(positionOS.xz, float2(0.17, 0.23)) + dot(rootPosWS.xz, float2(0.5, 0.7));
            float t = _Time.y * (float)_SwayFrequency + phase;

            float gust = sin(t) + 0.35 * sin(t * 2.3 + 1.1);
            float amp = (float)_SwayAmount * wind * mask;

            positionOS.x += gust * amp;
            positionOS.z += cos(t * 0.85 + phase) * amp * 0.6;
            return positionOS;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            Cull Off
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex VegVert
            #pragma fragment VegFrag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Packing.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;
                float2 uv         : TEXCOORD0;
                half4  color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                float2 uv          : TEXCOORD0;
                float3 positionWS  : TEXCOORD1;
                half3  normalWS    : TEXCOORD2;
                half4  tangentWS   : TEXCOORD3;
                half3  vertexSH    : TEXCOORD4;
                half   fogFactor   : TEXCOORD5;
                half   foliageAO   : TEXCOORD7;
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    float4 shadowCoord : TEXCOORD6;
                #endif
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings VegVert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 swayedOS = ApplyVegetationSway(input.positionOS.xyz, input.uv, input.color);
                VertexPositionInputs posInputs = GetVertexPositionInputs(swayedOS);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS, input.tangentOS);

                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.normalWS = normInputs.normalWS;

                // Root-to-crown Contact AO: pangkal pohon/pakis/rumput jauh lebih gelap (tertanam di tanah), puncak cerah kena matahari
                float h = ComputeHeightFactor(input.positionOS.xyz, input.uv, input.color);
                output.foliageAO = (half)lerp(1.0 - (float)_BaseAO, 1.08, smoothstep(0.0, 0.72, h));

                real sign = input.tangentOS.w * GetOddNegativeScale();
                output.tangentWS = half4(normInputs.tangentWS.xyz, sign);
                output.vertexSH = SampleSHVertex(normalize(lerp(normInputs.normalWS, float3(0, 1, 0), (float)_UpNormalBlend)));
                output.fogFactor = ComputeFogFactor(posInputs.positionCS.z);

                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    output.shadowCoord = GetShadowCoord(posInputs);
                #endif

                return output;
            }

            half4 VegFrag(Varyings input, bool isFrontFace : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                half alpha = tex.a * _BaseColor.a;
                clip(alpha - _Cutoff);

                half3 normalTS = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv), _BumpScale);
                half3 nWS = normalize(input.normalWS);
                half3 tWS = normalize(input.tangentWS.xyz);
                half3 bWS = input.tangentWS.w * cross(nWS, tWS);
                half3x3 tangentToWorld = half3x3(tWS, bWS, nWS);

                half3 normalWS = NormalizeNormalPerPixel(TransformTangentToWorld(normalTS, tangentToWorld));
                normalWS = isFrontFace ? normalWS : -normalWS;

                // Blend sebagian kecil ke atas agar sisi teduh tetap berbayang 3D (tidak datar seragam)
                normalWS = normalize(lerp(normalWS, half3(0.0h, 1.0h, 0.0h), _UpNormalBlend));

                half3 rawCol = tex.rgb;
                if (_GreenBoost > 0.001h)
                {
                    half luma = dot(rawCol, half3(0.299h, 0.587h, 0.114h));
                    half3 lushGreen = half3(luma * 0.44h, luma * 1.12h, luma * 0.34h);
                    half foliageFactor = saturate((rawCol.g + rawCol.r * 0.5h) * 2.2h) * _GreenBoost;
                    rawCol = lerp(rawCol, lushGreen, foliageFactor);
                }

                // Variasi tonal per rumpun/pohon + Root-to-Crown Contact AO
                half varNoise = frac(sin(dot(floor(input.positionWS.xz * 22.0), float2(12.9898, 78.233))) * 43758.5453);
                half ao = saturate(input.foliageAO);
                half3 albedo = rawCol * _BaseColor.rgb * lerp(0.84h, 1.12h, varNoise) * lerp(0.48h, 1.05h, ao);

                half3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.positionCS = input.positionCS;
                inputData.normalWS = normalWS;
                inputData.viewDirectionWS = viewDirWS;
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

                // Subsurface translucency hanya menyala di bagian tajuk yang terkena matahari (dimodulasi shadow & AO)
                Light mainLight = GetMainLight(inputData.shadowCoord);
                half sunVis = mainLight.shadowAttenuation * ao;
                half backLit = pow(saturate(dot(viewDirWS, -mainLight.direction + normalWS * 0.30h)), 3.0h);
                half3 sssEmission = albedo * mainLight.color * (backLit * 0.55h * _Translucency * sunVis);

                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = albedo;
                surfaceData.metallic = 0.0h;
                surfaceData.specular = half3(0.0h, 0.0h, 0.0h);
                surfaceData.smoothness = _Smoothness;
                surfaceData.normalTS = normalTS;
                surfaceData.occlusion = ao;
                surfaceData.alpha = 1.0h;
                surfaceData.emission = sssEmission;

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
            Cull Off

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct ShadowAttributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                half4  color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct ShadowVaryings
            {
                float4 positionCS : SV_POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            ShadowVaryings ShadowVert(ShadowAttributes input)
            {
                ShadowVaryings output = (ShadowVaryings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                float3 swayedOS = ApplyVegetationSway(input.positionOS.xyz, input.uv, input.color);
                float3 positionWS = TransformObjectToWorld(swayedOS);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);

                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection));
                output.positionCS = ApplyShadowClamping(positionCS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 ShadowFrag(ShadowVaryings input) : SV_TARGET
            {
                UNITY_SETUP_INSTANCE_ID(input);
                half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a * _BaseColor.a;
                clip(alpha - _Cutoff);
                return 0;
            }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}
