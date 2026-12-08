Shader "Gurindam/VFX/SlashRibbon"
{
    Properties
    {
        _MaskTex ("Packed Mask (R:Shape G:Ramp B:Noise A:Edge)", 2D) = "white" {}
        [PerRendererData] _Progress ("Progress", Range(0, 1)) = 0.5
        [PerRendererData] _HdrMultiplier ("HDR Multiplier", Float) = 1.0

        _CoreColor ("Core Color", Color) = (0.06, 0.06, 0.08, 0.94)
        [HDR] _RimColor ("Rim Color (HDR)", Color) = (1.45, 1.52, 1.65, 1.0)

        _Cutoff ("Alpha Cutoff", Range(0.01, 0.99)) = 0.32
        _EdgeSoftness ("Edge Softness", Range(0.001, 0.25)) = 0.04
        _RimWidth ("Rim Width", Range(0.01, 0.5)) = 0.16

        _HeadSoftness ("Head Wipe Softness", Range(0.01, 0.5)) = 0.12
        _TailSoftness ("Tail Erode Softness", Range(0.01, 0.5)) = 0.18
        _NoiseStrength ("Tail Noise Strength", Range(0, 1)) = 0.45
        _NoiseScale ("Noise UV Scale", Vector) = (3.0, 1.5, 0, 0)
        _NoiseScroll ("Noise Scroll", Vector) = (-0.6, 0.0, 0, 0)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }

            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            TEXTURE2D(_MaskTex);
            SAMPLER(sampler_MaskTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MaskTex_ST;
                float _Progress;
                float _HdrMultiplier;
                half4 _CoreColor;
                half4 _RimColor;
                float _Cutoff;
                float _EdgeSoftness;
                float _RimWidth;
                float _HeadSoftness;
                float _TailSoftness;
                float _NoiseStrength;
                float4 _NoiseScale;
                float4 _NoiseScroll;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _MaskTex);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half4 maskSample = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, IN.uv);
                half shape = maskSample.r;
                half ramp = maskSample.g;
                half edge = maskSample.a;

                float2 noiseUv = frac(IN.uv * _NoiseScale.xy + _Progress * _NoiseScroll.xy);
                half noise = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, noiseUv).b;

                float headPos = lerp(0.0, 1.0 + _HeadSoftness, saturate(_Progress * 2.2));
                float headMask = 1.0 - smoothstep(headPos - _HeadSoftness, headPos, ramp);

                float tailStart = -(_NoiseStrength * 0.5 + _TailSoftness);
                float tailEnd = 1.0 + _NoiseStrength * 0.5 + _TailSoftness;
                float tailPos = lerp(tailStart, tailEnd, saturate((_Progress - 0.12) / 0.88));
                float erodedRamp = ramp - (noise - 0.5) * _NoiseStrength;
                float tailMask = smoothstep(tailPos - _TailSoftness, tailPos, erodedRamp);

                float combinedMask = shape * edge * headMask * tailMask;
                float alpha = smoothstep(_Cutoff - _EdgeSoftness, _Cutoff + _EdgeSoftness, combinedMask);
                float rimFactor = 1.0 - smoothstep(_Cutoff, _Cutoff + _RimWidth, combinedMask);

                half3 finalColor = lerp(_CoreColor.rgb, _RimColor.rgb * (half)_HdrMultiplier, (half)rimFactor);
                return half4(finalColor, (half)alpha * _CoreColor.a);
            }
            ENDHLSL
        }
    }
}
