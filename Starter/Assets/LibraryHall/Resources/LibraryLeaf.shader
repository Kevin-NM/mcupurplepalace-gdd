// Folded paper leaves. Each one knows its own pivot and how big it is in every season, so the wave snaps them shut, spins them and pops them open again,
// or blows them away when the next season has none.
Shader "Library/Leaf"
{
    Properties { _Blow ("Seconds since the wind took the pile", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "LibraryGarden.hlsl"
        float4 _GardenPalA[64], _GardenPalB[64];   // species x season, two ends of the colour range
        float4 _GardenBloom;                       // how far each quarter of the cherry has come back
        float _GardenPink;                         // finale: the whole cherry turns to blossom
        CBUFFER_START(UnityPerMaterial)
            float _Blow;
        CBUFFER_END
        struct Attributes { float3 position : POSITION; float3 normal : NORMAL; float4 color : COLOR; float4 pivot : TEXCOORD1; float4 sizes : TEXCOORD2; };   // colour: species, shade, flutter, cherry quarter
        struct Leaf { float3 world; float3 normal; half3 tint; half winter; };
        Leaf Place(Attributes v)
        {
            Leaf o; float3 pw = TransformObjectToWorld(v.pivot.xyz); float r = v.pivot.w; int row = (int)(v.color.r * 255 + .5);
            float f = GardenPick(_GardenTurn.x, pw), t = GardenPick(_GardenTurn.y, pw), age = GardenStill() ? 9 : GardenAge(pw) - r * .20;
            float sf = dot(v.sizes, GardenOne(f)), st = dot(v.sizes, GardenOne(t)), k, away = 0, s = age < .10 ? f : t;
            if (age <= 0) k = sf;
            else if (age > 1.4) k = st;
            else if (st < .05) { s = f; k = sf * saturate(1.25 - age * 1.5); away = age; }
            else if (age < .10) k = sf * (1 - 8.5 * age);
            else { float u = (age - .10) * 2.1; k = st * (1 - exp(-5.5 * u) * cos(8.5 * u)); }
            float quarter = v.color.a * 255; bool cherry = quarter < 3.5;
            if (cherry) { s = round(quarter); k = v.sizes.x * dot(_GardenBloom, GardenOne(s)); s = 0; }
            float a = (1 - saturate(k / max(max(st, sf), .01))) * (r - .5) * 7 + away * 9 * (r - .5), c = cos(a), d = sin(a);
            float3 p = (v.position - v.pivot.xyz) * k, n = v.normal; p.xz = float2(p.x * c - p.z * d, p.x * d + p.z * c); n.xz = float2(n.x * c - n.z * d, n.x * d + n.z * c);
            o.world = pw + TransformObjectToWorldDir(p, false); o.normal = TransformObjectToWorldNormal(n);
            float w = _Time.y; float3 g = pw - _GardenBase.xyz;
            o.world += v.color.b * _GardenHeart.w * float3(sin(w * 1.6 + g.x * .7 + g.z * .4 + r * 2.4), .35 * sin(w * 2.3 + r * 6.3), .7 * cos(w * 1.3 + g.z * .6 + r * 3)) * .085;
            if (away > 0) { float3 out_ = normalize(pw - _GardenWave.xyz + float3(0, .2, 0)); o.world += (out_ * float3(5, 0, 5) + float3(0, 1.6 + 2 * r, 0)) * away * (.5 + r) + float3(0, -3.2, 0) * away * away; }
            if (_Blow > 0) { float b = max(0, _Blow - r * .45); o.world += float3(2.2 + 6 * r, 0, 1.2) * b * (.6 + b) + float3(sin(b * 7 + r * 20) * .5, (1.4 + 3.4 * r) * b - 1.5 * b * b, cos(b * 6 + r * 9) * .5) * saturate(b * 4); o.world = lerp(o.world, float3(0, -900, 0) + pw, step(2.1, b)); }
            int id = min(row, 15) * 4 + (int)s; o.tint = lerp(_GardenPalA[id].rgb, _GardenPalB[id].rgb, frac(r * 13.7)) * v.color.g; o.winter = s > 2.5 && _GardenPalA[id].a > .5;
            if (cherry) { int q = (int)round(quarter); half3 own = lerp(_GardenPalA[q * 4 + 48].rgb, _GardenPalB[q * 4 + 48].rgb, frac(r * 13.7)); o.tint = lerp(own, lerp(_GardenPalA[0].rgb, _GardenPalB[0].rgb, frac(r * 13.7)), saturate(_GardenPink * 1.6 - r * .6)) * v.color.g; o.winter = 0; }
            return o;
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
            struct Varyings { float4 position : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; half4 tint : COLOR; };
            Varyings Vert(Attributes v) { Leaf l = Place(v); Varyings o; o.world = l.world; o.position = TransformWorldToHClip(l.world); o.normal = l.normal; o.tint = half4(l.tint, l.winter); return o; }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 N = normalize(i.normal), V = GetWorldSpaceNormalizeViewDir(i.world); half3 a = lerp(i.tint.rgb, half3(.92,.955,1), i.tint.a * smoothstep(.05, .45, N.y));
                return half4(GardenFog(GardenLight(a, 1, N, V, i.world, i.position, .04, 12, 0, .35, .8), i.world), 1);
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
            float4 Vert(Attributes v) : SV_POSITION { Leaf l = Place(v); return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(l.world, l.normal, _LightDirection))); }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Vert(Attributes v) : SV_POSITION { return TransformWorldToHClip(Place(v).world); }
            half Frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormalsOnly"
            Tags { "LightMode"="DepthNormalsOnly" }
            ZWrite On Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            struct Varyings { float4 position : SV_POSITION; float3 normal : TEXCOORD0; };
            Varyings Vert(Attributes v) { Leaf l = Place(v); Varyings o; o.position = TransformWorldToHClip(l.world); o.normal = l.normal; return o; }
            half4 Frag(Varyings i) : SV_Target { return half4(normalize(i.normal), 0); }
            ENDHLSL
        }
    }
}
