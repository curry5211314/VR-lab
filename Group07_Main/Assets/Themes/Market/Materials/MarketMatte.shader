Shader "Market/Matte"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _TextureStrength ("Surface Texture", Range(0,0.35)) = 0.045
        _Gloss ("Satin Finish", Range(0,1)) = 0.16
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            half _TextureStrength;
            half _Gloss;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }

            HLSLPROGRAM
            #pragma vertex MarketVertex
            #pragma fragment MarketFragment
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half3 normalWS : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings MarketVertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                return output;
            }

            half4 MarketFragment(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                half3 normal = normalize(input.normalWS);
                half3 key = normalize(half3(-0.35, 0.80, -0.48));
                half light = saturate(dot(normal, key));
                half fill = saturate(dot(normal, half3(0.64, 0.32, 0.55)));
                half shade = 0.46h + light * 0.44h + fill * 0.13h;
                float3 grain = input.positionWS * float3(21.7, 32.1, 24.8);
                float footprint = max(length(ddx(grain)), length(ddy(grain)));
                half detail = sin(grain.x + sin(grain.z)) * sin(grain.y + grain.z)
                    * (1.0h - smoothstep(.28h, 1.24h, footprint));
                half3 view = SafeNormalize(GetWorldSpaceViewDir(input.positionWS));
                half specular = pow(saturate(dot(normal, SafeNormalize(key + view))), 28.0h);
                half3 color = _BaseColor.rgb * (shade + _TextureStrength * detail);
                color += specular * _Gloss * 0.16h;
                return half4(color, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormalsOnly"
            Tags { "LightMode"="DepthNormalsOnly" }
            ZWrite On

            HLSLPROGRAM
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/CommonMaterial.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthNormalsPass.hlsl"
            ENDHLSL
        }
    }
}
