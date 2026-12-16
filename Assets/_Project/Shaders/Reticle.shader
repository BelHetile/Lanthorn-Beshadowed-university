Shader "ARTD/Reticle"
{
    Properties
    {
        _Color ("Color", Color) = (1, 1, 1, 0.9)
        _Radius ("Ring Radius", Range(0, 0.5)) = 0.42
        _Thickness ("Ring Thickness", Range(0.005, 0.2)) = 0.05
        _DotRadius ("Center Dot Radius", Range(0, 0.2)) = 0.04
        _PulseSpeed ("Pulse Speed", Float) = 2.5
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Radius;
                float _Thickness;
                float _DotRadius;
                float _PulseSpeed;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings vert (Attributes input)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.uv = input.uv;
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float r = length(i.uv - 0.5);
                float aa = fwidth(r) * 1.5;

                float pulse = 0.5 + 0.5 * sin(_Time.y * _PulseSpeed);
                float ringR = _Radius * (0.92 + 0.08 * pulse);
                float ring = 1.0 - smoothstep(_Thickness * 0.5 - aa, _Thickness * 0.5 + aa, abs(r - ringR));
                float centerDot = 1.0 - smoothstep(_DotRadius - aa, _DotRadius + aa, r);

                float fill = (1.0 - smoothstep(ringR - aa, ringR + aa, r)) * 0.15;

                float a = saturate(max(max(ring, centerDot), fill));
                return half4(_Color.rgb, _Color.a * a);
            }
            ENDHLSL
        }
    }
}
