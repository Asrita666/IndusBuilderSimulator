Shader "IndusBuilder/JungleWaterURP"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.20, 0.56, 0.53, 0.62)
        _DeepColor ("Deep Color", Color) = (0.07, 0.25, 0.28, 0.92)
        _FoamColor ("Foam Color", Color) = (0.88, 0.95, 0.93, 0.85)
        _WaveSpeed ("Wave Speed", Float) = 1.6
        _WaveAmp ("Wave Amplitude", Float) = 0.014
        _WaveFreq ("Wave Frequency", Float) = 3.2
        _FlowSpeed ("Flow Speed", Float) = 0.35
        _FoamDepth ("Foam Depth", Float) = 0.28
        _DepthFade ("Depth Fade", Float) = 1.35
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
            CBUFFER_END
            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float t = _Time.y * _WaveSpeed;
                float w = sin(posWS.x * _WaveFreq + t) * cos(posWS.z * _WaveFreq * 0.85 + t * 1.1) * _WaveAmp;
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
                float2 uv1 = input.positionWS.xz * 0.65 + float2(_Time.y * _FlowSpeed, _Time.y * _FlowSpeed * 0.3);
                float2 uv2 = input.positionWS.xz * 1.35 - float2(_Time.y * _FlowSpeed * 0.4, _Time.y * _FlowSpeed * 0.7);
                float rippleX = (cos(uv1.x * 6.0) + sin(uv2.x * 9.0)) * 0.065;
                float rippleZ = (sin(uv1.y * 6.5) + cos(uv2.y * 8.5)) * 0.065;
                float3 nWS = normalize(input.normalWS + float3(rippleX, 0.0, rippleZ));
                float2 screenUV = input.screenPos.xy / max(input.screenPos.w, 0.0001);
                float rawDepth = SampleSceneDepth(screenUV);
                float sceneEyeDepth = LinearEyeDepth(rawDepth, _ZBufferParams);
                float waterEyeDepth = input.screenPos.w;
                float depthDiff = max(0.0, sceneEyeDepth - waterEyeDepth);
                float depthFactor = saturate(depthDiff / max(_DepthFade, 0.05));
                float foamNoise = sin(uv1.x * 11.0 + uv2.y * 8.0) * 0.5 + 0.5;
                float foamMask = saturate(1.0 - depthDiff / max(_FoamDepth, 0.02)) * smoothstep(0.25, 0.75, foamNoise + 0.35);
                float3 viewDir = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float fresnel = pow(1.0 - saturate(dot(nWS, viewDir)), 3.2);
                Light mainLight = GetMainLight();
                float ndotl = saturate(dot(nWS, mainLight.direction));
                float3 halfVec = normalize(mainLight.direction + viewDir);
                float spec = pow(saturate(dot(nWS, halfVec)), 110.0) * 1.05;
                half4 waterCol = lerp(_ShallowColor, _DeepColor, saturate(depthFactor * 0.8 + fresnel * 0.35));
                half3 lit = waterCol.rgb * (SampleSH(nWS) + mainLight.color * ndotl * 0.85) + mainLight.color * spec;
                lit = lerp(lit, _FoamColor.rgb, foamMask * _FoamColor.a);
                half alpha = saturate(max(waterCol.a + fresnel * 0.18, foamMask * _FoamColor.a));
                lit = MixFog(lit, input.fogFactor);
                return half4(lit, alpha);
            }
            ENDHLSL
        }
    }
}
