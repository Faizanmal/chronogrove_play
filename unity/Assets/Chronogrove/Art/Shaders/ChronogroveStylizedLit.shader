Shader "Chronogrove/StylizedLit"
{
    Properties
    {
        _BaseMap ("Palette Albedo Atlas", 2D) = "white" {}
        _MaskMap ("Palette Mask (R=Metal G=Smooth B=Emis)", 2D) = "black" {}
        _BaseColor ("Tint Color", Color) = (1, 1, 1, 1)
        _SkyFillColor ("Hemisphere Sky Fill", Color) = (0.76, 0.88, 0.98, 1)
        _GroundFillColor ("Hemisphere Ground Fill", Color) = (0.52, 0.48, 0.44, 1)
        _RimColor ("Stylized Rim Color", Color) = (1.0, 0.96, 0.86, 1)
        _RimPower ("Rim Power", Range(1.0, 8.0)) = 3.2
        _RimStrength ("Rim Strength", Range(0.0, 1.0)) = 0.24
        _ShadowTint ("Shadow Tint", Color) = (0.58, 0.62, 0.72, 1)
        _Wetness ("Wetness Blend", Range(0.0, 1.0)) = 0.0
        _Frost ("Frost Blend", Range(0.0, 1.0)) = 0.0
        _Scorch ("Scorch Blend", Range(0.0, 1.0)) = 0.0
        _Blight ("Blight Blend", Range(0.0, 1.0)) = 0.0
        _DisabledAmount ("Disabled Desaturation", Range(0.0, 1.0)) = 0.0
        _EmissionBoost ("Emission Boost", Range(0.0, 4.0)) = 1.2
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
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

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_MaskMap); SAMPLER(sampler_MaskMap);

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(half4, _BaseColor)
                UNITY_DEFINE_INSTANCED_PROP(half4, _SkyFillColor)
                UNITY_DEFINE_INSTANCED_PROP(half4, _GroundFillColor)
                UNITY_DEFINE_INSTANCED_PROP(half4, _RimColor)
                UNITY_DEFINE_INSTANCED_PROP(half4, _ShadowTint)
                UNITY_DEFINE_INSTANCED_PROP(half, _RimPower)
                UNITY_DEFINE_INSTANCED_PROP(half, _RimStrength)
                UNITY_DEFINE_INSTANCED_PROP(half, _Wetness)
                UNITY_DEFINE_INSTANCED_PROP(half, _Frost)
                UNITY_DEFINE_INSTANCED_PROP(half, _Scorch)
                UNITY_DEFINE_INSTANCED_PROP(half, _Blight)
                UNITY_DEFINE_INSTANCED_PROP(half, _DisabledAmount)
                UNITY_DEFINE_INSTANCED_PROP(half, _EmissionBoost)
            UNITY_INSTANCING_BUFFER_END(Props)

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = NormalizeNormalPerVertex(normInputs.normalWS);
                OUT.uv = IN.uv;
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                half4 albedoTex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);
                half4 maskTex = SAMPLE_TEXTURE2D(_MaskMap, sampler_MaskMap, IN.uv);

                half4 baseColor = UNITY_ACCESS_INSTANCED_PROP(Props, _BaseColor);
                half wetness = UNITY_ACCESS_INSTANCED_PROP(Props, _Wetness);
                half frost = UNITY_ACCESS_INSTANCED_PROP(Props, _Frost);
                half scorch = UNITY_ACCESS_INSTANCED_PROP(Props, _Scorch);
                half blight = UNITY_ACCESS_INSTANCED_PROP(Props, _Blight);
                half disabled = UNITY_ACCESS_INSTANCED_PROP(Props, _DisabledAmount);

                half3 col = albedoTex.rgb * baseColor.rgb;
                col = lerp(col, col * half3(0.72, 0.82, 0.88), wetness * 0.55);
                col = lerp(col, half3(0.78, 0.91, 0.99), frost * 0.72);
                col = lerp(col, half3(0.22, 0.18, 0.16), scorch * 0.78);
                col = lerp(col, half3(0.58, 0.22, 0.70), blight * 0.62);
                half luma = dot(col, half3(0.299, 0.587, 0.114));
                col = lerp(col, half3(luma, luma, luma) * 0.78, disabled);

                float3 N = normalize(IN.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                // Soft half-Lambert stylized wrap lighting so miniature facets stay warm and legible
                half rawNdotL = dot(N, mainLight.direction);
                half wrapNdotL = saturate(rawNdotL * 0.55 + 0.45);
                half shadowTerm = lerp(0.55, 1.0, mainLight.shadowAttenuation);
                half litTerm = smoothstep(0.10, 0.82, wrapNdotL) * shadowTerm;

                half3 shadowTint = UNITY_ACCESS_INSTANCED_PROP(Props, _ShadowTint).rgb;
                half3 diffuse = col * lerp(shadowTint, mainLight.color, litTerm);

                // Explicit stylized hemisphere sky/ground bounce (never drops to black without light probes!)
                half hemiT = saturate(N.y * 0.5 + 0.5);
                half3 skyFill = UNITY_ACCESS_INSTANCED_PROP(Props, _SkyFillColor).rgb;
                half3 groundFill = UNITY_ACCESS_INSTANCED_PROP(Props, _GroundFillColor).rgb;
                half3 ambientBounce = col * lerp(groundFill, skyFill, hemiT) * 0.34;

                // Subtle top-surface warmth lift + soft Fresnel rim
                half rimPow = UNITY_ACCESS_INSTANCED_PROP(Props, _RimPower);
                half rimStr = UNITY_ACCESS_INSTANCED_PROP(Props, _RimStrength) * (1.0 - disabled * 0.7);
                half fresnel = pow(1.0 - saturate(dot(N, V)), rimPow);
                half3 rim = UNITY_ACCESS_INSTANCED_PROP(Props, _RimColor).rgb * fresnel * rimStr;

                // Controlled specular highlight for brass, crystals, and wet stone
                float3 H = normalize(mainLight.direction + V);
                half smoothVal = saturate(maskTex.g + wetness * 0.40 + frost * 0.20);
                half spec = pow(saturate(dot(N, H)), lerp(14.0, 56.0, smoothVal)) * (0.08 + smoothVal * 0.28) * litTerm;

                // Emissive channel from palette mask B
                half emisBoost = UNITY_ACCESS_INSTANCED_PROP(Props, _EmissionBoost) * (1.0 - disabled);
                half3 emissive = col * maskTex.b * emisBoost;

                half3 finalCol = diffuse + ambientBounce + rim + mainLight.color * spec + emissive;
                finalCol = MixFog(finalCol, IN.fogFactor);
                return half4(finalCol, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Simple Lit"
}
