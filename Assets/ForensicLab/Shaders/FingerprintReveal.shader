Shader "ForensicLab/FingerprintReveal"
{
    Properties
    {
        _BaseColor ("Card Base Color", Color) = (0.88, 0.90, 0.93, 1)
        _PowderColor ("Magnetic Powder Color", Color) = (0.10, 0.12, 0.16, 1)
        _DustTint ("Dusted Card Tint", Color) = (0.72, 0.75, 0.80, 1)
        _MainTex ("Fingerprint Ridges", 2D) = "black" {}
        _MaskTex ("Brush Reveal Mask", 2D) = "black" {}
        _RevealAll ("Fallback Reveal", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 100

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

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

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            TEXTURE2D(_MaskTex);
            SAMPLER(sampler_MaskTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _PowderColor;
                half4 _DustTint;
                float4 _MainTex_ST;
                half _RevealAll;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionHCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.uv = TRANSFORM_TEX(IN.uv, _MainTex);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                half ridge = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.uv).r;
                half mask = saturate(max(SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, IN.uv).r, _RevealAll));

                half3 cardCol = lerp(_BaseColor.rgb, _DustTint.rgb, mask * 0.55h);
                half3 finalCol = lerp(cardCol, _PowderColor.rgb, ridge * mask);
                return half4(finalCol, 1.0h);
            }
            ENDHLSL
        }
    }
}
