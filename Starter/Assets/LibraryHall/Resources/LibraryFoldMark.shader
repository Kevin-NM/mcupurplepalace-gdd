// Marks of level 16 that lie over the page: the landing ring, the line under the paper that holds you, the thread, puffs of paper dust.
Shader "Library/FoldMark"
{
    Properties { _BaseMap ("Mask", 2D) = "white" {} _Tint ("Tint", Color) = (1,1,1,1) _Lift ("Lift", Float) = 0 _Loose ("Not pressed", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "LibraryFold.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; half4 _Tint; float _Lift, _Loose;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            Varyings Vert(float3 v : POSITION, float2 uv : TEXCOORD0, half4 c : COLOR) { Varyings o; float f, k; float3 w = TransformObjectToWorld(v), p = FoldPress(w, f, k); p = lerp(p, w, _Loose); o.position = FoldLift(TransformWorldToHClip(p), p, _Lift * max(k, .02)); o.uv = uv; o.color = c; return o; }
            half4 Frag(Varyings i) : SV_Target { half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); return half4(_Tint.rgb * i.color.rgb, _Tint.a * i.color.a * t.r * t.a); }
            ENDHLSL
        }
    }
}
