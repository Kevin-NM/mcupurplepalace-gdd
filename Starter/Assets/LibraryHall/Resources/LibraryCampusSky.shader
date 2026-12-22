// The sky over the campus: heavy violet at the start of the term, wide and blue at the end.
Shader "Library/CampusSky"
{
    Properties { _Overcast ("Overcast", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "LibraryCommon.hlsl"
            float _Overcast; float3 _SunDirection; float4 _CampLife;
            struct Varyings { float4 position : SV_POSITION; float3 ray : TEXCOORD0; };
            Varyings Vert(float3 v : POSITION) { Varyings o; o.position = TransformObjectToHClip(v); o.ray = v; return o; }
            float Puff(float2 u, float s) { return .60 * LibNoise(float3(u, s)) + .27 * LibNoise(float3(u * 2.3, s + 4)) + .13 * LibNoise(float3(u * 5.1, s + 9)); }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.ray); float h = d.y, life = _CampLife.x, wet = _Overcast, t = _Time.y;
                half3 low0 = half3(.93, .66, .62), mid0 = half3(.52, .42, .68), top0 = half3(.17, .17, .44), low1 = half3(.82, .93, .96), mid1 = half3(.34, .66, .92), top1 = half3(.07, .30, .74);
                float k = smoothstep(0, 1, life); half3 low = lerp(low0, low1, k), mid = lerp(mid0, mid1, k), top = lerp(top0, top1, k);
                low = lerp(low, half3(.60, .65, .72), wet * .8); mid = lerp(mid, half3(.44, .50, .60), wet * .8); top = lerp(top, half3(.27, .32, .44), wet * .8);
                half3 c = h < .22 ? lerp(low, mid, smoothstep(-.03, .22, h)) : lerp(mid, top, smoothstep(.22, .85, h));
                float s = saturate(dot(d, _SunDirection)); c += (half3(1, .80, .48) * (pow(s, 10) * .22 + pow(s, 90) * .55) + smoothstep(.9966, .9972, s) * half3(3, 2.6, 1.9)) * (1 - wet) * lerp(.62, 1, k);
                // two sheets of cut-paper cloud, each with a lit lip and a shadow on the one behind
                if (h > .02)
                {
                    for (int n = 0; n < 2; n++)
                    {
                        float2 u = d.xz / (h + .22 + .14 * n) * (n ? 1.35 : .95) + float2(t * (n ? .010 : .006), n * 7); float p = Puff(u, 2 + n * 5), cover = lerp(.585 + .045 * k, .555, wet) - .10 * wet - (n ? .015 : 0), sh = Puff(u + float2(-.05, .07), 2 + n * 5);
                        float fade = smoothstep(.04, .22, h); half3 lit = lerp(lerp(half3(.96, .74, .74), half3(1, .995, .98), k), half3(.74, .78, .84), wet), dark = lerp(lerp(half3(.50, .38, .66), half3(.70, .82, .95), k), half3(.52, .57, .66), wet);
                        c = lerp(c, c * .90, smoothstep(cover - .02, cover + .02, sh) * fade * .6);
                        half3 body = lerp(dark, lit, smoothstep(cover + .012, cover + .055, p) * .55 + .45 * smoothstep(.0, .06, p - sh + .03)); c = lerp(c, body, smoothstep(cover, cover + .006, p) * fade);
                    }
                }
                
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
