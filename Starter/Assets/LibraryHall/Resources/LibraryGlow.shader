// Additive light shapes. _Mode 0 soft card, 1 moon shaft, 2 lantern cone, 3 ghost track, 4 dust, 5 flame, 6 night sky, 7 halo, 8 picture, 9 streak,
// 10 fibre pulses running along the lane (uv.y in metres), 11 hexagon phase membrane, 12 falls of light, 13 moving chevrons, 14 shield bubble
Shader "Library/Glow"
{
    Properties
    {
        _BaseMap ("Mask", 2D) = "white" {}
        [HDR] _Color ("Light", Color) = (1,1,1,1)
        _Mode ("Mode", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "LibraryCommon.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; half4 _Color; float _Mode;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; float3 normal : TEXCOORD2; half4 color : COLOR; float seed : TEXCOORD3; };
            Varyings Vert(float3 p : POSITION, float3 n : NORMAL, float2 uv : TEXCOORD0, half4 c : COLOR)
            {
                Varyings o; o.world = TransformObjectToWorld(p);
                if (_Mode == 5 || _Mode == 7)
                {
                    p *= length(UNITY_MATRIX_M._m01_m11_m21);
                    float3 origin = TransformObjectToWorld(float3(0,0,0)), r = UNITY_MATRIX_V[0].xyz;
                    o.world = origin + r * p.x + (_Mode == 5 ? float3(0,1,0) : UNITY_MATRIX_V[1].xyz) * p.y;
                }
                o.seed = dot(TransformObjectToWorld(float3(0,0,0)), float3(3.1,5.7,7.3));
                o.position = TransformWorldToHClip(o.world); o.normal = TransformObjectToWorldNormal(n); o.uv = uv; o.color = c; return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half k = 1; half3 col = _Color.rgb; float3 V = normalize(_WorldSpaceCameraPos - i.world); float t = _Time.y;
                if (_Mode == 0 || _Mode == 7) k = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).r * i.color.a;
                else if (_Mode == 1)
                {
                    float edge = smoothstep(0, .22, i.uv.y) * smoothstep(1, .78, i.uv.y), fall = smoothstep(0, .06, i.uv.x) * pow(1 - i.uv.x, 1.15);
                    float n = LibNoise(i.world * 1.1 + float3(t * .12, -t * .05, 0)) * .6 + LibNoise(i.world * 2.7 - t * .08) * .4;
                    k = edge * fall * (.35 + n) * smoothstep(.05, .5, abs(dot(V, normalize(i.normal))));
                }
                else if (_Mode == 2)
                {
                    float rim = pow(abs(dot(V, normalize(i.normal))), .8);
                    k = rim * pow(1 - i.uv.y, 1.5) * (.55 + .7 * LibNoise(i.world * 3 + t * .25));
                }
                else if (_Mode == 3)
                {
                    float b = LibBeam(i.world) * _LibLampOn.x;
                    k = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).r * (b * (1.1 + .35 * sin(t * 4 + i.seed)) + .012);
                }
                else if (_Mode == 4)
                {
                    float moon = smoothstep(.55, .9, sin(i.world.z * 1.46 - 3.1 + i.world.y * .12) * .5 + .5) * smoothstep(-3, 5, i.world.x - 1800);
                    k = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).r * i.color.a;
                    col = k * (LibBeam(i.world) * _LibLampOn.x * half3(2.6,1.7,.7) + moon * half3(.28,.45,.9) + .04 * half3(.5,.6,1)); k = 1;
                }
                else if (_Mode == 5)
                {
                    float2 p = float2(i.uv.x * 2 - 1, i.uv.y);
                    p.x += (LibNoise(float3(i.seed, p.y * 2.5 - t * 3, 0)) - .5) * p.y * .9;
                    float w = .62 * sqrt(saturate(p.y * 2.6)) * pow(saturate(1 - p.y), .75) * (.9 + .1 * sin(t * 13 + i.seed));
                    float o = smoothstep(w, w * .55, abs(p.x)), c = smoothstep(w * .6, w * .15, abs(p.x)) * smoothstep(.75, .25, p.y);
                    col = o * _Color.rgb * half3(1,.62,.28) + c * _Color.rgb; k = smoothstep(0, .08, p.y);
                }
                else if (_Mode == 6)
                {
                    float2 q = i.world.zy; float y = saturate((q.y - 98) / 13);
                    float cloud = LibNoise(float3(q * float2(.35,.9) + t * .03, 1)) * .65 + LibNoise(float3(q * float2(.8,2) + t * .05, 4)) * .35;
                    col = lerp(half3(.10,.24,.52), half3(.03,.07,.26), y) + pow(cloud, 2) * half3(.16,.26,.46);
                    float star = step(.994, LibHash(floor(float3(q * 5, 2)))) * (.5 + .5 * sin(t * 2 + q.x * 9)); col += star * .8;
                    float m = distance(q, float2(16.2, 106.8)); float hill = 100.6 + 1.5 * LibNoise(float3(q.x * .22, 0, 7)), pine = abs(frac(q.x * .55) - .5) * 2; hill += (1 - pine) * 1.9 * LibHash(float3(floor(q.x * .55), 3, 1)) + .3 * abs(frac(q.x * 2.1) - .5);
                    col *= .78; col += smoothstep(1.35, 1.2, m) * half3(2.2,2.3,2.0) + .35 / (1 + m * m * .35) * half3(.6,.8,1.2);
                    col = lerp(half3(.012,.024,.07), col, smoothstep(hill - .05, hill + .05, q.y));
                }
                else if (_Mode == 8) col = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _Color.rgb;
                else if (_Mode == 9) { k = smoothstep(0, .5, i.uv.y) * smoothstep(1, .5, i.uv.y) * i.color.a; col *= i.color.rgb; }
                else if (_Mode == 10)
                {
                    float edge = smoothstep(0, .35, i.uv.x) * smoothstep(1, .65, i.uv.x);
                    float a = frac(i.uv.y / 9 - t * 4.2), b = frac(i.uv.y / 2.6 - t * 9 + i.uv.x * .3);
                    k = edge * (.16 + 1.3 * pow(a, 10) + .45 * pow(b, 24));
                }
                else if (_Mode == 11)
                {
                    float2 p = i.uv * float2(13, 7) * _BaseMap_ST.xy + float2(0, t * .4), r = float2(1, 1.732), h = r * .5;
                    float2 a = (frac(p / r) - .5) * r, b = (frac((p - h) / r) - .5) * r, g = dot(a, a) < dot(b, b) ? a : b;
                    float d = max(dot(abs(g), float2(.5, .866)), abs(g.x));
                    float cell = smoothstep(.40, .49, d), scan = pow(frac(i.uv.y * 1.5 - t * .7), 14);
                    float rim = smoothstep(.07, 0, min(min(i.uv.x, 1 - i.uv.x), 1 - i.uv.y));
                    k = (.10 + .55 * cell + .35 * scan + .9 * rim) * (.85 + .15 * sin(t * 9 + p.y * 2)) * i.color.a;
                }
                else if (_Mode == 12)
                {
                    float x = i.uv.x * 26, id = floor(x), r = LibHash(float3(id, i.seed, 3)), f = frac(i.uv.y * (1.2 + r) + t * (.35 + r * .5) + r * 7);
                    k = smoothstep(.5, .12, abs(frac(x) - .5)) * (.10 + .9 * pow(f, 5)) * smoothstep(0, .12, i.uv.y) * smoothstep(1, .93, i.uv.y) * smoothstep(0, .08, i.uv.x) * smoothstep(1, .92, i.uv.x);
                }
                else if (_Mode == 13)
                {
                    float v = frac(i.uv.y + abs(i.uv.x - .5) * .8 - t * 1.7); k = smoothstep(.40, .46, v) * smoothstep(.86, .80, v) * smoothstep(0, .08, i.uv.x) * smoothstep(1, .92, i.uv.x) + .10;
                }
                else if (_Mode == 14)
                {
                    float2 p = i.uv * float2(22, 12), r = float2(1, 1.732), h = r * .5; float2 a = (frac(p / r) - .5) * r, b = (frac((p - h) / r) - .5) * r, g = dot(a, a) < dot(b, b) ? a : b;
                    float d = max(dot(abs(g), float2(.5, .866)), abs(g.x)), rim = pow(1 - abs(dot(V, normalize(i.normal))), 2.2); k = (rim * 1.1 + smoothstep(.42, .49, d) * (.16 + .5 * rim)) * (.85 + .15 * sin(t * 7 + i.uv.y * 20)) * i.color.a;
                }
                return half4(col * k, 0);
            }
            ENDHLSL
        }
    }
}
