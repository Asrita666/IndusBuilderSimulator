Shader "IndusBuilder/JungleGrassURP"
{
    Properties
    {
        _MainTex ("Grass Atlas", 2D) = "white" {}
        _BaseColor ("Root Color", Color) = (0.24, 0.27, 0.16, 1.0)
        _TipColor ("Tip Color", Color) = (0.46, 0.50, 0.27, 1.0)
        _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.32
        _WindSpeed ("Wind Speed", Float) = 1.35
        _WindStrength ("Wind Strength", Float) = 0.12
        _FadeStart ("Fade Start", Float) = 24.0
        _FadeEnd ("Fade End", Float) = 36.0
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
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float fogFactor : TEXCOORD2;
                float fade : TEXCOORD3;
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
                float _FadeStart;
                float _FadeEnd;
            CBUFFER_END
            Varyings vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 centerWS = TransformObjectToWorld(float3(0, 0, 0));
                float camDist = distance(centerWS, _WorldSpaceCameraPos);
                float fade = saturate(1.0 - (camDist - _FadeStart) / max(_FadeEnd - _FadeStart, 0.5));
                float3 posOS = input.positionOS.xyz;
                posOS.y *= fade;
                float3 posWS = TransformObjectToWorld(posOS);
                float swayMask = input.uv.y * input.uv.y * fade;
                float wave = sin(_Time.y * _WindSpeed + posWS.x * 0.55 + posWS.z * 0.45) + cos(_Time.y * _WindSpeed * 1.45 + posWS.z * 0.8) * 0.30;
                posWS.x += wave * _WindStrength * swayMask;
                posWS.z += wave * _WindStrength * 0.5 * swayMask;
                o.positionWS = posWS;
                o.positionCS = TransformWorldToHClip(posWS);
                o.uv = input.uv;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                o.fade = fade;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                if (i.fade <= 0.02) discard;
                half4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                clip(tex.a - _Cutoff);
                half3 tint = lerp(_BaseColor.rgb, _TipColor.rgb, i.uv.y);
                half3 alb = tex.rgb * tint * 1.85h;
                Light mainLight = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half3 viewDir = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half backLit = pow(saturate(dot(viewDir, -mainLight.direction)), 3.2h) * 0.24h * i.uv.y;
                half ndotl = saturate(dot(half3(0, 1, 0), mainLight.direction)) * 0.55h + 0.45h;
                half ao = lerp(0.55h, 1.0h, saturate(i.uv.y * 1.25h));
                half3 lit = alb * (SampleSH(float3(0, 1, 0)) + mainLight.color * (ndotl * mainLight.shadowAttenuation + backLit) * 0.78h) * ao;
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
                float _FadeStart;
                float _FadeEnd;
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
                float fade : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings DepthVert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 centerWS = TransformObjectToWorld(float3(0, 0, 0));
                float camDist = distance(centerWS, _WorldSpaceCameraPos);
                float fade = saturate(1.0 - (camDist - _FadeStart) / max(_FadeEnd - _FadeStart, 0.5));
                float3 posOS = input.positionOS.xyz;
                posOS.y *= fade;
                float3 posWS = TransformObjectToWorld(posOS);
                float swayMask = input.uv.y * input.uv.y * fade;
                float wave = sin(_Time.y * _WindSpeed + posWS.x * 0.55 + posWS.z * 0.45);
                posWS.x += wave * _WindStrength * swayMask;
                o.positionCS = TransformWorldToHClip(posWS);
                o.uv = input.uv;
                o.fade = fade;
                return o;
            }
            half4 DepthFrag(Varyings i) : SV_Target
            {
                if (i.fade <= 0.02) discard;
                clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a - _Cutoff);
                return 0;
            }
            ENDHLSL
        }
    }
    FallBack Off
}
