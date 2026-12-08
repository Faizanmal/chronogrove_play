Shader "Chronogrove/SkyBackdrop"
{
    Properties
    {
        _ZenithColor ("Sky Zenith Color", Color) = (0.24, 0.56, 0.80, 1.0)
        _MidSkyColor ("Mid Sky Color", Color) = (0.50, 0.78, 0.92, 1.0)
        _HorizonColor ("Warm Horizon Color", Color) = (0.97, 0.90, 0.77, 1.0)
        _LowerMistColor ("Lower Cloud Mist Color", Color) = (0.76, 0.85, 0.92, 1.0)
        _SunDirection ("Sun Direction", Vector) = (0.45, 0.65, -0.60, 0.0)
        _SunGlowColor ("Sun Glow Color", Color) = (1.0, 0.95, 0.80, 1.0)
        _SunGlowStrength ("Sun Glow Strength", Range(0.0, 1.0)) = 0.28
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Background"
        }
        Cull Front
        ZWrite Off

        Pass
        {
            Name "SkyBackdropForward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dirOS      : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _ZenithColor;
                half4 _MidSkyColor;
                half4 _HorizonColor;
                half4 _LowerMistColor;
                float4 _SunDirection;
                half4 _SunGlowColor;
                half _SunGlowStrength;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.dirOS = normalize(IN.positionOS.xyz);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 d = normalize(IN.dirOS);
                float h = d.y;

                // Smooth 3-band sunlit archipelago sky gradient
                half3 upper = lerp(_HorizonColor.rgb, _MidSkyColor.rgb, saturate(h * 2.4));
                upper = lerp(upper, _ZenithColor.rgb, saturate((h - 0.22) * 1.45));
                half3 sky = lerp(_LowerMistColor.rgb, upper, smoothstep(-0.32, 0.05, h));

                // Soft atmospheric sun halo
                float3 sunDir = normalize(_SunDirection.xyz);
                half sunDot = saturate(dot(d, sunDir));
                half halo = pow(sunDot, 10.0) * _SunGlowStrength;
                sky += _SunGlowColor.rgb * halo;

                return half4(sky, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Unlit"
}
