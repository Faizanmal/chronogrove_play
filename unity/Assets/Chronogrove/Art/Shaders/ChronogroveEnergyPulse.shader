Shader "Chronogrove/EnergyPulse"
{
    Properties
    {
        _PoweredColor ("Powered Gold Color", Color) = (0.99, 0.76, 0.20, 1.0)
        _CoreColor ("Pulse Core Color", Color) = (1.0, 0.95, 0.65, 1.0)
        _BrownoutColor ("Brownout Warning Color", Color) = (0.96, 0.42, 0.18, 1.0)
        _InactiveColor ("Connected Unpowered Color", Color) = (0.42, 0.46, 0.52, 0.70)
        _PowerRatio ("Allocated Power Ratio (0..1)", Range(0.0, 1.0)) = 1.0
        _IsBrownout ("Brownout Flag (0 or 1)", Range(0.0, 1.0)) = 0.0
        _PulseSpeed ("Pulse Speed", Range(0.0, 6.0)) = 2.4
        _EmissionIntensity ("Emission Intensity", Range(0.0, 4.0)) = 1.8
        _ReducedMotion ("Reduced Motion (0 or 1)", Range(0.0, 1.0)) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry+10"
        }

        Pass
        {
            Name "EnergyPulseForward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv         : TEXCOORD1;
                float  fogFactor  : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(half4, _PoweredColor)
                UNITY_DEFINE_INSTANCED_PROP(half4, _CoreColor)
                UNITY_DEFINE_INSTANCED_PROP(half4, _BrownoutColor)
                UNITY_DEFINE_INSTANCED_PROP(half4, _InactiveColor)
                UNITY_DEFINE_INSTANCED_PROP(half, _PowerRatio)
                UNITY_DEFINE_INSTANCED_PROP(half, _IsBrownout)
                UNITY_DEFINE_INSTANCED_PROP(half, _PulseSpeed)
                UNITY_DEFINE_INSTANCED_PROP(half, _EmissionIntensity)
                UNITY_DEFINE_INSTANCED_PROP(half, _ReducedMotion)
            UNITY_INSTANCING_BUFFER_END(Props)

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.uv = IN.uv;
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                half4 poweredCol = UNITY_ACCESS_INSTANCED_PROP(Props, _PoweredColor);
                half4 coreCol = UNITY_ACCESS_INSTANCED_PROP(Props, _CoreColor);
                half4 brownoutCol = UNITY_ACCESS_INSTANCED_PROP(Props, _BrownoutColor);
                half4 inactiveCol = UNITY_ACCESS_INSTANCED_PROP(Props, _InactiveColor);
                half powerRatio = UNITY_ACCESS_INSTANCED_PROP(Props, _PowerRatio);
                half isBrownout = UNITY_ACCESS_INSTANCED_PROP(Props, _IsBrownout);
                half pulseSpeed = UNITY_ACCESS_INSTANCED_PROP(Props, _PulseSpeed);
                half emission = UNITY_ACCESS_INSTANCED_PROP(Props, _EmissionIntensity);
                half reduced = UNITY_ACCESS_INSTANCED_PROP(Props, _ReducedMotion);

                // Distinct visual language: Unpowered != Brownout != Full Power
                half t = _Time.y * pulseSpeed * (1.0 - reduced * 0.9);
                half wave = 0.5 + 0.5 * sin((IN.positionWS.x + IN.positionWS.y * 2.0 + IN.positionWS.z) * 4.0 - t * 3.0);
                half brownoutFlicker = 0.55 + 0.45 * sin(_Time.y * 9.0 * (1.0 - reduced));

                half3 activeRGB = lerp(poweredCol.rgb, coreCol.rgb, smoothstep(0.65, 0.98, wave));
                activeRGB = lerp(activeRGB, brownoutCol.rgb * brownoutFlicker, isBrownout);

                half3 finalRGB = lerp(inactiveCol.rgb, activeRGB * emission, saturate(powerRatio));
                finalRGB = MixFog(finalRGB, IN.fogFactor);
                return half4(finalRGB, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Unlit"
}
