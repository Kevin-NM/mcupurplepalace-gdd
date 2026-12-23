// Sky of level 09, one shader for every zone. Three gradient colours plus zone weights (city, canyon, cloud, fortress) and the clean morning, all set by FiberWorld each frame.
Shader "Library/NetSky"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Background" "Queue"="Background" }
        Pass
        {
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "LibraryCommon.hlsl"
            float4 _LibNetTop, _LibNetMid, _LibNetGlow, _LibNetA, _LibNetB, _LibNetW, _LibNetClean;   // _LibNetClean.xyz sun direction, w clean amount
            struct Varyings { float4 position : SV_POSITION; float3 dir : TEXCOORD0; };
            Varyings Vert(float3 p : POSITION) { Varyings o; float3 w = TransformObjectToWorld(p); o.dir = w - _WorldSpaceCameraPos; o.position = TransformWorldToHClip(w); return o; }
            float H1(float n) { return frac(sin(n * 127.1) * 43758.5453); }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir); float t = _Time.y, y = d.y, az = atan2(d.x, d.z) * 57.29578; float4 w = _LibNetW; float clean = _LibNetClean.w;
                half3 c = lerp(_LibNetGlow.rgb, _LibNetMid.rgb, smoothstep(-.04, .22, y)); c = lerp(c, _LibNetTop.rgb, smoothstep(.12, .75, y));
                // stars and a slow nebula at night
                float night = (1 - clean) * (1 - .75 * w.z); float3 g = floor(d * 150); float star = step(.9965, LibHash(g)); c += star * night * smoothstep(.05, .35, y) * (.5 + .5 * sin(t * 2 + g.x)) * half3(.8, .9, 1.1);
                float n = LibNoise(d * 3.2 + t * .012) * .6 + LibNoise(d * 7.5) * .4; c += pow(smoothstep(.42, .85, n), 1.6) * lerp(_LibNetB.rgb, _LibNetA.rgb, smoothstep(-.4, .4, d.x)) * .26 * night * smoothstep(-.05, .3, y);
                // curtains of data: thin vertical threads that brighten and fade
                float k = az / 2.4, id = floor(k), thread = smoothstep(.5, .1, abs(frac(k) - .5)) * pow(H1(id), 6); c += thread * smoothstep(.02, .14, y) * smoothstep(.62, .12, y) * (.35 + .65 * frac(H1(id + 3) + t * .05)) * _LibNetA.rgb * .55 * (w.x + w.y * .6);
                // far mountains of light: three hazy layers, each paler than the one in front
                for (int l = 0; l < 3; l++)
                {
                    float spike = .01; if (w.w > .01) { float q2 = az / (9.0 - l * 2.2) + l * 5.3, a2 = floor(q2), f2 = abs(frac(q2) - .5) * 2; spike = .012 + (.05 + .20 * H1(a2 + l * 7)) * saturate(1.15 - f2 * (1.5 + H1(a2 + 3))) * (f2 < .22 ? 1.25 : 1); }
                    float s = l == 0 ? 3.4 : l == 1 ? 2.1 : 1.3, q = az / s + l * 17.3, a = floor(q), f = frac(q);
                    float block = .02 + .15 * pow(H1(a + l * 53), 2.2) * (1.25 - l * .25), ridge = .02 + .13 * LibNoise(float3(az * .07 + l * 9, l, 1)) + .04 * LibNoise(float3(az * .3, l, 5));
                    float h = block * (w.x + clean) + ridge * (w.y + w.z * .6) + spike * w.w; h *= 1 + .25 * (2 - l) * .4;
                    float in_ = smoothstep(h + .002, h - .002, y);
                    half3 tone = lerp(_LibNetMid.rgb, _LibNetGlow.rgb, .35 + .25 * (2 - l) * .5) * (.42 + .22 * (2 - l) * .5 + clean * .38);
                    float2 win = float2(f * 7, y * 150); float lit = step(.80, LibHash(float3(floor(win) + a * 11, l))) * step(.25, frac(win.x)) * step(.35, frac(win.y));
                    tone += lit * (w.x * .55) * lerp(_LibNetA.rgb, _LibNetB.rgb, H1(a)) * smoothstep(0, .02, y) * (.35 + .25 * l);
                    c = lerp(c, tone, in_ * (l == 0 ? .55 : l == 1 ? .75 : .92));
                }
                // clouds in the cloud zone and on the clean morning
                float cl = LibNoise(float3(d.xz / (abs(y) + .16) * 1.4 + t * .015, 2)) * .6 + LibNoise(float3(d.xz / (abs(y) + .16) * 3.7, 8)) * .4; c = lerp(c, _LibNetGlow.rgb * 1.1 + .06, smoothstep(.50, .78, cl) * smoothstep(.02, .2, y) * smoothstep(.75, .3, y) * (w.z * .7 + clean * .55));
                float sun = saturate(dot(d, _LibNetClean.xyz)); c += (pow(sun, 900) * 5 + pow(sun, 40) * .42 + pow(sun, 6) * .16) * half3(1, .80, .52) * (clean + w.z * .55);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
