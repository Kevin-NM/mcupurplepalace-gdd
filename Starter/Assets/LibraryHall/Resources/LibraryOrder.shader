// Flat printed cards that must always be readable: the order bubbles over the guests' heads in level 03.
Shader "Library/Order"
{
    Properties
    {
        _BaseMap ("Print", 2D) = "white" {}
        _Color ("Colour", Color) = (1,1,1,1)
        _Wash ("Wash", Color) = (1,1,1,0)
        _ZTest ("ZTest", Float) = 8
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+60" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest [_ZTest]
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; half4 _Color, _Wash; float _ZTest;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(float3 p : POSITION, float2 uv : TEXCOORD0) { Varyings o; o.position = TransformObjectToHClip(p); o.uv = uv; return o; }
            half4 Frag(Varyings i) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D_BIAS(_BaseMap, sampler_BaseMap, i.uv, -.6) * _Color;
                t.rgb = lerp(t.rgb, _Wash.rgb, _Wash.a);
                return t;
            }
            ENDHLSL
        }
    }
}
