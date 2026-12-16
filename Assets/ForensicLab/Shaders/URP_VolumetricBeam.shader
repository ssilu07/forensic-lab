Shader "ForensicLab/URP_VolumetricBeam"
{
    Properties
    {
        _BaseColor ("Beam Color", Color) = (0.45, 0.20, 1.0, 0.25)
        _Intensity ("Intensity", Range(0.0, 5.0)) = 1.4
        _FresnelPower ("Edge Softness (Fresnel)", Range(0.5, 6.0)) = 2.4
        _DistanceFade ("Distance Fade", Range(0.5, 4.0)) = 1.6
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent+10"
            "RenderPipeline" = "UniversalPipeline"
            "IgnoreProjector" = "True"
        }

        Blend SrcAlpha One
        ZWrite Off
        Cull Back

        Pass
        {
            Name "VolumetricBeam"
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 viewDirWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Intensity;
                half _FresnelPower;
                half _DistanceFade;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionHCS = posInputs.positionCS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.viewDirWS = GetWorldSpaceNormalizeViewDir(posInputs.positionWS);
                OUT.uv = IN.uv;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 N = normalize(IN.normalWS);
                float3 V = normalize(IN.viewDirWS);

                // Soften cone edges via view-aligned Fresnel
                half ndotv = saturate(abs(dot(N, V)));
                half edgeSoftness = pow(ndotv, _FresnelPower);

                // Smooth fade-in near lens (uv.y = 0) and fade-out toward beam tip (uv.y = 1)
                half nearFade = smoothstep(0.0, 0.08, IN.uv.y);
                half farFade = pow(saturate(1.0 - IN.uv.y), _DistanceFade);

                half alpha = _BaseColor.a * edgeSoftness * nearFade * farFade * _Intensity;
                half3 col = _BaseColor.rgb * _Intensity;
                return half4(col, saturate(alpha));
            }
            ENDHLSL
        }
    }
}
