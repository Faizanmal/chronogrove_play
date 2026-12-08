Shader "Chronogrove/StylizedWater"
{
    Properties
    {
        _ShallowColor ("Shallow Turquoise", Color) = (0.18, 0.77, 0.84, 0.90)
        _DeepColor ("Deep Teal", Color) = (0.10, 0.48, 0.64, 0.95)
        _FoamColor ("Foam Highlight", Color) = (0.91, 0.98, 1.0, 1.0)
        _IceColor ("Frozen Crystal Color", Color) = (0.72, 0.90, 0.98, 0.96)
        _FlowDir ("Flow Direction (XZ)", Vector) = (1.0, 0.0, 0.0, 0.0)
        _FlowSpeed ("Flow Speed", Range(0.0, 4.0)) = 1.25
        _RippleScale ("Ripple Scale", Range(1.0, 16.0)) = 6.0
        _FrozenAmount ("Frozen State", Range(0.0, 1.0)) = 0.0
        _ReducedMotion ("Reduced Motion (0 or 1)", Range(0.0, 1.0)) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Transparent"
        }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off

        Pass
        {
            Name "StylizedWaterForward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float2 uv         : TEXCOORD2;
                float  fogFactor  : TEXCOORD3;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(half4, _ShallowColor)
                UNITY_DEFINE_INSTANCED_PROP(half4, _DeepColor)
                UNITY_DEFINE_INSTANCED_PROP(half4, _FoamColor)
                UNITY_DEFINE_INSTANCED_PROP(half4, _IceColor)
                UNITY_DEFINE_INSTANCED_PROP(float4, _FlowDir)
                UNITY_DEFINE_INSTANCED_PROP(half, _FlowSpeed)
                UNITY_DEFINE_INSTANCED_PROP(half, _RippleScale)
                UNITY_DEFINE_INSTANCED_PROP(half, _FrozenAmount)
                UNITY_DEFINE_INSTANCED_PROP(half, _ReducedMotion)
            UNITY_INSTANCING_BUFFER_END(Props)

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                float3 posOS = IN.positionOS.xyz;
                half frozen = UNITY_ACCESS_INSTANCED_PROP(Props, _FrozenAmount);
                half reduced = UNITY_ACCESS_INSTANCED_PROP(Props, _ReducedMotion);
                float bob = sin(_Time.y * 2.6 + posOS.x * 4.0 + posOS.z * 3.0) * 0.008 * (1.0 - frozen) * (1.0 - reduced);
                posOS.y += bob;
                VertexPositionInputs posInputs = GetVertexPositionInputs(posOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = IN.uv;
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                half4 shallowCol = UNITY_ACCESS_INSTANCED_PROP(Props, _ShallowColor);
                half4 deepCol = UNITY_ACCESS_INSTANCED_PROP(Props, _DeepColor);
                half4 foamCol = UNITY_ACCESS_INSTANCED_PROP(Props, _FoamColor);
                half4 iceCol = UNITY_ACCESS_INSTANCED_PROP(Props, _IceColor);
                float2 flowDir = UNITY_ACCESS_INSTANCED_PROP(Props, _FlowDir).xy;
                half flowSpeed = UNITY_ACCESS_INSTANCED_PROP(Props, _FlowSpeed);
                half scale = UNITY_ACCESS_INSTANCED_PROP(Props, _RippleScale);
                half frozen = UNITY_ACCESS_INSTANCED_PROP(Props, _FrozenAmount);
                half reduced = UNITY_ACCESS_INSTANCED_PROP(Props, _ReducedMotion);

                float t = _Time.y * flowSpeed * (1.0 - frozen) * (1.0 - reduced * 0.85);
                float2 flowUV = IN.positionWS.xz * scale - flowDir * t;
                float waveA = sin(flowUV.x * 2.2 + cos(flowUV.y * 1.7));
                float waveB = cos(flowUV.y * 2.5 - sin(flowUV.x * 1.5));
                half ripple = saturate((waveA + waveB) * 0.25 + 0.5);
                half foamMask = smoothstep(0.76, 0.92, ripple);

                half3 waterRGB = lerp(deepCol.rgb, shallowCol.rgb, ripple);
                waterRGB = lerp(waterRGB, foamCol.rgb, foamMask * 0.65);

                // Sun specular glint
                Light mainLight = GetMainLight();
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float3 N = normalize(IN.normalWS);
                float3 H = normalize(mainLight.direction + V);
                half glint = pow(saturate(dot(N, H)), 48.0) * 0.55;
                waterRGB += mainLight.color * glint;

                // Blend into crystalline frozen ice when FrozenAmount > 0
                half3 finalRGB = lerp(waterRGB, iceCol.rgb + glint * 0.4, frozen);
                half alpha = lerp(shallowCol.a, iceCol.a, frozen);
                finalRGB = MixFog(finalRGB, IN.fogFactor);
                return half4(finalRGB, alpha);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Unlit"
}
