// People and pickups of level 16: soft light, a white sticker rim, and in the flat picture always drawn on top of the page (_Lift).
Shader "Library/FoldActor"
{
    Properties
    {
        _BaseMap ("Print", 2D) = "white" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        _Rim ("Sticker rim", Color) = (1,1,1,1)
        _Wide ("Rim width", Float) = .045
        _Lift ("Lift", Float) = 0
        _Pop ("Glow", Float) = 0
        _Veil ("See-through in front of the player", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+10" }
        HLSLINCLUDE
        #include "LibraryFold.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _Tint, _Rim; float _Wide, _Lift, _Pop, _Veil;
        CBUFFER_END
        struct Attributes { float3 position : POSITION; float3 normal : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; };
        struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; float3 normal : TEXCOORD2; half4 color : COLOR; float k : TEXCOORD3; };
        ENDHLSL
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            Varyings Vert(Attributes v)
            {
                Varyings o; float far; o.world = FoldPress(TransformObjectToWorld(v.position), far, o.k);
                o.position = FoldLift(TransformWorldToHClip(o.world), o.world, _Lift * o.k); o.normal = TransformObjectToWorldNormal(v.normal); o.uv = v.uv; o.color = v.color; return o;
            }
            half4 Frag(Varyings i, bool face : SV_IsFrontFace) : SV_Target
            {
                FoldVeil(i.world, i.position.xy, _Veil, i.k);
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); half3 a = t.rgb * lerp(half3(1,1,1), i.color.rgb * _Tint.rgb, t.a);
                float3 N = normalize(i.normal); if (!face) N = -N;
                half3 c = FoldLit(a, N, i.world, .55 * (1 - i.k)) * lerp(.72 + .28 * i.color.a, 1, i.k * .5); c += a * (_Pop + .10 * i.k);
                half fog = (1 - exp(-distance(i.world, _WorldSpaceCameraPos) * _LibFog.a)) * (1 - i.k);
                return half4(lerp(c, _LibFog.rgb, fog), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Sticker"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            // the define is a number on some platforms and only a flag on others
            #if UNITY_REVERSED_Z
            #define FOLD_BACK 1
            #else
            #define FOLD_BACK -1
            #endif
            float4 Vert(Attributes v, out float fog : TEXCOORD0, out float4 at : TEXCOORD1) : SV_POSITION
            {
                float far, k; float3 w = FoldPress(TransformObjectToWorld(v.position), far, k); float4 c = TransformWorldToHClip(w); float3 n = TransformObjectToWorldNormal(v.normal);
                float2 s = mul((float3x3)UNITY_MATRIX_V, n).xy; s /= max(length(s), .25);
                c.xy += s * float2(UNITY_MATRIX_P._m00, UNITY_MATRIX_P._m11) * _Wide * lerp(.62, 1, k);
                c = FoldLift(c, w, _Lift * k); c.z -= FOLD_BACK * lerp(.00012, .0009, k) * c.w; fog = (1 - exp(-distance(w, _WorldSpaceCameraPos) * _LibFog.a)) * (1 - k); at = float4(w, k); return c;
            }
            half4 Frag(float4 p : SV_POSITION, float fog : TEXCOORD0, float4 at : TEXCOORD1) : SV_Target { FoldVeil(at.xyz, p.xy, _Veil, at.w); return half4(lerp(_Rim.rgb, _LibFog.rgb, fog), 1); }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ColorMask 0 Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 Vert(float3 v : POSITION, float3 n : NORMAL) : SV_POSITION { float f, k; float3 p = FoldPress(TransformObjectToWorld(v), f, k); return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, TransformObjectToWorldNormal(n), _LightDirection))); }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
