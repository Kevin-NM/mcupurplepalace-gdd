// Digital city of level 09. _Mode 0 facades with windows (uv in metres), 1 the floor far below, 2 soft clouds, 3 server cliffs.
// Colours, zone weights and the floor height are globals owned by FiberWorld: _LibNetA/_LibNetB accents, _LibNetW city/canyon/cloud/fortress, _LibNetO level origin + floor height.
Shader "Library/Net"
{
    Properties { _Mode ("Mode", Float) = 0 _Level ("Brightness", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "LibraryCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float _Mode, _Level;
        CBUFFER_END
        float4 _LibNetA, _LibNetB, _LibNetW, _LibNetO, _LibNetLow;
        struct Attributes { float3 position : POSITION; float3 normal : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; };
        struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; float3 normal : TEXCOORD2; float4 color : COLOR; nointerpolation float seed : TEXCOORD3; };
        Varyings Vert(Attributes v)
        {
            Varyings o; o.world = TransformObjectToWorld(v.position); o.position = TransformWorldToHClip(o.world); o.normal = TransformObjectToWorldNormal(v.normal);
            o.uv = v.uv; o.color = v.color; float3 at = UNITY_MATRIX_M._m03_m13_m23; o.seed = frac(dot(at, float3(.113, .057, .171))) * 17; return o;
        }
        float H2(float2 p) { p = frac(p * float2(.1031, .1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
        // colour of the air: thicker and brighter near the floor, so towers sink into light instead of ending
        half3 Haze(half3 c, float3 w)
        {
            float d = distance(w, _WorldSpaceCameraPos), h = w.y - _LibNetO.w;
            float low = saturate(exp(-max(h, 0) * .028)) * saturate(d * .02);
            c = lerp(c, _LibNetLow.rgb, low * .85);
            return lerp(c, _LibFog.rgb, 1 - exp(-d * _LibFog.a));
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            half3 Lit(half3 albedo, float3 n, float3 w, half ao)
            {
                // two coloured lights from the sides and a little sky, painted rather than physical
                half a = saturate(dot(n, normalize(float3(-.75, .25, -.55)))), b = saturate(dot(n, normalize(float3(.8, .1, .35))));
                half3 l = lerp(_LibGround.rgb, _LibSky.rgb, n.y * .5 + .5) * 1.5 + _LibNetA.rgb * a * .34 + _LibNetB.rgb * b * .30 + _LibSun.rgb * saturate(dot(n, normalize(float3(-.4, .55, -.5)))) * .9;
                return albedo * l * ao;
            }
            half4 Frag(Varyings i, bool face : SV_IsFrontFace) : SV_Target
            {
                float3 n = normalize(i.normal); if (!face) n = -n;
                float t = _Time.y; half3 c;
                if (_Mode < .5 || _Mode > 2.5)
                {
                    bool rack = _Mode > 2.5; float2 size = rack ? float2(.9, .62) : float2(1.7, 2.5);
                    float2 q = i.uv / size, cell = floor(q), f = frac(q), w = fwidth(q); float blur = saturate(max(w.x, w.y) * 1.5 - .25);
                    float r = H2(cell + i.seed * 31), r2 = H2(cell * 1.7 + i.seed * 13 + 5); float2 e = smoothstep(rack ? .10 : .20, rack ? .14 : .26, f) * smoothstep(rack ? .90 : .80, rack ? .86 : .74, f);
                    float pane = e.x * e.y, floorLit = step(.30, H2(float2(cell.y, i.seed * 7))); float on = rack ? step(.80, r) : step(.46, r) * floorLit;
                    float wall = abs(n.y) < .6;
                    half3 body = i.color.rgb * (rack ? .8 + .35 * r2 : 1);
                    c = Lit(body, n, i.world, i.color.a);
                    half3 warm = half3(1.25, .82, .42), glow = r2 < .55 ? _LibNetA.rgb * .9 : r2 < .82 ? _LibNetB.rgb : warm;
                    float blink = rack ? .55 + .45 * step(.4, frac(r * 9 + t * (.4 + r2 * 2.2))) : .8 + .2 * sin(t * (r - .4) * 5 + r2 * 40);
                    c = lerp(c, c * .35, pane * wall * (1 - blur) * .8);
                    c += glow * wall * lerp(pane * on * blink * (.55 + .7 * f.y), (rack ? .05 : .13), blur) * (rack ? .75 : .9);
                    // a ring of light climbing the tower now and then
                    float run = frac(i.uv.y * .012 - t * .11 + i.seed); c += _LibNetA.rgb * wall * pow(run, 26) * .8;
                }
                else if (_Mode < 1.5)
                {
                    float2 p = i.world.xz - _LibNetO.xz; float d = distance(i.world, _WorldSpaceCameraPos), far = saturate(d / 420);
                    // streets of the city, on the same 30 m grid the towers stand on
                    float2 g = p / 30, st = abs(frac(g + .5) - .5) * 30, id = floor(g + .5);
                    float2 lane = smoothstep(3.0, 2.2, st); float road = max(lane.x, lane.y);
                    float fx = frac(p.y * .045 + (H2(float2(id.x, 3)) > .5 ? t : -t) * .55 + H2(float2(id.x, 9))), fy = frac(p.x * .045 + (H2(float2(id.y, 5)) > .5 ? t : -t) * .55 + H2(float2(id.y, 1)));
                    float cars = lane.x * smoothstep(.55, 1, fx) * step(.9, st.x) + lane.y * smoothstep(.55, 1, fy) * step(.9, st.y);
                    half3 city = _LibNetLow.rgb * (.32 + .30 * road) + (H2(id) > .5 ? _LibNetA.rgb : _LibNetB.rgb) * cars * .9 + step(.86, H2(floor(p / 2.2))) * half3(.5,.42,.3) * (1 - road) * (1 - far) * .6;
                    // rivers of light at the bottom of the canyon
                    float bend = LibNoise(float3(p * .011, 2)) * 5 + LibNoise(float3(p * .05, 7)) * 1.2, vein = pow(abs(sin(bend * 5 + p.y * .02)), 14), flow = LibNoise(float3(p.x * .12, p.y * .05 - t * 1.4, 4));
                    half3 river = _LibNetLow.rgb * .5 + _LibNetA.rgb * vein * (.35 + 1.1 * flow) + _LibNetB.rgb * pow(abs(sin(bend * 9 + 1)), 40) * .5;
                    // cloud tops
                    float k = LibNoise(float3(p * .018 + t * .02, t * .02)) * .62 + LibNoise(float3(p * .055 - t * .03, 3)) * .28 + LibNoise(float3(p * .17, 6)) * .10;
                    half3 cloud = lerp(_LibNetLow.rgb * .50, _LibNetLow.rgb * 1.25 + .08, smoothstep(.28, .72, k)) + _LibNetB.rgb * pow(smoothstep(.55, .8, k), 2) * .35;
                    // cracked purple slag round the fortress
                    float a = abs(LibNoise(float3(p * .045 + t * .01, 1)) - .5), b = abs(LibNoise(float3(p * .13, 5 + t * .03)) - .5);
                    half3 slag = _LibNetLow.rgb * .28 + half3(1.5, .34, .22) * smoothstep(.05, .0, a) * (.55 + .45 * sin(t * 1.4 + p.x * .05)) + half3(.9, .2, .8) * smoothstep(.035, .0, b) * .5;
                    c = city * _LibNetW.x + river * _LibNetW.y + cloud * _LibNetW.z + slag * _LibNetW.w;
                    return half4(lerp(c * _Level, _LibFog.rgb, 1 - exp(-d * _LibFog.a * 1.1)), 1);
                }
                else
                {
                    float3 V = normalize(_WorldSpaceCameraPos - i.world); float puff = LibNoise(i.world * .16 + t * .05) * .6 + LibNoise(i.world * .45) * .4;
                    float up = saturate(n.y * .5 + .5 + (puff - .5) * .55); half3 shade = _LibNetLow.rgb * .55 + _LibNetA.rgb * .10, light = _LibNetLow.rgb * 1.15 + half3(.42, .36, .34) + _LibSun.rgb * .5;
                    c = lerp(shade, light, smoothstep(.25, .85, up)) + _LibNetB.rgb * pow(1 - saturate(dot(n, V)), 2) * .35;
                    float d = distance(i.world, _WorldSpaceCameraPos); return half4(lerp(c * i.color.rgb, _LibFog.rgb, 1 - exp(-d * _LibFog.a)), 1);
                }
                return half4(Haze(c * _Level, i.world), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            half Frag(Varyings i) : SV_Target { return i.position.z; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthNormalsOnly" }
            ZWrite On Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Varyings i) : SV_Target { return half4(normalize(i.normal), 0); }
            ENDHLSL
        }
    }
}
