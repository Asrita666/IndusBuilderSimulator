Shader "IndusBuilder/JungleGrassURP"
{
    Properties
    {
        _MainTex ("Grass Atlas", 2D) = "white" {}
        _BaseColor ("Root Color", Color) = (0.28, 0.38, 0.16, 1.0)
        _TipColor ("Tip Color", Color) = (0.68, 0.80, 0.32, 1.0)
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.34
        _WindSpeed ("Wind Speed", Float) = 1.65
        _WindStrength ("Wind Strength", Float) = 0.16
    }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "Queue"="AlphaTest" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float fogFactor : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _TipColor;
                float _Cutoff;
                float _WindSpeed;
                float _WindStrength;
            CBUFFER_END
            Varyings vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float swayMask = input.uv.y * input.uv.y;
                float wave = sin(_Time.y * _WindSpeed + posWS.x * 0.65 + posWS.z * 0.55) + cos(_Time.y * _WindSpeed * 1.6 + posWS.z * 0.9) * 0.35;
                posWS.x += wave * _WindStrength * swayMask;
                posWS.z += wave * _WindStrength * 0.55 * swayMask;
                o.positionWS = posWS;
                o.positionCS = TransformWorldToHClip(posWS);
                o.uv = input.uv;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                clip(tex.a - _Cutoff);
                half3 tint = lerp(_BaseColor.rgb, _TipColor.rgb, i.uv.y);
                half3 alb = tex.rgb * tint * 1.65h;
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half3 viewDir = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half backLit = pow(saturate(dot(viewDir, -mainLight.direction)), 3.0h) * 0.38h * i.uv.y;
                half ndotl = lerp(0.55h, 1.0h, i.uv.y);
                half3 lit = alb * (SampleSH(float3(0, 1, 0)) + mainLight.color * (ndotl * mainLight.shadowAttenuation + backLit) * 0.85h);
                lit = MixFog(lit, i.fogFactor);
                return half4(lit, 1.0h);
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
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _TipColor;
                float _Cutoff;
                float _WindSpeed;
                float _WindStrength;
            CBUFFER_END
            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings DepthVert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float swayMask = input.uv.y * input.uv.y;
                float wave = sin(_Time.y * _WindSpeed + posWS.x * 0.65 + posWS.z * 0.55);
                posWS.x += wave * _WindStrength * swayMask;
                o.positionCS = TransformWorldToHClip(posWS);
                o.uv = input.uv;
                return o;
            }
            half4 DepthFrag(Varyings i) : SV_Target
            {
                clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a - _Cutoff);
                return 0;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
