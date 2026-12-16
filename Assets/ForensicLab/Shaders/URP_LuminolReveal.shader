Shader "ForensicLab/URP_LuminolReveal"
{
    Properties
    {
        _MainTex ("Stain Mask Texture", 2D) = "white" {}
        [HDR] _GlowColor ("Luminol Glow Color", Color) = (0.0, 0.941, 1.0, 1.0)
        _EmissionIntensity ("HDR Emission Intensity", Range(0.0, 10.0)) = 4.5
        _LuminolSprayed ("Luminol Sprayed", Range(0.0, 1.0)) = 0.0
        _UVActive ("UV Light Active", Range(0.0, 1.0)) = 0.0
        _LightPos ("UV Light World Position", Vector) = (0, 2, 0, 1)
        _LightDir ("UV Light Forward Vector", Vector) = (0, -1, 0, 0)
        _SpotAngle ("UV Spot Cone Angle", Range(1.0, 90.0)) = 28.0
        _Range ("UV Max Range", Range(0.5, 25.0)) = 12.0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back

        Pass
        {
            Name "LuminolChemiluminescence"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _GlowColor;
                half _EmissionIntensity;
                half _LuminolSprayed;
                half _UVActive;
                float4 _LightPos;
                float4 _LightDir;
                float _SpotAngle;
                float _Range;
            CBUFFER_END

            Varyings vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionHCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.uv = TRANSFORM_TEX(input.uv, _MainTex);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(input);

                half mask = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a;
                half gate = saturate(_LuminolSprayed) * saturate(_UVActive);

                // Vector from UV flashlight to surface fragment
                float3 toSurface = input.positionWS - _LightPos.xyz;
                float dist = length(toSurface);
                float3 dirToSurface = toSurface / max(dist, 0.0001);

                float3 lightForward = normalize(_LightDir.xyz);
                float cosAngle = dot(dirToSurface, lightForward);

                float halfConeRad = radians(_SpotAngle * 0.5);
                float cosOuter = cos(halfConeRad);
                float cosInner = cos(halfConeRad * 0.65);

                float coneAtten = smoothstep(cosOuter, cosInner, cosAngle);
                float distAtten = saturate(1.0 - (dist / max(_Range, 0.01)));
                distAtten = distAtten * distAtten;

                // Subtle chemiluminescence pulse
                half pulse = 0.92h + 0.08h * sin(_Time.y * 4.5h + input.uv.x * 6.0h);

                half revealAlpha = mask * gate * (half)(coneAtten * distAtten);

                // Invisible (alpha = 0) under normal room lighting or outside UV cone
                if (revealAlpha <= 0.005h)
                {
                    return half4(0, 0, 0, 0);
                }

                half3 hdrColor = _GlowColor.rgb * _EmissionIntensity * pulse;
                return half4(hdrColor, revealAlpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
