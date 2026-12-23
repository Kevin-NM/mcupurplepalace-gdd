// Slow violet goo that covers the gym floor
Shader "Library/Goo"
{
    Properties { _Level ("Brightness", Float) = 1 _Tall ("Height in the pattern", Float) = 0 _Scale ("Pattern scale", Float) = 1 _Crest ("Crest strength", Float) = 0.75 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "LibraryCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Level, _Tall, _Scale, _Crest;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; float3 world : TEXCOORD0; };
            Varyings Vert(float3 p : POSITION) { Varyings o; o.world = TransformObjectToWorld(p); o.position = TransformWorldToHClip(o.world); return o; }
            float Height(float2 p)
            {
                float t = _Time.y;
                float a = LibNoise(float3(p * .34 + t * float2(.05, -.12), t * .16));
                return LibNoise(float3(p * .42 + a * 2.2 + t * .07, 3 + t * .12)) * .7 + LibNoise(float3(p * 1.2 - t * .16, 9)) * .3;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.world.xz + i.world.y * _Tall * float2(.35, 1); p *= _Scale; float e = .12, h = Height(p);
                float3 n = normalize(float3((h - Height(p + float2(e, 0))) * 5, 1, (h - Height(p + float2(0, e))) * 5));
                float3 V = normalize(_WorldSpaceCameraPos - i.world), L = normalize(float3(.5, .65, -.6));
                half3 c = lerp(half3(.15, .035, .34), half3(.46, .13, .72), smoothstep(.30, .66, h));
                c = lerp(c, half3(.92, .48, 1.0), smoothstep(.655, .70, h) * _Crest);               // bright crests
                c *= .72 + .5 * saturate(dot(n, L));
                c += pow(saturate(dot(n, normalize(L + V))), 60) * .55 + pow(1 - saturate(dot(n, V)), 4) * half3(.35, .22, .55);
                float d = distance(i.world, _WorldSpaceCameraPos);
                return half4(lerp(c * _Level, _LibFog.rgb, 1 - exp(-d * _LibFog.a)), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 Vert(float3 p : POSITION) : SV_POSITION { return TransformWorldToHClip(TransformObjectToWorld(p)); }
            half Frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
}
