Shader "IndusBuilder/JungleWaterURP"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.14, 0.44, 0.40, 1.0)
        _DeepColor ("Deep Color", Color) = (0.04, 0.16, 0.19, 1.0)
        _FoamColor ("Foam Color", Color) = (0.90, 0.96, 0.94, 0.85)
        _WaveSpeed ("Wave Speed", Float) = 1.6
        _WaveAmp ("Wave Amplitude", Float) = 0.015
        _WaveFreq ("Wave Frequency", Float) = 2.6
        _FlowSpeed ("Flow Speed", Float) = 0.42
        _FoamDepth ("Foam Depth", Float) = 0.30
        _DepthFade ("Depth Fade", Float) = 1.40
        _RefractionStrength ("Refraction Strength", Float) = 0.032
        _CausticStrength ("Caustic Strength", Float) = 0.35
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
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
                float3 normalWS : TEXCOORD1;
                float4 screenPos : TEXCOORD2;
                float fogFactor : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };
            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _FoamColor;
                float _WaveSpeed;
                float _WaveAmp;
                float _WaveFreq;
                float _FlowSpeed;
                float _FoamDepth;
                float _DepthFade;
                float _RefractionStrength;
                float _CausticStrength;
            CBUFFER_END
            float CausticPattern(float2 uv, float t)
            {
                float2 p1 = uv * 2.1 + float2(t * 0.35, -t * 0.22);
                float2 p2 = float2(uv.x * 1.45 - uv.y * 1.85, uv.x * 1.85 + uv.y * 1.45) - float2(t * 0.28, t * 0.19);
                float a = sin(p1.x + sin(p1.y * 1.7 + t * 0.6)) * cos(p1.y - cos(p1.x * 1.3 - t * 0.5));
                float b = sin(p2.x + cos(p2.y * 1.5 - t * 0.7)) * cos(p2.y + sin(p2.x * 1.2 + t * 0.4));
                return pow(saturate(1.0 - abs(a - b) * 1.15), 5.0);
            }
            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float t = _Time.y * _WaveSpeed;
                float w = (sin(posWS.x * _WaveFreq * 0.8 + posWS.z * 0.6 + t) * 0.6 + cos(posWS.x * 1.3 - posWS.z * _WaveFreq * 0.7 + t * 0.9) * 0.4) * _WaveAmp;
                posWS.y += w;
                output.positionWS = posWS;
                output.positionCS = TransformWorldToHClip(posWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.screenPos = ComputeScreenPos(output.positionCS);
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }
            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float t = _Time.y;
                float2 wp = input.positionWS.xz;
                float2 uv1 = wp * 0.58 + float2(t * _FlowSpeed, t * _FlowSpeed * 0.17);
                float2 uv2 = float2(wp.x * 0.78 - wp.y * 0.62, wp.x * 0.62 + wp.y * 0.78) * 1.15 - float2(t * _FlowSpeed * 0.24, t * _FlowSpeed * 0.48);
                float rx = (sin(uv1.x * 3.9 + sin(uv1.y * 2.8)) + cos(uv2.x * 5.7 + sin(uv2.y * 3.2))) * 0.042;
                float rz = (cos(uv1.y * 4.3 + cos(uv1.x * 2.5)) + sin(uv2.y * 5.1 + cos(uv2.x * 3.6))) * 0.042;
                float3 nWS = normalize(input.normalWS + float3(rx, 0.0, rz));
                float2 screenUV = UnityStereoTransformScreenSpaceTex(input.screenPos.xy / max(input.screenPos.w, 0.0001));
                float rawDepth = SampleSceneDepth(screenUV);
                float sceneEyeDepth = LinearEyeDepth(rawDepth, _ZBufferParams);
                float waterEyeDepth = input.screenPos.w;
                float depthDiff = max(0.0, sceneEyeDepth - waterEyeDepth);
                float2 refractOffset = nWS.xz * _RefractionStrength * saturate(depthDiff * 1.6);
                float2 refrUV = clamp(screenUV + refractOffset, 0.002, 0.998);
                half3 sceneCol = SampleSceneColor(refrUV);
                float depthAbs = 1.0 - exp(-depthDiff / max(_DepthFade, 0.1));
                half3 tintCol = lerp(_ShallowColor.rgb, _DeepColor.rgb, depthAbs);
                float caust = (CausticPattern(uv1, t) + CausticPattern(uv2 * 0.9, -t * 0.65)) * 0.5;
                sceneCol += caust * _CausticStrength * (1.0 - depthAbs * 0.85) * saturate(depthDiff * 3.5) * half3(0.75, 0.96, 0.88);
                half3 underWater = lerp(sceneCol * lerp(half3(1, 1, 1), _ShallowColor.rgb * 1.55h, 0.38h), tintCol, saturate(depthAbs * 0.86));
                float3 viewDir = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float fresnel = pow(1.0 - saturate(dot(nWS, viewDir)), 4.2);
                float3 reflVec = reflect(-viewDir, nWS);
                half3 skyRefl = GlossyEnvironmentReflection(reflVec, 0.14h, 1.0h);
                Light mainLight = GetMainLight();
                float3 halfVec = normalize(mainLight.direction + viewDir);
                float spec = pow(saturate(dot(nWS, halfVec)), 190.0) * 1.45;
                half3 col = lerp(underWater, skyRefl, saturate(fresnel * 0.45 + 0.05)) + mainLight.color * spec;
                float foamNoise = sin(uv1.x * 8.5 + cos(uv2.y * 6.5)) * 0.5 + 0.5;
                float edgeFoam = saturate(1.0 - depthDiff / max(_FoamDepth, 0.02)) * smoothstep(0.28, 0.82, foamNoise + 0.25);
                col = lerp(col, _FoamColor.rgb, edgeFoam * _FoamColor.a * 0.85);
                half alpha = saturate(max(0.22h + depthAbs * 0.72h + fresnel * 0.14h, edgeFoam * _FoamColor.a));
                col = MixFog(col, input.fogFactor);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
}
