// Everything that glows or warns in the last fight. Premultiplied, so one pass can cover or add light.
// _Mode 0 picture with alpha, 1 landing mark, 2 shock wave, 3 fog card, 4 searchlight beam, 5 lane that will be swept, 6 letters (red channel), 7 red ink (alpha channel),
// 8 timing ring, 9 trail, 10 blob shadow, 11 soft light, 12 loose sheets, 13 folded confetti (colour from uv.x, shade from uv.y)
Shader "Library/Showdown"
{
    Properties
    {
        _BaseMap ("Picture", 2D) = "white" {}
        [HDR] _Color ("Colour", Color) = (1,1,1,1)
        _Mode ("Mode", Float) = 0
        _Fill ("Progress", Float) = 0
        _Glow ("Extra light", Float) = 0
        _Offset ("Depth offset", Float) = 0
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("Depth test", Float) = 4
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            ZTest [_ZTest]
            Cull Off
            Offset [_Offset], [_Offset]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "LibraryCommon.hlsl"
            #include "LibraryGate.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; half4 _Color; float _Mode, _Fill, _Glow, _Offset;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; float3 normal : TEXCOORD2; half4 color : COLOR; float seed : TEXCOORD3; };
            Varyings Vert(float3 p : POSITION, float3 n : NORMAL, float2 uv : TEXCOORD0, half4 c : COLOR)
            {
                Varyings o; o.world = TransformObjectToWorld(p);
                if (_Mode == 3 || _Mode == 11)
                {
                    float2 s = float2(length(UNITY_MATRIX_M._m00_m10_m20), length(UNITY_MATRIX_M._m01_m11_m21));
                    o.world = TransformObjectToWorld(float3(0,0,0)) + UNITY_MATRIX_V[0].xyz * p.x * s.x + UNITY_MATRIX_V[1].xyz * p.y * s.y;
                }
                o.seed = frac(dot(TransformObjectToWorld(float3(0,0,0)), float3(.31, .57, .73)));
                o.position = TransformWorldToHClip(o.world); o.normal = TransformObjectToWorldNormal(n); o.uv = uv; o.color = c; return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float t = _Time.y; half3 col = _Color.rgb; float a = _Color.a; float2 uv = TRANSFORM_TEX(i.uv, _BaseMap); float2 q = i.uv * 2 - 1; float r = length(q);
                if (_Mode == 0) { half4 s = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv); col *= s.rgb * i.color.rgb; a *= s.a * i.color.a; }
                else if (_Mode == 1)
                {
                    // hatched disc that fills up to the moment it lands
                    float edge = smoothstep(1, .97, r), rim = smoothstep(.86, .90, r) * edge, body = edge * step(r, _Fill * .97), lead = smoothstep(.05, 0, abs(r - _Fill * .95)) * edge;
                    float hatch = smoothstep(.42, .50, abs(frac((q.x + q.y) * 3.2 - t * .8) - .5) * 1.0 + .18);
                    float dark = smoothstep(1.08, 1.0, r) * smoothstep(.80, .86, r);
                    a *= saturate(edge * .30 + body * (.30 + .18 * hatch) + rim * .75 + lead * .6);
                    col = lerp(col, half3(1, .95, .90), rim * .55 + lead * .7) ; col = lerp(col, half3(.10, .01, .06), dark * .0);
                }
                else if (_Mode == 2)
                {
                    float v = i.uv.y, crest = smoothstep(.62, .92, v + .10 * sin(i.uv.x * 160 + t * 9)), foot = smoothstep(.30, .0, v);
                    float lines_ = smoothstep(.38, .5, abs(frac(i.uv.x * 90) - .5)); col = lerp(col * (.55 + .5 * v), half3(1.35, 1.25, 1.2), crest * .85); col += half3(.9, .7, 1) * foot * .35; a *= saturate(.80 + crest) * (.86 + .14 * lines_);
                }
                else if (_Mode == 3)
                {
                    float n = LibNoise(i.world * .16 + float3(t * .10, -t * .03, t * .05)) * .65 + LibNoise(i.world * .42 - t * .07) * .35;
                    float m = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).r; float near = saturate((distance(i.world, _WorldSpaceCameraPos) - 4) / 7);
                    float lit = GateBeam(i.world); a *= saturate(m * (.35 + 1.15 * n) * 1.35) * near * (1 - .90 * saturate(lit * 1.5)); col = col * (.62 + .65 * n) + lit * half3(.50, .46, .36) * .55;
                }
                else if (_Mode == 4)
                {
                    float3 V = normalize(_WorldSpaceCameraPos - i.world); float face = pow(abs(dot(V, normalize(i.normal))), 1.6);
                    float n = .55 + .6 * LibNoise(i.world * .5 + float3(0, -t * .25, t * .3)); float k = face * pow(saturate(1 - i.uv.y), 1.25) * smoothstep(0, .02, i.uv.y) * n; float near = saturate((distance(i.world, _WorldSpaceCameraPos) - 1.5) / 5);
                    return half4(col * k * a * near, 0);
                }
                else if (_Mode == 5)
                {
                    float chev = smoothstep(.30, .36, abs(frac(i.uv.y * _Fill - t * 1.6 + abs(q.x) * .30) - .5) * 1.0 + .10), side = smoothstep(.90, .94, abs(q.x)); a *= saturate(.22 + .34 * chev + .6 * side) * smoothstep(1, .92, i.uv.y);
                }
                else if (_Mode == 6) { float m = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).r; col *= i.color.rgb; a *= m * i.color.a; }
                else if (_Mode == 7) { float m = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a; a *= m * i.color.a; }
                else if (_Mode == 8)
                {
                    // a wide ring closes on a fixed one; the fixed one carries the good zone
                    float target = .34, w = .030, outer = smoothstep(w, w * .55, abs(r - _Fill)), fixed_ = smoothstep(.055, .035, abs(r - target)); a *= saturate(outer + fixed_ * .80 + .10 * step(r, target)); col = lerp(col, half3(1.3, 1.28, 1.2), outer * .85);
                }
                else if (_Mode == 9) { float k = smoothstep(0, .5, i.uv.y) * smoothstep(1, .5, i.uv.y); a *= k * i.color.a; col *= i.color.rgb; }
                else if (_Mode == 10) a *= smoothstep(1, .15, r);
                else if (_Mode == 11) { float k = pow(saturate(1 - r), 2.2); return half4(col * k * a, 0); }
                else if (_Mode == 12) { col *= SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb * (.72 + .28 * abs(normalize(i.normal + 1e-4).y)); a = 1; }
                else if (_Mode == 13) { float k = i.uv.x * 4; half3 c = k < 1 ? half3(1,.26,.24) : k < 2 ? half3(1,.66,.10) : k < 3 ? half3(.20,.74,.42) : half3(.22,.52,1); col *= c * i.uv.y; a = 1; }
                return half4(col * a, a * (1 - _Glow));
            }
            ENDHLSL
        }
    }
}
