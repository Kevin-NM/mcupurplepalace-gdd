// A sky per season built from three sheets of cut paper cloud with soft shadows between them. The turn tears up across it from the horizon.
Shader "Library/Garden Sky"
{
    Properties { _BaseMap ("Clouds", 2D) = "black" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Background" "Queue"="Geometry+400" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "LibraryGarden.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; float3 world : TEXCOORD0; };
            Varyings Vert(float3 p : POSITION) { Varyings o; o.world = TransformObjectToWorld(p); o.position = TransformWorldToHClip(o.world); return o; }
            half3 Paint(float s, float3 d)
            {
                half4 one = GardenOne(s); float t = _Time.y, e = saturate(d.y * 1.15);
                half3 top = half3(.30,.60,.92) * one.x + half3(.10,.44,.90) * one.y + half3(.38,.50,.78) * one.z + half3(.36,.54,.82) * one.w;
                half3 low = half3(.98,.76,.83) * one.x + half3(.66,.90,.97) * one.y + half3(1.0,.80,.55) * one.z + half3(.76,.85,.97) * one.w;
                half3 c = lerp(low, top, pow(e, .62)); c = lerp(c, lerp(low, top, floor(pow(e, .62) * 6 + .5) / 6), .45);
                half3 lit = half3(1,.95,.96) * one.x + half3(1,1,1) * one.y + half3(1,.88,.72) * one.z + half3(.86,.91,.98) * one.w, dim = half3(.93,.70,.80) * one.x + half3(.74,.88,.97) * one.y + half3(.94,.68,.52) * one.z + half3(.60,.71,.88) * one.w;
                half3 many = half3(1,1,.0) * one.x + half3(1,1,1) * one.y + half3(0,1,.0) * one.z + half3(1,1,1) * one.w; float u = atan2(d.x, d.z) / 6.28318;
                for (int k = 0; k < 3; k++)
                {
                    float y = d.y / max(length(d.xz), .05); float2 uv = float2(u * (3 - k * .5) + t * (.0011 + .0007 * k) + k * .37, (y - .10 - .16 * (2 - k)) / (.62 + .1 * k) + .1); half on = k == 0 ? many.z : k == 1 ? many.y : many.x; if (uv.y < 0 || uv.y > 1 || on < .5) continue;
                    float2 g = float2(.0004, .0016); half3 m = SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, uv, g.x, g.y).rgb, b = SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, uv + float2(-.004, .035), g.x * 6, g.y * 6).rgb, h = SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, uv + float2(.002, .022), g.x, g.y).rgb;
                    c *= 1 - .10 * b[k] * (1 - m[k]); half3 body = lerp(dim, lit, saturate(.25 + .30 * k + .8 * (uv.y - .35))); body = lerp(lit * 1.04, body, smoothstep(.1, .9, h[k])); c = lerp(c, body, m[k]);
                }
                return c;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.world - _WorldSpaceCameraPos), far_ = _GardenHeart.xyz + d * float3(100, 0, 100); float from = GardenPick(_GardenTurn.x, far_), to = GardenPick(_GardenTurn.y, far_);
                if (GardenStill()) return half4(Paint(to, d), 1);
                float n = LibNoise(d * 9) * .7 + LibNoise(d * 31) * .3, age = (_GardenWave.w - 14 - 34 * saturate(d.y * 1.1 + .1) - n * 7) / _GardenTurn.z;
                half3 c = Paint(age > 0 ? to : from, d); c = lerp(c, half3(1,1,.98), step(0, age) * step(age, .035)); if (age < 0) c *= lerp(.8, 1, saturate(-age / .08)); return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
