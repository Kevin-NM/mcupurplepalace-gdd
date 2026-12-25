// Ink on paper: multiplies the sheet below, so prints take the paper's own light. _Mode 0 rubber stamp mask, 1 colour print, 2 photo
Shader "Library/Ink"
{
    Properties
    {
        _BaseMap ("Print", 2D) = "white" {}
        _Color ("Ink", Color) = (1,1,1,1)
        _Mode ("Mode", Float) = 0
        _Ceil ("Nothing above this height", Float) = 1000000
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" "RenderType"="Transparent" }
        Pass
        {
            Blend DstColor Zero
            ZWrite Off
            Cull Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; half4 _Color; float _Mode, _Ceil;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float high : TEXCOORD1; };
            Varyings Vert(float3 p : POSITION, float2 uv : TEXCOORD0) { Varyings o; o.position = TransformObjectToHClip(p); o.uv = uv; o.high = TransformObjectToWorld(p).y; return o; }
            half4 Frag(Varyings i) : SV_Target
            {
                clip(_Ceil - i.high);
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half3 ink = _Mode < .5 ? lerp(half3(1,1,1), _Color.rgb, t.r * _Color.a) : lerp(half3(1,1,1), min(t.rgb, 1) * _Color.rgb, _Color.a);
                return half4(ink, 1);
            }
            ENDHLSL
        }
    }
}
