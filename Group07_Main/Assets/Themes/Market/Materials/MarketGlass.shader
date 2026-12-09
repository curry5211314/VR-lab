Shader "Market/Glass"
{
    Properties
    {
        _BaseColor ("Tint and Opacity", Color) = (.63,.85,.86,.14)
    }

    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off

            HLSLPROGRAM
            #pragma vertex GlassVertex
            #pragma fragment GlassFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half2 uv : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings GlassVertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                VertexPositionInputs geometry = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = geometry.positionCS;
                output.positionWS = geometry.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = input.uv;
                return output;
            }

            half4 GlassFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half3 view = SafeNormalize(GetWorldSpaceViewDir(input.positionWS));
                half edge = 1.0h - saturate(dot(normalize(input.normalWS), view));
                half reflection = saturate(1.0h - abs(input.uv.x - input.uv.y * .52h - .26h) * 15.0h);
                half opacity = saturate(_BaseColor.a + edge * edge * .14h + reflection * .09h);
                return half4(lerp(_BaseColor.rgb, half3(.85h,.98h,.96h), reflection * .40h), opacity);
            }
            ENDHLSL
        }
    }
}
