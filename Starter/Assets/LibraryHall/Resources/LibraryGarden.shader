// Everything solid in the four-season garden: painted paper x vertex tint, a tint per season, snow, petals or leaves lying on whatever faces up.
Shader "Library/Garden"
{
    Properties
    {
        _BaseMap ("Paint", 2D) = "white" {}
        _M0 ("Spring meadow", 2D) = "white" {}
        _M1 ("Summer meadow", 2D) = "white" {}
        _M2 ("Autumn meadow", 2D) = "white" {}
        _M3 ("Winter meadow", 2D) = "white" {}
        _T0 ("Spring tint", Color) = (1,1,1,1)
        _T1 ("Summer tint", Color) = (1,1,1,1)
        _T2 ("Autumn tint", Color) = (1,1,1,1)
        _T3 ("Winter tint", Color) = (1,1,1,1)
        _Ground ("Is meadow", Float) = 0
        _Cover ("Snow and leaves on top", Float) = 1
        _Moss ("Moss", Float) = 0
        _Grow ("Grown part of a vine", Float) = 9999
        _Emit ("Glow", Float) = 0
        _Spec ("Highlight", Float) = .1
        _Gloss ("Highlight size", Float) = 24
        _Metal ("Brass", Float) = 0
        _Rim ("Rim", Float) = .5
        _Haze ("Distance haze", Float) = 0
        _Flat ("Same light everywhere: 1 dial, above 1 deeper colour", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "LibraryGarden.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_M0); TEXTURE2D(_M1); TEXTURE2D(_M2); TEXTURE2D(_M3);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _T0, _T1, _T2, _T3; float _Ground, _Cover, _Moss, _Grow, _Emit, _Spec, _Gloss, _Metal, _Rim, _Haze, _Flat;
        CBUFFER_END
        struct Attributes { float3 position : POSITION; float3 normal : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; };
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
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; float3 normal : TEXCOORD2; float4 color : COLOR; };
            Varyings Vert(Attributes v) { Varyings o; o.world = TransformObjectToWorld(v.position); o.position = TransformWorldToHClip(o.world); o.normal = TransformObjectToWorldNormal(v.normal); o.color = v.color; o.uv = v.uv;
                #if UNITY_REVERSED_Z
                if (_Flat > .5 && _Flat < 1.5) o.position.z = o.position.z * .1 + o.position.w * .9;   // the dial in the hand never sinks into a post or a wall
                #endif
                return o; }
            half3 Meadow(float s, float2 uv, float2 dx, float2 dy)
            {
                [branch] if (s < .5) return SAMPLE_TEXTURE2D_GRAD(_M0, sampler_BaseMap, uv, dx, dy).rgb;
                [branch] if (s < 1.5) return SAMPLE_TEXTURE2D_GRAD(_M1, sampler_BaseMap, uv, dx, dy).rgb;
                [branch] if (s < 2.5) return SAMPLE_TEXTURE2D_GRAD(_M2, sampler_BaseMap, uv, dx, dy).rgb;
                return SAMPLE_TEXTURE2D_GRAD(_M3, sampler_BaseMap, uv, dx, dy).rgb;
            }
            half4 Frag(Varyings i, bool face : SV_IsFrontFace) : SV_Target
            {
                clip(_Grow - i.uv.y - step(_Grow, .001));
                half lip, shade; float s = GardenSeason(i.world, lip, shade); half4 one = GardenOne(s);
                float3 N = normalize(i.normal), V = GetWorldSpaceNormalizeViewDir(i.world), q = i.world - _GardenBase.xyz; if (!face) N = -N;
                half ao = _Ground > .5 ? i.color.a : .34 + .66 * i.color.a; half3 tint = _T0.rgb * one.x + _T1.rgb * one.y + _T2.rgb * one.z + _T3.rgb * one.w; half3 albedo;
                float2 dx = ddx(i.uv), dy = ddy(i.uv); half spec = _Spec, metal = _Metal;
                if (_Ground > .5) albedo = Meadow(s, i.uv, dx, dy) * i.color.rgb * tint;
                else
                {
                    half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); albedo = t.rgb * i.color.rgb * tint;
                    float n = LibNoise(q * 2.3) * .7 + LibNoise(q * 7.1) * .3, up = N.y + (n - .5) * .55;
                    if (_Moss > 0) { half3 turf = half3(.42,.68,.24) * one.x + half3(.22,.56,.20) * one.y + half3(.86,.58,.20) * one.z + albedo * one.w; albedo = lerp(albedo, turf * (.72 + .45 * n) * (.55 + .45 * t.g), smoothstep(.50, .58, up + (.5 - n) * .6) * _Moss * (1 - one.w)); }
                    if (_Cover > 0)
                    {
                        half snow = smoothstep(.52, .60, up) * one.w * _Cover;
                        albedo = lerp(albedo, albedo * half3(.90,.96,1.10), one.w * .5); albedo = lerp(albedo, lerp(half3(.66,.77,.94), half3(.84,.90,.99), smoothstep(.25, .75, n)), snow); metal *= 1 - snow; ao = lerp(ao, max(ao, .8), snow);
                        float2 g = q.xz * 3.1, c = floor(g); half h = LibHash(float3(c, 3.7)), h2 = LibHash(float3(c, 9.1)); float2 p = frac(g) - .5 - (float2(h2, frac(h2 * 7.3)) - .5) * .5;
                        float a = h2 * 6.28; p = float2(p.x * cos(a) - p.y * sin(a), p.x * sin(a) + p.y * cos(a)); half bit = step(length(p * float2(1, 1.7)), .17) * step(h, .20) * step(.80, N.y) * _Cover;
                        albedo = lerp(albedo, half3(1,.70,.78), bit * one.x); albedo = lerp(albedo, lerp(half3(.92,.36,.14), half3(.98,.70,.24), h2), bit * one.z);
                    }
                }
                albedo = lerp(albedo, half3(1,1,.97), lip) * shade;
                half3 c = GardenLight(albedo, ao, N, V, i.world, i.position, spec, _Gloss, metal, _Rim, 0) + albedo * (_Emit + lip * .5);
                if (_Flat > .5) { half3 h = normalize(V + float3(0, .5, 0)); albedo = pow(abs(albedo), _Flat); return half4(albedo * (.62 + .30 * saturate(N.y * .5 + .5) + .10 * saturate(dot(N, V))) * lerp(.7, 1, ao) + metal * albedo * pow(saturate(dot(N, h)), 12) * .7, 1); }
                if (_Haze > 0) c = lerp(c, _LibFog.rgb, saturate(_Haze * saturate((distance(i.world, _WorldSpaceCameraPos) - 26) / 46)));
                return half4(GardenFog(c, i.world), 1);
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
            struct V2 { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            V2 Vert(Attributes v) { V2 o; float3 p = TransformObjectToWorld(v.position), n = TransformObjectToWorldNormal(v.normal); o.position = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, n, _LightDirection))); o.uv = v.uv; return o; }
            half4 Frag(V2 i) : SV_Target { clip(_Grow - i.uv.y - step(_Grow, .001)); return 0; }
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
            struct V2 { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            V2 Vert(Attributes v) { V2 o; o.position = TransformObjectToHClip(v.position); o.uv = v.uv; return o; }
            half Frag(V2 i) : SV_Target { clip(_Grow - i.uv.y - step(_Grow, .001)); return i.position.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormalsOnly"
            Tags { "LightMode"="DepthNormalsOnly" }
            ZWrite On Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            struct V2 { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float3 normal : TEXCOORD1; };
            V2 Vert(Attributes v) { V2 o; o.position = TransformObjectToHClip(v.position); o.uv = v.uv; o.normal = TransformObjectToWorldNormal(v.normal); return o; }
            half4 Frag(V2 i) : SV_Target { clip(_Grow - i.uv.y - step(_Grow, .001)); return half4(normalize(i.normal), 0); }
            ENDHLSL
        }
    }
}
