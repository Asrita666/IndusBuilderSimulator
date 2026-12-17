Shader "IndusBuilder/VoxelTriplanarURP"
{
    Properties
    {
        _TexScale ("Macro Scale", Float) = 0.55
        _DetailScale ("Detail Scale", Float) = 2.10
        _DetailStrength ("Detail Strength", Range(0, 1)) = 0.42
        _BumpStrength ("Normal Strength", Range(0, 2)) = 1.25
        _UseVoxelClip ("Use Global Voxel Clip", Float) = 0.0
        _TopsoilAlbedo ("Topsoil Albedo", 2D) = "white" {}
        _TopsoilNormal ("Topsoil Normal", 2D) = "bump" {}
        _TopsoilRough ("Topsoil Roughness", 2D) = "gray" {}
        _RawClayAlbedo ("RawClay Albedo", 2D) = "white" {}
        _RawClayNormal ("RawClay Normal", 2D) = "bump" {}
        _RawClayRough ("RawClay Roughness", 2D) = "gray" {}
        _SandAlbedo ("Sand Albedo", 2D) = "white" {}
        _SandNormal ("Sand Normal", 2D) = "bump" {}
        _SandRough ("Sand Roughness", 2D) = "gray" {}
        _PlasteredAlbedo ("Plastered Albedo", 2D) = "white" {}
        _PlasteredNormal ("Plastered Normal", 2D) = "bump" {}
        _PlasteredRough ("Plastered Roughness", 2D) = "gray" {}
        _FiredAlbedo ("Fired Albedo", 2D) = "white" {}
        _FiredNormal ("Fired Normal", 2D) = "bump" {}
        _FiredRough ("Fired Roughness", 2D) = "gray" {}
        _BedrockAlbedo ("Bedrock Albedo", 2D) = "white" {}
        _BedrockNormal ("Bedrock Normal", 2D) = "bump" {}
        _BedrockRough ("Bedrock Roughness", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 color : COLOR;
                float2 uv0 : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 color : TEXCOORD2;
                float2 matUv : TEXCOORD3;
                float fogFactor : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };
            TEXTURE2D(_TopsoilAlbedo); SAMPLER(sampler_TopsoilAlbedo);
            TEXTURE2D(_TopsoilNormal);
            TEXTURE2D(_TopsoilRough);
            TEXTURE2D(_RawClayAlbedo);
            TEXTURE2D(_RawClayNormal);
            TEXTURE2D(_RawClayRough);
            TEXTURE2D(_SandAlbedo);
            TEXTURE2D(_SandNormal);
            TEXTURE2D(_SandRough);
            TEXTURE2D(_PlasteredAlbedo);
            TEXTURE2D(_PlasteredNormal);
            TEXTURE2D(_PlasteredRough);
            TEXTURE2D(_FiredAlbedo);
            TEXTURE2D(_FiredNormal);
            TEXTURE2D(_FiredRough);
            TEXTURE2D(_BedrockAlbedo);
            TEXTURE2D(_BedrockNormal);
            TEXTURE2D(_BedrockRough);
            float4 _VoxelClipRect;
            CBUFFER_START(UnityPerMaterial)
                float _TexScale;
                float _DetailScale;
                float _DetailStrength;
                float _BumpStrength;
                float _UseVoxelClip;
            CBUFFER_END
            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);
                output.positionHCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = normInputs.normalWS;
                output.color = input.color;
                output.matUv = input.uv0;
                output.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }
            void ApplyGlobalClip(float3 posWS)
            {
                if (_UseVoxelClip > 0.5)
                {
                    if (posWS.x > _VoxelClipRect.x && posWS.x < _VoxelClipRect.z && posWS.z > _VoxelClipRect.y && posWS.z < _VoxelClipRect.w)
                    {
                        discard;
                    }
                }
            }
            half3 SampleTriplanarColorDual(TEXTURE2D_PARAM(tex, samp), float3 posWS, float3 blend)
            {
                half3 mx = SAMPLE_TEXTURE2D(tex, samp, posWS.zy * _TexScale).rgb;
                half3 my = SAMPLE_TEXTURE2D(tex, samp, posWS.xz * _TexScale).rgb;
                half3 mz = SAMPLE_TEXTURE2D(tex, samp, posWS.xy * _TexScale).rgb;
                half3 macro = mx * blend.x + my * blend.y + mz * blend.z;
                half3 dx = SAMPLE_TEXTURE2D(tex, samp, posWS.zy * _DetailScale + float2(0.37, 0.71)).rgb;
                half3 dy = SAMPLE_TEXTURE2D(tex, samp, posWS.xz * _DetailScale + float2(0.19, 0.53)).rgb;
                half3 dz = SAMPLE_TEXTURE2D(tex, samp, posWS.xy * _DetailScale + float2(0.61, 0.29)).rgb;
                half3 detail = dx * blend.x + dy * blend.y + dz * blend.z;
                half detailLuma = dot(detail, half3(0.299, 0.587, 0.114));
                half contrastMod = lerp(1.0, clamp(0.68 + (detailLuma - 0.42) * 1.45 + 0.32, 0.65, 1.32), _DetailStrength);
                return saturate(macro * contrastMod);
            }
            half SampleTriplanarGray(TEXTURE2D_PARAM(tex, samp), float3 posWS, float3 blend)
            {
                half cx = SAMPLE_TEXTURE2D(tex, samp, posWS.zy * _TexScale).r;
                half cy = SAMPLE_TEXTURE2D(tex, samp, posWS.xz * _TexScale).r;
                half cz = SAMPLE_TEXTURE2D(tex, samp, posWS.xy * _TexScale).r;
                return cx * blend.x + cy * blend.y + cz * blend.z;
            }
            half3 SampleTriplanarNormalDual(TEXTURE2D_PARAM(tex, samp), float3 posWS, float3 nWS, float3 blend)
            {
                half3 tnx = UnpackNormalScale(SAMPLE_TEXTURE2D(tex, samp, posWS.zy * _TexScale), _BumpStrength);
                half3 tny = UnpackNormalScale(SAMPLE_TEXTURE2D(tex, samp, posWS.xz * _TexScale), _BumpStrength);
                half3 tnz = UnpackNormalScale(SAMPLE_TEXTURE2D(tex, samp, posWS.xy * _TexScale), _BumpStrength);
                half3 dnx = UnpackNormalScale(SAMPLE_TEXTURE2D(tex, samp, posWS.zy * _DetailScale + float2(0.37, 0.71)), _BumpStrength * _DetailStrength);
                half3 dny = UnpackNormalScale(SAMPLE_TEXTURE2D(tex, samp, posWS.xz * _DetailScale + float2(0.19, 0.53)), _BumpStrength * _DetailStrength);
                half3 dnz = UnpackNormalScale(SAMPLE_TEXTURE2D(tex, samp, posWS.xy * _DetailScale + float2(0.61, 0.29)), _BumpStrength * _DetailStrength);
                tnx = normalize(tnx + dnx);
                tny = normalize(tny + dny);
                tnz = normalize(tnz + dnz);
                half3 nx = half3(0, tnx.y, tnx.x);
                half3 ny = half3(tny.x, 0, tny.y);
                half3 nz = half3(tnz.x, tnz.y, 0);
                return normalize(nWS + nx * blend.x + ny * blend.y + nz * blend.z);
            }
            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                ApplyGlobalClip(input.positionWS);
                float3 nWS = normalize(input.normalWS);
                float3 blend = abs(nWS);
                blend = pow(max(blend, 0.0001), 4.0);
                blend /= (blend.x + blend.y + blend.z);
                half w0 = input.color.r;
                half w1 = input.color.g;
                half w2 = input.color.b;
                half w3 = input.color.a;
                half wSand = saturate(input.matUv.x);
                half wBed = saturate(input.matUv.y);
                half cutMask = smoothstep(0.75, 0.35, abs(nWS.y));
                half shiftClay = w0 * cutMask * 0.85;
                w0 -= shiftClay;
                w1 += shiftClay;
                half wSum = max(w0 + w1 + w2 + w3 + wSand + wBed, 0.0001);
                w0 /= wSum; w1 /= wSum; w2 /= wSum; w3 /= wSum; wSand /= wSum; wBed /= wSum;
                half3 alb = 0;
                half rough = 0;
                half3 bumpN = 0;
                if (w0 > 0.001)
                {
                    alb += SampleTriplanarColorDual(TEXTURE2D_ARGS(_TopsoilAlbedo, sampler_TopsoilAlbedo), input.positionWS, blend) * w0;
                    rough += SampleTriplanarGray(TEXTURE2D_ARGS(_TopsoilRough, sampler_TopsoilAlbedo), input.positionWS, blend) * w0;
                    bumpN += SampleTriplanarNormalDual(TEXTURE2D_ARGS(_TopsoilNormal, sampler_TopsoilAlbedo), input.positionWS, nWS, blend) * w0;
                }
                if (w1 > 0.001)
                {
                    alb += SampleTriplanarColorDual(TEXTURE2D_ARGS(_RawClayAlbedo, sampler_TopsoilAlbedo), input.positionWS, blend) * w1;
                    rough += SampleTriplanarGray(TEXTURE2D_ARGS(_RawClayRough, sampler_TopsoilAlbedo), input.positionWS, blend) * w1;
                    bumpN += SampleTriplanarNormalDual(TEXTURE2D_ARGS(_RawClayNormal, sampler_TopsoilAlbedo), input.positionWS, nWS, blend) * w1;
                }
                if (w2 > 0.001)
                {
                    alb += SampleTriplanarColorDual(TEXTURE2D_ARGS(_PlasteredAlbedo, sampler_TopsoilAlbedo), input.positionWS, blend) * w2;
                    rough += SampleTriplanarGray(TEXTURE2D_ARGS(_PlasteredRough, sampler_TopsoilAlbedo), input.positionWS, blend) * w2;
                    bumpN += SampleTriplanarNormalDual(TEXTURE2D_ARGS(_PlasteredNormal, sampler_TopsoilAlbedo), input.positionWS, nWS, blend) * w2;
                }
                if (w3 > 0.001)
                {
                    alb += SampleTriplanarColorDual(TEXTURE2D_ARGS(_FiredAlbedo, sampler_TopsoilAlbedo), input.positionWS, blend) * w3;
                    rough += SampleTriplanarGray(TEXTURE2D_ARGS(_FiredRough, sampler_TopsoilAlbedo), input.positionWS, blend) * w3;
                    bumpN += SampleTriplanarNormalDual(TEXTURE2D_ARGS(_FiredNormal, sampler_TopsoilAlbedo), input.positionWS, nWS, blend) * w3;
                }
                if (wSand > 0.001)
                {
                    alb += SampleTriplanarColorDual(TEXTURE2D_ARGS(_SandAlbedo, sampler_TopsoilAlbedo), input.positionWS, blend) * wSand;
                    rough += SampleTriplanarGray(TEXTURE2D_ARGS(_SandRough, sampler_TopsoilAlbedo), input.positionWS, blend) * wSand;
                    bumpN += SampleTriplanarNormalDual(TEXTURE2D_ARGS(_SandNormal, sampler_TopsoilAlbedo), input.positionWS, nWS, blend) * wSand;
                }
                if (wBed > 0.001)
                {
                    alb += SampleTriplanarColorDual(TEXTURE2D_ARGS(_BedrockAlbedo, sampler_TopsoilAlbedo), input.positionWS, blend) * wBed;
                    rough += SampleTriplanarGray(TEXTURE2D_ARGS(_BedrockRough, sampler_TopsoilAlbedo), input.positionWS, blend) * wBed;
                    bumpN += SampleTriplanarNormalDual(TEXTURE2D_ARGS(_BedrockNormal, sampler_TopsoilAlbedo), input.positionWS, nWS, blend) * wBed;
                }
                bumpN = normalize(bumpN);
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalWS = bumpN;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                inputData.bakedGI = SampleSH(bumpN);
                inputData.fogCoord = input.fogFactor;
                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo = alb;
                surfaceData.metallic = 0.0h;
                surfaceData.smoothness = saturate(1.0h - rough);
                surfaceData.normalTS = half3(0, 0, 1);
                surfaceData.occlusion = 1.0h;
                surfaceData.alpha = 1.0h;
                half4 col = UniversalFragmentPBR(inputData, surfaceData);
                col.rgb = MixFog(col.rgb, input.fogFactor);
                return col;
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 _VoxelClipRect;
            CBUFFER_START(UnityPerMaterial)
                float _TexScale;
                float _DetailScale;
                float _DetailStrength;
                float _BumpStrength;
                float _UseVoxelClip;
            CBUFFER_END
            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings ShadowVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normWS = TransformObjectToWorldNormal(input.normalOS);
                output.positionWS = posWS;
                output.positionCS = TransformWorldToHClip(ApplyShadowBias(posWS, normWS, _LightDirection));
                return output;
            }
            half4 ShadowFrag(Varyings input) : SV_Target
            {
                if (_UseVoxelClip > 0.5)
                {
                    if (input.positionWS.x > _VoxelClipRect.x && input.positionWS.x < _VoxelClipRect.z && input.positionWS.z > _VoxelClipRect.y && input.positionWS.z < _VoxelClipRect.w)
                    {
                        discard;
                    }
                }
                return 0;
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _VoxelClipRect;
            CBUFFER_START(UnityPerMaterial)
                float _TexScale;
                float _DetailScale;
                float _DetailStrength;
                float _BumpStrength;
                float _UseVoxelClip;
            CBUFFER_END
            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings DepthVert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }
            half4 DepthFrag(Varyings input) : SV_Target
            {
                if (_UseVoxelClip > 0.5)
                {
                    if (input.positionWS.x > _VoxelClipRect.x && input.positionWS.x < _VoxelClipRect.z && input.positionWS.z > _VoxelClipRect.y && input.positionWS.z < _VoxelClipRect.w)
                    {
                        discard;
                    }
                }
                return 0;
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
