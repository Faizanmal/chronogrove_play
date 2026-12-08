Shader "Chronogrove/StylizedFoliage"
{
    Properties
    {
        _BaseMap ("Palette Albedo Atlas", 2D) = "white" {}
        _BaseColor ("Tint Color", Color) = (1, 1, 1, 1)
        _WindStrength ("Wind Sway Strength", Range(0.0, 0.25)) = 0.045
        _WindSpeed ("Wind Speed", Range(0.0, 5.0)) = 1.8
        _Frost ("Frost Blend", Range(0.0, 1.0)) = 0.0
        _Scorch ("Scorch Blend", Range(0.0, 1.0)) = 0.0
        _ReducedMotion ("Reduced Motion (0 or 1)", Range(0.0, 1.0)) = 0.0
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
            Name "FoliageForward"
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
                float  heightMask : TEXCOORD3;
                float  fogFactor  : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            UNITY_INSTANCING_BUFFER_START(Props)
                UNITY_DEFINE_INSTANCED_PROP(half4, _BaseColor)
                UNITY_DEFINE_INSTANCED_PROP(half, _WindStrength)
                UNITY_DEFINE_INSTANCED_PROP(half, _WindSpeed)
                UNITY_DEFINE_INSTANCED_PROP(half, _Frost)
                UNITY_DEFINE_INSTANCED_PROP(half, _Scorch)
                UNITY_DEFINE_INSTANCED_PROP(half, _ReducedMotion)
            UNITY_INSTANCING_BUFFER_END(Props)

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);
                float3 posOS = IN.positionOS.xyz;
                float heightMask = saturate(posOS.y * 1.4);
                half windStr = UNITY_ACCESS_INSTANCED_PROP(Props, _WindStrength);
                half windSpd = UNITY_ACCESS_INSTANCED_PROP(Props, _WindSpeed);
                half reduced = UNITY_ACCESS_INSTANCED_PROP(Props, _ReducedMotion);

                float3 worldOrigin = TransformObjectToWorld(float3(0, 0, 0));
                float phase = _Time.y * windSpd + worldOrigin.x * 1.3 + worldOrigin.z * 0.9;
                float sway = sin(phase) * windStr * heightMask * (1.0 - reduced);
                posOS.x += sway;
                posOS.z += cos(phase * 0.7) * windStr * 0.5 * heightMask * (1.0 - reduced);

                VertexPositionInputs posInputs = GetVertexPositionInputs(posOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv = IN.uv;
                OUT.heightMask = heightMask;
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv).rgb;
                albedo *= UNITY_ACCESS_INSTANCED_PROP(Props, _BaseColor).rgb;
                // Gentle sunlit top gradient
                albedo *= lerp(0.86, 1.12, IN.heightMask);

                half frost = UNITY_ACCESS_INSTANCED_PROP(Props, _Frost);
                half scorch = UNITY_ACCESS_INSTANCED_PROP(Props, _Scorch);
                albedo = lerp(albedo, half3(0.86, 0.94, 0.99), frost * 0.8);
                albedo = lerp(albedo, half3(0.18, 0.14, 0.12), scorch * 0.85);

                Light mainLight = GetMainLight(TransformWorldToShadowCoord(IN.positionWS));
                half ndotl = saturate(dot(normalize(IN.normalWS), mainLight.direction) * 0.5 + 0.5);
                half3 col = albedo * lerp(half3(0.45, 0.52, 0.56), mainLight.color, ndotl * mainLight.shadowAttenuation);
                col += SampleSH(IN.normalWS) * albedo * 0.35;
                col = MixFog(col, IN.fogFactor);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Simple Lit"
}
