Shader "AegisProtocol/Arctic Models"
{
    HLSLINCLUDE
    struct ModelVertex
    {
        float4 position : POSITION;
        float3 normal : NORMAL;
        half4 color : COLOR;
    };

    struct ModelFragment
    {
        float4 position : SV_POSITION;
        half3 normal : TEXCOORD0;
        half4 color : TEXCOORD1;
    };

    half4 ShadeModel(ModelFragment input) : SV_Target
    {
        // A fixed key and sky fill keep the facets legible in both pipelines.
        half3 normal = normalize(input.normal);
        half key = saturate(dot(normal, half3(-0.48, 0.78, -0.39)));
        half sky = normal.y * 0.5 + 0.5;
        half3 light = half3(0.42, 0.47, 0.57) + key * 0.48 + sky * 0.13;
        // Mesh color alpha marks opaque emissive panels and crystal veins.
        half3 surface = input.color.rgb;
        return half4(lerp(surface * light, surface * 1.35, input.color.a), 1);
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment ShadeModel
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            ModelFragment Vertex(ModelVertex input)
            {
                ModelFragment output;
                output.position = TransformObjectToHClip(input.position.xyz);
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.color = input.color;
                return output;
            }
            ENDHLSL
        }
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment ShadeModel
            #include "UnityCG.cginc"

            ModelFragment Vertex(ModelVertex input)
            {
                ModelFragment output;
                output.position = UnityObjectToClipPos(input.position);
                output.normal = UnityObjectToWorldNormal(input.normal);
                output.color = input.color;
                return output;
            }
            ENDHLSL
        }
    }
}
