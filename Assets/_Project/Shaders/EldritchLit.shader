Shader "ARTD/EldritchLit"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.5, 0.5, 0.5, 1)
        _ShadowColor ("Shadow Tint", Color) = (0.1, 0.18, 0.16, 1)
        _RampSoftness ("Ramp Softness", Range(0.01, 1)) = 0.35
        _RampOffset ("Ramp Offset", Range(-1, 1)) = 0.05
        _RimColor ("Rim Color", Color) = (0.45, 0.75, 0.6, 1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 3.5
        _RimStrength ("Rim Strength", Range(0, 2)) = 0.55
        _GrimeStrength ("Grime Strength", Range(0, 1)) = 0.25
        _GrimeScale ("Grime Scale", Float) = 60
        _Desaturate ("Desaturate", Range(0, 1)) = 0.15
        _BumpStrength ("Micro Relief", Range(0, 3)) = 0.8
        _BumpScale ("Micro Relief Scale", Float) = 900
        _Gloss ("Gloss", Range(2, 256)) = 24
        _Specular ("Specular", Range(0, 2)) = 0.15
        _Iridescence ("Iridescence", Range(0, 2)) = 0
        _Wobble ("Wobble (object m)", Range(0, 0.004)) = 0
        _WobbleSpeed ("Wobble Speed", Float) = 2
        [HDR] _EmissionColor ("Emission", Color) = (0, 0, 0, 1)
        _EmissionPulse ("Emission Pulse (speed, amount)", Vector) = (0, 0, 0, 0)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "RenderPipeline" = "UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half4 _ShadowColor;
            half _RampSoftness;
            half _RampOffset;
            half4 _RimColor;
            half _RimPower;
            half _RimStrength;
            half _GrimeStrength;
            float _GrimeScale;
            half _Desaturate;
            half _BumpStrength;
            float _BumpScale;
            half _Gloss;
            half _Specular;
            half _Iridescence;
            float _Wobble;
            float _WobbleSpeed;
            half4 _EmissionColor;
            float4 _EmissionPulse;
        CBUFFER_END

        float3 Wobble(float3 positionOS, float3 normalOS)
        {
            if (_Wobble <= 0.0)
                return positionOS;
            float phase = dot(positionOS, float3(310.0, 230.0, 270.0));
            float w = sin(_Time.y * _WobbleSpeed + phase) * 0.6 + sin(_Time.y * _WobbleSpeed * 1.7 + phase * 1.9) * 0.4;
            return positionOS + normalOS * w * _Wobble;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #pragma multi_compile_instancing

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
                float3 positionOS : TEXCOORD2;
                half fogFactor : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float hash3(float3 p)
            {
                p = frac(p * 0.3183099 + 0.1);
                p *= 17.0;
                return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
            }

            float noise3(float3 x)
            {
                float3 i = floor(x);
                float3 f = frac(x);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(lerp(hash3(i + float3(0, 0, 0)), hash3(i + float3(1, 0, 0)), f.x),
                                 lerp(hash3(i + float3(0, 1, 0)), hash3(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(hash3(i + float3(0, 0, 1)), hash3(i + float3(1, 0, 1)), f.x),
                                 lerp(hash3(i + float3(0, 1, 1)), hash3(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }

            Varyings vert (Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                float3 posOS = Wobble(input.positionOS.xyz, input.normalOS);
                VertexPositionInputs pos = GetVertexPositionInputs(posOS);
                o.positionCS = pos.positionCS;
                o.positionWS = pos.positionWS;
                o.normalWS = TransformObjectToWorldNormal(input.normalOS);
                o.positionOS = posOS;
                o.fogFactor = ComputeFogFactor(pos.positionCS.z);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 n = normalize(i.normalWS);
                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));

                if (_BumpStrength > 0.0)
                {
                    float3 p = i.positionOS * _BumpScale;
                    float e = 0.35;
                    float h0 = noise3(p);
                    float3 grad = float3(noise3(p + float3(e, 0, 0)), noise3(p + float3(0, e, 0)), noise3(p + float3(0, 0, e))) - h0;
                    float3 gWS = TransformObjectToWorldDir(grad / e, false);
                    gWS -= n * dot(gWS, n);
                    n = normalize(n - gWS * _BumpStrength * 0.35);
                }

                half3 albedo = _BaseColor.rgb;
                half luma = dot(albedo, half3(0.299, 0.587, 0.114));
                albedo = lerp(albedo, luma.xxx, _Desaturate);

                float g = noise3(i.positionOS * _GrimeScale) * 0.65 + noise3(i.positionOS * _GrimeScale * 2.7) * 0.35;
                albedo *= lerp(1.0, 0.65 + 0.5 * g, _GrimeStrength);

                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light light = GetMainLight(shadowCoord);
                half ndl = dot(n, light.direction);
                half ramp = smoothstep(_RampOffset - _RampSoftness, _RampOffset + _RampSoftness, ndl);
                ramp *= lerp(0.25, 1.0, light.shadowAttenuation);

                half3 lit = albedo * light.color;
                half3 shade = albedo * _ShadowColor.rgb;
                half3 col = lerp(shade, lit, ramp);

                half3 ambient = SampleSH(n);
                col += albedo * ambient * 0.55;

                half3 h = normalize(light.direction + v);
                half spec = pow(saturate(dot(n, h)), _Gloss) * _Specular * ramp;
                col += light.color * spec;
                half fres = pow(saturate(1.0 - dot(n, v)), 2.0);
                col += SampleSH(reflect(-v, n)) * _Specular * 0.35 * (0.2 + fres);

                half rim = pow(saturate(1.0 - dot(n, v)), _RimPower) * _RimStrength;
                col += _RimColor.rgb * rim * (0.35 + 0.65 * saturate(luma * 2.0));

                if (_Iridescence > 0.0)
                {
                    half t = fres * 1.6 + dot(i.positionOS, float3(40.0, 25.0, 30.0));
                    half3 film = 0.5 + 0.5 * cos(6.2831 * (t + half3(0.0, 0.33, 0.67)));
                    col += film * fres * _Iridescence * 0.6;
                }

                half pulse = 1.0 + sin(_Time.y * _EmissionPulse.x) * _EmissionPulse.y;
                col += _EmissionColor.rgb * pulse;

                col = MixFog(col, i.fogFactor);
                return half4(col, 1);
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
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings ShadowVert (Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                float3 posWS = TransformObjectToWorld(Wobble(input.positionOS.xyz, input.normalOS));
                float3 nWS = TransformObjectToWorldNormal(input.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                    float3 lightDir = normalize(_LightPosition - posWS);
                #else
                    float3 lightDir = _LightDirection;
                #endif
                float4 cs = TransformWorldToHClip(ApplyShadowBias(posWS, nWS, lightDir));
                #if UNITY_REVERSED_Z
                    cs.z = min(cs.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    cs.z = max(cs.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                o.positionCS = cs;
                return o;
            }

            half4 ShadowFrag (Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings DepthVert (Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                o.positionCS = TransformObjectToHClip(Wobble(input.positionOS.xyz, input.normalOS));
                return o;
            }

            half4 DepthFrag (Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
