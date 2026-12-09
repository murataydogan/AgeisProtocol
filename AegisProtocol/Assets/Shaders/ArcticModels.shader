Shader "AegisProtocol/Arctic Models"
{
    Properties
    {
        [HideInInspector] _VisualPose ("Visual pose", Vector) = (0,0,0,0)
        [HideInInspector] _VisualLight ("Visual light", Vector) = (0,0,0,0)
    }

    HLSLINCLUDE
    cbuffer UnityPerMaterial
    {
        float4 _VisualPose;
        float4 _VisualLight;
    };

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
        half height : TEXCOORD2;
    };

    float3 AnimateModel(float3 position, float4 pose, float isCore)
    {
        if (!any(pose.xyz)) return position;
        float side = sign(position.x);
        float stride = side * pose.x;
        float boots = 1 - smoothstep(0.10, 0.385, position.y);
        float sleeves = smoothstep(0.15, 0.23, abs(position.x))
            * smoothstep(0.28, 0.35, position.y) * (1 - smoothstep(0.42, 0.68, position.y));
        position.z += stride * (0.17 * boots - 0.11 * sleeves);
        float head = smoothstep(0.39, 0.52, position.y);
        position.z += pose.y * head;
        float crystal = smoothstep(0.42, 0.56, position.y);
        float coreCrystal = smoothstep(0.62, 0.88, position.y)
            * (1 - smoothstep(0.40, 0.49, length(position.xz)));
        position.y += max(stride, 0) * boots * 0.055 + pose.z * lerp(crystal, coreCrystal, isCore);
        return position;
    }

    half4 ShadeModel(ModelFragment input) : SV_Target
    {
        // A fixed key and sky fill keep the facets legible in both pipelines.
        half3 normal = normalize(input.normal);
        half key = saturate(dot(normal, half3(-0.48, 0.78, -0.39)));
        half sky = normal.y * 0.5 + 0.5;
        half3 light = half3(0.42, 0.47, 0.57) + key * 0.48 + sky * 0.13;
        // Mesh color alpha marks opaque emissive panels and crystal veins.
        half3 surface = input.color.rgb;
        half sweep = saturate(1 - abs(saturate(input.height * 0.5) - _VisualLight.z) * 7);
        half gain = max(0.15, 1.35 + _VisualLight.x + sweep * _VisualLight.w);
        half3 shaded = lerp(surface * light, surface * gain, input.color.a);
        return half4(lerp(shaded, half3(1, 0.49, 0.28), _VisualLight.y), 1);
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" "DisableBatching"="True" }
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
                output.position = TransformObjectToHClip(AnimateModel(input.position.xyz, _VisualPose, step(0.01, _VisualLight.w)));
                output.normal = TransformObjectToWorldNormal(input.normal);
                output.color = input.color;
                output.height = input.position.y;
                return output;
            }
            ENDHLSL
        }
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "DisableBatching"="True" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment ShadeModel
            #include "UnityCG.cginc"

            ModelFragment Vertex(ModelVertex input)
            {
                ModelFragment output;
                output.position = UnityObjectToClipPos(AnimateModel(input.position.xyz, _VisualPose, step(0.01, _VisualLight.w)));
                output.normal = UnityObjectToWorldNormal(input.normal);
                output.color = input.color;
                output.height = input.position.y;
                return output;
            }
            ENDHLSL
        }
    }
}
