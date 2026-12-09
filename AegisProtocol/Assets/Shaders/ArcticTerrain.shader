Shader "AegisProtocol/Arctic Terrain"
{
    Properties
    {
        _Hover ("Hovered cell", Vector) = (-1,-1,0,0)
        _HoverTint ("Hover tint", Color) = (0,1,0,1)
        _GridTint ("Grid cyan", Color) = (0.22,0.74,0.97,1)
    }

    HLSLINCLUDE
    struct TerrainVertex
    {
        float4 position : POSITION;
        half4 color : COLOR;
        float2 uv : TEXCOORD0;
        float2 style : TEXCOORD1;
    };

    struct TerrainFragment
    {
        float4 position : SV_POSITION;
        float2 uv : TEXCOORD0;
        float2 style : TEXCOORD1;
        float2 worldXZ : TEXCOORD2;
        half4 color : COLOR;
    };

    float4 _Hover;
    half4 _HoverTint;
    half4 _GridTint;

    half4 ShadeTerrain(TerrainFragment input) : SV_Target
    {
        half3 color = input.color.rgb;
        half top = input.style.y;
        half buildable = 1 - step(0.5, input.style.x);
        half path = step(0.5, input.style.x) * (1 - step(3.5, input.style.x));
        float2 distanceToEdge = min(input.uv, 1 - input.uv);
        float edge = min(distanceToEdge.x, distanceToEdge.y);
        float edgeAA = max(fwidth(edge), 0.001);
        half border = 1 - smoothstep(0.020, 0.020 + edgeAA, edge);
        float2 drift = input.worldXZ * float2(6.0, 4.0);
        half snow = sin(drift.x + sin(drift.y * 2.6)) * sin(drift.y + drift.x * 0.76);
        color *= 0.97 + snow * (0.08 - path * 0.035);
        color = lerp(color, _GridTint.rgb, border * top * buildable * 0.72);

        // The colored route dash appears only on the top of travel tiles.
        half2 dashBounds = abs(input.uv - 0.5);
        half dash = (1 - smoothstep(0.13, 0.15, dashBounds.x))
                  * (1 - smoothstep(0.021, 0.04, dashBounds.y));
        half3 route = input.style.x < 1.5 ? half3(0.33, 0.15, 0.58)
                    : input.style.x < 2.5 ? half3(0.62, 0.15, 0.19)
                    : half3(0.68, 0.37, 0.11);
        color = lerp(color, route, dash * path * top * 0.9);

        float2 hoverDistance = abs(floor(input.worldXZ) - _Hover.xy);
        half hovered = _Hover.z * (1 - step(0.5, max(hoverDistance.x, hoverDistance.y)));
        color = lerp(color, _HoverTint.rgb, hovered * lerp(0.46, 0.78, border));
        return half4(color, 1);
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment ShadeTerrain
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TerrainFragment Vertex(TerrainVertex input)
            {
                TerrainFragment output;
                output.position = TransformObjectToHClip(input.position.xyz);
                output.worldXZ = TransformObjectToWorld(input.position.xyz).xz;
                output.uv = input.uv;
                output.style = input.style;
                output.color = input.color;
                return output;
            }
            ENDHLSL
        }
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment ShadeTerrain
            #include "UnityCG.cginc"
            TerrainFragment Vertex(TerrainVertex input)
            {
                TerrainFragment output;
                output.position = UnityObjectToClipPos(input.position);
                output.worldXZ = mul(unity_ObjectToWorld, input.position).xz;
                output.uv = input.uv;
                output.style = input.style;
                output.color = input.color;
                return output;
            }
            ENDHLSL
        }
    }
}
