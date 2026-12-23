// Printed paper of level 16. _Kind 0 solid, 1 scenery, 2 far scenery, 3 near row that folds down, 4 printed hint, 5 purple sea, 6 the tear, 7 a wall across the street, 8 paper with a lamp behind it, 9 the same with a print, 10 the cloth shadows fall on
Shader "Library/Fold"
{
    Properties
    {
        _BaseMap ("Print", 2D) = "white" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        _Flash ("Flash", Color) = (1,.2,.5,0)
        _Kind ("Kind", Float) = 0
        _Grain ("Grain", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "LibraryFold.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _Tint, _Flash; float _Kind, _Grain;
        CBUFFER_END
        float3 Pose(float3 p, out float far, out float k)
        {
            float t = _Time.y;
            if (_Kind == 5)
            {
                float z = FoldFar(p);
                p += _FoldStreet.xyz * (.55 * sin(t * .55 + z * 1.3)); p.y += .07 * sin(t * 1.1 + z * 2.1);
            }
            else if (_Kind == 3)
            {
                float a = FoldAt(FoldLong(p)) * 1.5708, h = p.y - _FoldBase.y + 7.4;
                p.y = _FoldBase.y - 7.4 + h * cos(a); p -= _FoldDepth.xyz * (h * sin(a));
            }
            return FoldPress(p, far, k);
        }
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
            struct Attributes { float3 position : POSITION; float3 normal : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; float3 normal : TEXCOORD2; half4 color : COLOR; float3 page : TEXCOORD3; };
            Varyings Vert(Attributes v)
            {
                Varyings o; float far, k; o.world = Pose(TransformObjectToWorld(v.position), far, k);
                // on the page every solid thing lies over every piece of scenery, however far away it really hangs
                o.position = FoldLift(TransformWorldToHClip(o.world), o.world, (_Kind == 1 || _Kind == 2 || _Kind >= 8 ? -5 : _Kind == 4 ? -2.5 : 0) * k); o.normal = TransformObjectToWorldNormal(v.normal); o.uv = v.uv; o.color = v.color; o.page = float3(far, k, o.world.y - _FoldBase.y); return o;
            }
            half4 Frag(Varyings i, bool face : SV_IsFrontFace) : SV_Target
            {
                FoldPeek(i.world, i.normal, i.position.xy); if (_Kind == 7) FoldPassed(i.world, i.position.xy);
                float far = i.page.x, k = i.page.y;
                half3 a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * i.color.rgb * _Tint.rgb;
                float3 N = normalize(i.normal); if (!face) N = -N;
                half3 c; float dist = distance(i.world, _WorldSpaceCameraPos);
                half fog = (1 - exp(-dist * _LibFog.a)) * (1 - k);
                if (_Kind == 5)
                {
                    float deep = saturate((-i.page.z - 3) * .16); c = a * lerp(1.0, .55, deep) * (.82 + .18 * FoldShade(i.world));
                    c = lerp(c, half3(.60, .46, .84), k * saturate(far * .02 + .12)); return half4(lerp(c, _LibFog.rgb, fog * .8), 1);
                }
                if (_Kind == 6)
                {
                    float e = abs(i.uv.x * 2 - 1), n = LibNoise(float3(i.uv * float2(3, 9) + float2(0, _Time.y * .8), _Time.y * .4));
                    c = lerp(half3(.16, .05, .34), half3(.62, .22, .98), smoothstep(.3, .8, n + e * .35)); c = lerp(c, half3(1.5, 1.2, 1.7), smoothstep(.80, .97, e)); return half4(c, 1);
                }
                c = FoldLit(a, N, i.world, _Kind == 2 ? 0 : 1);
                if (_Kind == 8 || _Kind == 9) { c = a * 1.18; fog *= .5; } else if (_Kind == 10) c = max(c, a * .78);
                // in the flat picture scenery steps back into pale ink, so everything with full colour and a navy line is real
                half wash = _Kind == 1 ? .60 : _Kind == 8 || _Kind == 9 ? .30 : _Kind == 10 ? .10 : _Kind == 2 ? .42 + .30 * saturate((far - 30) / 30) : _Kind == 4 ? .16 : 0;
                c = lerp(c, FoldPage, wash * k);
                if (_Kind == 2) fog *= .45;
                c = lerp(c, _LibFog.rgb, fog);
                return half4(lerp(c, _Flash.rgb, _Flash.a), 1);
            }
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
            float4 Vert(float3 v : POSITION, float3 n : NORMAL) : SV_POSITION { float f, k; float3 p = Pose(TransformObjectToWorld(v), f, k); return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, TransformObjectToWorldNormal(n), _LightDirection) )); }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
