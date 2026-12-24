// The pond: clear stylised water with cut paper ripples, and in winter plates of ice that snap into place one after another as the wave runs over them.
Shader "Library/Pond"
{
    Properties { _BaseMap ("Marks: ripples, light net, frost", 2D) = "black" {} _Falls ("Waterfall", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-50" }
        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Off ZWrite On
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "LibraryGarden.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; float _Falls;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; float3 world : TEXCOORD0; float2 uv : TEXCOORD1; float3 normal : TEXCOORD2; };
            Varyings Vert(float3 p : POSITION, float3 n : NORMAL, float2 uv : TEXCOORD0) { Varyings o; o.world = TransformObjectToWorld(p); o.position = TransformWorldToHClip(o.world); o.uv = uv; o.normal = TransformObjectToWorldNormal(n); return o; }
            // depth ready for ComputeWorldSpacePosition: OpenGL ES keeps 0..1 in the texture but wants -1..1 here
            float Seen(float2 uv) { float d = SampleSceneDepth(uv);
                #if !UNITY_REVERSED_Z
                d = lerp(UNITY_NEAR_CLIP_VALUE, 1, d);
                #endif
                return d; }
            float2 Rand(float2 c) { return frac(sin(float2(dot(c, float2(127.1, 311.7)), dot(c, float2(269.5, 183.3)))) * 43758.5453); }
            /// plates of ice: centre of the nearest cell and distance to its edge
            void Plates(float2 p, out float2 centre, out float edge)
            {
                float2 n = floor(p), f = frac(p), mg = 0, mr = 0; float md = 8;
                for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { float2 g = float2(i, j), r = g + Rand(n + g) - f; float d = dot(r, r); if (d < md) { md = d; mr = r; mg = g; } }
                centre = p + mr; md = 8;
                for (int k = -2; k <= 2; k++) for (int l = -2; l <= 2; l++) { float2 g = mg + float2(l, k), r = g + Rand(n + g) - f; if (dot(mr - r, mr - r) > 1e-5) md = min(md, dot(.5 * (mr + r), normalize(r - mr))); }
                edge = md;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 q = i.world - _GardenBase.xyz, V = GetWorldSpaceNormalizeViewDir(i.world); float t = _Time.y; float2 uv = GetNormalizedScreenSpaceUV(i.position);
                float2 flat = _Falls > .5 ? float2(i.uv.x * 1.1, i.uv.y * 4.6) : q.xz; float2 c; float edge; Plates(flat * 1.15, c, edge); c /= 1.15; edge /= 1.15;
                float3 cw = _Falls > .5 ? i.world : float3(c.x, q.y, c.y) + _GardenBase.xyz; float h = Rand(floor(c * 7)).x;
                float s = GardenPick(_GardenTurn.y, cw), was = GardenPick(_GardenTurn.x, cw), age = GardenStill() ? 9 : GardenAge(cw) - h * .22 - .05; if (age < 0) { float x = s; s = was; was = x; age = 9; }
                half4 one = GardenOne(s); half frozen = one.w, snap = (abs(s - was) > .5 && age > 0 && (s > 2.5 || was > 2.5)) ? saturate(1 - age / .30) : 0;
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world)); half shade = saturate(1 - (1 - sun.shadowAttenuation) / max(_MainLightShadowParams.x, .05)); shade = lerp(1, lerp(shade, 1, GetMainLightShadowFade(i.world)), _LibSun.a);
                half3 day = _LibSun.rgb * .55 * lerp(.45, 1, shade) + _LibSky.rgb * .75; half3 col;
                float raw = Seen(uv); float3 floor_ = ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP); float deep = max(0, i.world.y - floor_.y), run = max(0, distance(floor_, i.world));
                if (frozen > .5)
                {
                    float grow = saturate(age / .16); half3 mark = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, flat * .13).rgb, frost = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, flat * .31 + 3).rgb;
                    float drift = smoothstep(.52, .56, LibNoise(float3(flat * .42, 5)) * .7 + LibNoise(float3(flat * 1.6, 9)) * .3); float line_ = smoothstep(.030, .008, edge) * step(h, .75), crack = smoothstep(.80, .98, mark.g) * .7;
                    half3 under = SampleSceneColor(uv + (h - .5) * .012) * half3(.62,.86,1);
                    half3 ice = lerp(half3(.46,.72,.90), half3(.64,.82,.97), .35 * frost.b + .5 * h); ice = lerp(ice, under, _Falls > .5 ? 0 : .30 * exp(-deep * .7)); ice = lerp(ice, half3(.95,.98,1), saturate(line_ * .55 + crack * .55 + frost.b * .22)); ice = lerp(ice, half3(.82,.89,.99), drift * .85);
                    if (_Falls > .5) { float rib = abs(frac(i.uv.x * 7 + .3 * LibNoise(float3(i.uv * float2(6, 2), 2))) - .5) * 2; ice = lerp(half3(.52,.76,.94), half3(.96,.985,1), smoothstep(.2, .9, rib)); }
                    float3 N = normalize(float3((h - .5) * .10, 1, (frac(h * 9) - .5) * .10)); if (_Falls > .5) N = normalize(i.normal);
                    half gl = pow(saturate(dot(N, SafeNormalize(sun.direction + V))), 90) * (1 - drift) * shade; half fr = pow(1 - saturate(dot(N, V)), 4) * (1 - drift * .7);
                    col = ice * day + gl * _LibSun.rgb * .9 + fr * _LibFog.rgb * .45;
                    col = lerp(half3(1,1,1), col, step(.01, grow) * smoothstep(0, .5, grow + edge * 2)); col += snap * half3(.35,.45,.5);
                }
                else
                {
                    float2 w = flat * .9; float n0 = LibNoise(float3(w + t * .25, t * .3)), nx = LibNoise(float3(w + float2(.18, 0) + t * .25, t * .3)), nz = LibNoise(float3(w + float2(0, .18) + t * .25, t * .3)); float3 N = normalize(float3((n0 - nx) * .5, 1, (n0 - nz) * .5));
                    half3 shallow = half3(.62,.95,.86) * one.x + half3(.42,.88,.74) * one.y + half3(.86,.80,.58) * one.z, body = half3(.16,.56,.62) * one.x + half3(.05,.42,.46) * one.y + half3(.24,.36,.36) * one.z;
                    if (_Falls > .5)
                    {
                        float2 f = i.uv; float st = LibNoise(float3(f.x * 13, f.y * 5 - t * 3.6, 1)) * .6 + LibNoise(float3(f.x * 30, f.y * 9 - t * 5, 7)) * .4; float side = min(f.x, 1 - f.x);
                        clip(side - .03 - .05 * LibNoise(float3(f.y * 6 - t * 2, f.x > .5, 2))); col = lerp(body * 1.5, half3(.95,1,1), smoothstep(.45, .58, st)) * day; col = lerp(col, day * .95, smoothstep(.09, .04, side) * .7); col = lerp(col, day, smoothstep(.86, .99, f.y));
                    }
                    else
                    {
                        float2 bent = uv + N.xz * .035 * saturate(run * .6); float3 f2 = ComputeWorldSpacePosition(bent, Seen(bent), UNITY_MATRIX_I_VP); if (f2.y > i.world.y) bent = uv; else run = max(.01, distance(f2, i.world));
                        half3 under = SampleSceneColor(bent) * shallow * 1.12; col = lerp(under, body * day * 1.15, saturate(1 - exp(-run * .42)) * .82);
                        half3 a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, flat * .15 + float2(t * .012, sin(t * .5 + flat.x) * .004)).rgb, b = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, flat * .11 + float2(-t * .009, .37 + cos(t * .4 + flat.x) * .004)).rgb;
                        half3 net = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, flat * .19 + N.xz * .05 + t * .008).rgb; col += net.g * .10 * day * lerp(.4, 1, shade);
                        half fr = pow(1 - saturate(dot(N, V)), 4); col = lerp(col, _LibFog.rgb * .95, fr * .62);
                        half patchy = smoothstep(.46, .62, LibNoise(float3(flat * .34 + t * .05, 4))), near_ = exp(-distance(i.world, _WorldSpaceCameraPos) * .05); half ink = smoothstep(.35, .65, a.r) * patchy * (.25 + .75 * near_); col = lerp(col, day * half3(.98,1,1), ink * .5);
                        half gl = pow(saturate(dot(N, SafeNormalize(sun.direction + V))), 220) * shade; col += gl * _LibSun.rgb * 1.6;
                        float lap = .055 + .035 * sin(t * 1.3 + LibNoise(float3(flat * 1.7, 3)) * 9); 
                        #if UNITY_REVERSED_Z
                        half foam = step(deep, lap) * step(.0005, raw);
                        #else
                        half foam = step(deep, lap) * step(raw, .999);
                        #endif
                        col = lerp(col, day * half3(1,1,.98), foam * .85);
                    }
                    col = lerp(col, half3(1,1,1), snap * smoothstep(.10, .0, edge)); col += snap * snap * .25;
                }
                half lip, sh; GardenSeason(i.world, lip, sh); col = lerp(col, half3(1.3,1.3,1.28), lip) * lerp(1, sh, .6);
                return half4(GardenFog(col, i.world), 1);
            }
            ENDHLSL
        }
    }
}
