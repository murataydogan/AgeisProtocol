Shader "AegisProtocol/Arctic Particles"
{
    HLSLINCLUDE
    struct EffectVertex { float4 position : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
    struct EffectFragment { float4 position : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
    half4 ShadeEffect(EffectFragment input) : SV_Target
    {
        half2 offset = input.uv * 2 - 1;
        half falloff = saturate(1 - dot(offset, offset));
        return half4(input.color.rgb, input.color.a * falloff * falloff);
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment ShadeEffect
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            EffectFragment Vertex(EffectVertex input)
            {
                EffectFragment output;
                output.position = TransformObjectToHClip(input.position.xyz);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }
            ENDHLSL
        }
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment ShadeEffect
            #include "UnityCG.cginc"
            EffectFragment Vertex(EffectVertex input)
            {
                EffectFragment output;
                output.position = UnityObjectToClipPos(input.position);
                output.color = input.color;
                output.uv = input.uv;
                return output;
            }
            ENDHLSL
        }
    }
}
