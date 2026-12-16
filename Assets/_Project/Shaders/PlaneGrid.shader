Shader "ARTD/PlaneGrid"
{
    Properties
    {
        _BaseColor ("Fill Color", Color) = (1, 1, 1, 0.06)
        _LineColor ("Line Color", Color) = (1, 1, 1, 0.55)
        _CellSize ("Cell Size (m)", Float) = 0.1
        _LineWidth ("Line Width (cell fraction)", Range(0.005, 0.3)) = 0.04
        _Visibility ("Visibility", Range(0, 1)) = 1
        _ShadowAlpha ("Shadow Strength", Range(0, 1)) = 0.55
        [IntRange] _StencilRef ("Stencil Ref (surface)", Range(1, 63)) = 1
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-10" "RenderPipeline" = "UniversalPipeline" }

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Stencil
            {
                Ref [_StencilRef]
                ReadMask 63
                WriteMask 63
                Comp NotEqual
                Pass Replace
            }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _LineColor;
                float _CellSize;
                float _LineWidth;
                float _Visibility;
                float _ShadowAlpha;
            CBUFFER_END

            float _ARTD_GridVisible;

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 grid : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };

            Varyings vert (Attributes input)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                float3 up = normalize(TransformObjectToWorldDir(float3(0, 1, 0)));
                float2 uv = abs(up.y) > 0.8 ? o.positionWS.xz : input.positionOS.xz;
                o.grid = uv / max(_CellSize, 0.001);
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float2 f = frac(i.grid);
                float2 d = min(f, 1.0 - f);
                float2 w = fwidth(i.grid);
                float2 l = 1.0 - smoothstep(_LineWidth * 0.5 - w, _LineWidth * 0.5 + w, d);
                float lineMask = max(l.x, l.y);

                half4 grid = lerp(_BaseColor, _LineColor, lineMask);
                grid.a *= _Visibility * saturate(_ARTD_GridVisible);

                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                half shadow = 1.0 - MainLightRealtimeShadow(shadowCoord);
                half shadowA = shadow * _ShadowAlpha * _Visibility;

                half a = shadowA + grid.a * (1.0 - shadowA);
                clip(a - 0.002);
                half3 rgb = (grid.rgb * grid.a * (1.0 - shadowA)) / max(a, 1e-4);
                return half4(rgb, a);
            }
            ENDHLSL
        }
    }
}
