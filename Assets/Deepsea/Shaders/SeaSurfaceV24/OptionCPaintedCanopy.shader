Shader "Deepsea/OptionCPaintedCanopy"
{
    Properties
    {
        [MainTexture] _BaseMap ("Painted canopy atlas", 2D) = "white" {}
        _Cutoff ("Contour cutoff", Range(0, 1)) = 0.40
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
        Cull Off
        ZWrite On

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            half _Cutoff;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float2 uv : TEXCOORD0;
            half4 color : COLOR;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float2 uv : TEXCOORD0;
            half fog : TEXCOORD1;
            half shade : TEXCOORD2;
        };

        Varyings Vert(Attributes input)
        {
            Varyings output;
            output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
            output.uv = input.uv;
            output.fog = ComputeFogFactor(output.positionCS.z);
            output.shade = input.color.r;
            return output;
        }

        half4 SampleCrown(float2 uv)
        {
            half4 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);
            clip(color.a - _Cutoff);
            return color;
        }
        ENDHLSL

        Pass
        {
            Name "PaintedCanopyForward"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog

            half4 Frag(Varyings input) : SV_Target
            {
                half3 paint = SampleCrown(input.uv).rgb;
                half3 sun = GetMainLight().color;
                half daylight = saturate(max(sun.r, max(sun.g, sun.b)));
                half3 tint = lerp(half3(.32, .48, .64), half3(1.03, 1.0, .98), daylight);
                return half4(MixFog(paint * tint * input.shade, input.fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "PaintedCanopyDepth"
            Tags { "LightMode"="DepthOnly" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Depth
            half4 Depth(Varyings input) : SV_Target
            {
                SampleCrown(input.uv);
                return 0;
            }
            ENDHLSL
        }
    }
}
