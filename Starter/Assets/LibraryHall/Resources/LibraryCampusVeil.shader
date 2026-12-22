// See-through things of the campus. _Mode 0 the film in a doorway (_State 0 sealed, 1 open, 2 clean), 1 a bank of mist that lifts when its spot is clean, 2 a beam of light, 3 a bubble round a friend
Shader "Library/CampusVeil"
{
    Properties { _Mode ("Mode", Float) = 0 _State ("State", Float) = 1 _Color ("Colour", Color) = (1,1,1,1) _BaseMap ("Mask", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "LibraryCampus.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float _Mode, _State; half4 _Color; float4 _BaseMap_ST;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; float3 normal : TEXCOORD2; float seed : TEXCOORD3; half4 color : COLOR; };
            Varyings Vert(float3 p : POSITION, float3 n : NORMAL, float2 uv : TEXCOORD0, half4 c : COLOR)
            {
                Varyings o; float3 origin = TransformObjectToWorld(float3(0,0,0)); o.world = TransformObjectToWorld(p); o.seed = frac(dot(origin, float3(.31, .57, .73)));
                if (_Mode > .5 && _Mode < 1.5)                                       // a card that turns to the camera and drifts
                {
                    float k = length(UNITY_MATRIX_M._m00_m10_m20), t = _Time.y; float3 r = normalize(cross(float3(0,1,0), origin - _WorldSpaceCameraPos) + 1e-4);
                    o.world = origin + (r * p.x * 1.7 + float3(0,1,0) * p.y * .8) * k + float3(sin(t * .21 + o.seed * 20), .15 * sin(t * .5 + o.seed * 9), cos(t * .17 + o.seed * 31)) * .9;
                }
                o.position = TransformWorldToHClip(o.world); o.normal = TransformObjectToWorldNormal(n); o.uv = uv; o.color = c; return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float t = _Time.y; float3 V = normalize(_WorldSpaceCameraPos - i.world);
                if (_Mode < .5)
                {
                    float2 q = i.uv - .5; float r = length(q) * 2, a = atan2(q.y, q.x); float open = _State;
                    float n = LibNoise(float3(cos(a + r * 3 - t * .5) * 2.2 + 5, sin(a + r * 3 - t * .5) * 2.2 + 5, r * 3 - t * .35)), m = LibNoise(float3(q * 9, t * .4));
                    half3 fog = lerp(half3(.11, .03, .24), half3(.52, .20, .95), n * n * 1.5), gold = lerp(half3(.95, .45, .14), half3(1.0, .90, .55), n), sky = lerp(half3(.30, .80, .74), half3(.95, 1.0, .90), n);
                    half3 c = open < .5 ? fog * .60 : open < 1.5 ? fog + pow(saturate(1 - abs(n * 2 - 1)), 9) * half3(1.0, .62, 1.0) * .8 : half3(1.0, .80, .46) * (.8 + 1.4 * smoothstep(.72, .80, m) * smoothstep(1, .2, i.uv.y));
                    float edge = smoothstep(1.06, .80, r), al = open < .5 ? .97 : open < 1.5 ? .90 : (.05 + .20 * smoothstep(.62, .78, n)) * saturate(1.05 - i.uv.y);
                    if (open < .5) { float2 g = abs(frac(i.uv * float2(4, 5) + float2(0, frac(floor(i.uv.x * 4) * .5))) - .5); c += smoothstep(.44, .49, max(g.x, g.y)) * half3(.16, .08, .30); }
                    al = saturate(al * (.55 + edge)); c *= lerp(1, 1.25, open > .5); return half4(CampFinish(c, i.world) * al, al);
                }
                if (_Mode < 1.5)
                {
                    float4 c = CampAt(i.world); float2 q = i.uv - .5; float r = saturate(1 - length(q) * 2.05), n = LibNoise(float3(i.uv * 3.4 + i.seed * 30, t * .16)) * .6 + LibNoise(float3(i.uv * 8 - i.seed * 9, t * .23)) * .4;
                    float near = saturate((distance(i.world, _WorldSpaceCameraPos) - 1.5) / 5), a = smoothstep(.10, .85, r * (.45 + n)) * _Color.a * near * saturate(_Mode > .5 && _State > .5 ? c.r * 1.2 : 1);
                    half3 col = lerp(_Color.rgb * .55, _Color.rgb * 1.35, n) ; return half4(CampFinish(col, i.world) * a, a);
                }
                if (_Mode < 2.5) { float rim = pow(abs(dot(V, normalize(i.normal))), 1.6), k = rim * pow(saturate(1 - i.uv.y), 1.4) * (.7 + .4 * LibNoise(i.world * .6 + t * .2)) * _Color.a; return half4(_Color.rgb * k, 0); }
                float3 N = normalize(i.normal); float f = pow(1 - abs(dot(N, V)), 1.8), n = LibNoise(i.world * 1.3 + float3(0, -t * .5, 0)); half3 col = lerp(half3(.16, .05, .34), half3(.62, .30, 1.0), n) + pow(saturate(dot(reflect(-V, N), normalize(float3(.4, .8, -.5)))), 40) * 1.2;
                float al = saturate(.34 + .5 * f + .2 * n) * _Color.a; return half4(CampFinish(col, i.world) * al, al);
            }
            ENDHLSL
        }
    }
}
