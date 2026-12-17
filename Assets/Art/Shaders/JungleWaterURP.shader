Shader "IndusBuilder/JungleWaterURP"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.176, 0.49, 0.482, 0.72)
        _DeepColor ("Deep Color", Color) = (0.10, 0.30, 0.32, 0.88)
        _WaveSpeed ("Wave Speed", Float) = 1.4
        _WaveAmp ("Wave Amplitude", Float) = 0.015
        _WaveFreq ("Wave Frequency", Float) = 3.5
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
                float fogFactor : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };
            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                float _WaveSpeed;
                float _WaveAmp;
                float _WaveFreq;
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
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }
            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float t = _Time.y * _WaveSpeed;
                float rippleX = cos(input.positionWS.x * _WaveFreq * 1.7 + t) * 0.08;
                float rippleZ = sin(input.positionWS.z * _WaveFreq * 1.9 + t * 1.2) * 0.08;
                float3 nWS = normalize(input.normalWS + float3(rippleX, 0.0, rippleZ));
                float3 viewDir = GetWorldSpaceNormalizeViewDir(input.positionWS);
                float fresnel = pow(1.0 - saturate(dot(nWS, viewDir)), 3.0);
                Light mainLight = GetMainLight();
                float ndotl = saturate(dot(nWS, mainLight.direction));
                float3 halfVec = normalize(mainLight.direction + viewDir);
                float spec = pow(saturate(dot(nWS, halfVec)), 96.0) * 0.85;
                half4 baseCol = lerp(_ShallowColor, _DeepColor, fresnel * 0.75);
                half3 lit = baseCol.rgb * (SampleSH(nWS) + mainLight.color * ndotl * 0.85) + mainLight.color * spec;
                lit = MixFog(lit, input.fogFactor);
                return half4(lit, saturate(baseCol.a + fresnel * 0.2));
            }
            ENDHLSL
        }
    }
}
