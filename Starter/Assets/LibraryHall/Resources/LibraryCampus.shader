// Everything that stands on the campus. The same painted surface as the levels, plus what the fog does to it and how it wakes up again.
// _Kind 0 surface, 1 window, 2 lamp, 3 leaves, 4 petals, 5 grass, 6 ground, 7 far ridge, 8 crystal, 9 fibre, 10 water, 11 cloud, 12 far town
Shader "Library/Campus"
{
    Properties
    {
        _BaseMap ("Paint", 2D) = "white" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        _Emit ("Glow", Float) = 0
        _Spec ("Highlight", Float) = .15
        _Gloss ("Highlight size", Float) = 24
        _Metal ("Brass", Float) = 0
        _Rim ("Rim", Float) = .6
        _Kind ("Kind", Float) = 0
        _Hold ("Own sickness, -1 follows the map", Float) = -1
        _Mask ("Ground plan", 2D) = "black" {}
        _Road ("Road", 2D) = "white" {}
        _Pave ("Paving", 2D) = "white" {}
        _Slab ("Slab", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "LibraryCampus.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_Mask); SAMPLER(sampler_Mask); TEXTURE2D(_Road); TEXTURE2D(_Pave); TEXTURE2D(_Slab);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _Tint; float _Emit, _Spec, _Gloss, _Metal, _Rim, _Kind, _Hold;
        CBUFFER_END
        struct Attributes { float3 position : POSITION; float3 normal : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        float3 Bend(Attributes v)
        {
            float3 p = TransformObjectToWorld(v.position); int kind = (int)(_Kind + .5);
            if (kind >= 3 && kind <= 5)
            {
                float t = _Time.y, k = kind == 3 ? .055 : .16 * v.uv.x, w = _CampWind.x;
                p.xz += k * w * float2(sin(t * 1.7 + p.x * .6 + p.z * .35) + .5 * sin(t * 3.9 + p.z * 2.1), .7 * cos(t * 1.4 + p.z * .5));
                if (kind > 3)
                {
                    float2 d = p.xz - _CampWind.yz; float l = max(length(d), .05);       // grass and flowers lean away from the visitor
                    p.xz += d / l * saturate(1.1 - l) * v.uv.x * .30 * step(abs(p.y - _CampWind.w), 2);
                    float s = saturate(CampAt(p).r * 1.3 - .2); p.y -= v.uv.y * v.uv.x * .62 * s; p.xz += v.uv.y * v.uv.x * .35 * s * float2(sin(p.x * 9), cos(p.z * 9));   // wilted
                }
            }
            if (kind == 11) p.y += .5 * sin(_Time.y * .12 + p.x * .02 + p.z * .03);
            return p;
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
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; float3 normal : TEXCOORD2; float4 color : COLOR; nointerpolation float pick : TEXCOORD3; };
            Varyings Vert(Attributes v)
            {
                Varyings o; UNITY_SETUP_INSTANCE_ID(v);
                o.world = Bend(v); o.position = TransformWorldToHClip(o.world); o.normal = TransformObjectToWorldNormal(v.normal); o.color = v.color; o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.pick = LibHash(floor(v.color.rgb * 255 + .5) + 3.7);          // one number per pane; worked out per pixel it would shimmer
                return o;
            }
            half3 Tile(TEXTURE2D_PARAM(t, s), float2 uv) { half4 c = SAMPLE_TEXTURE2D(t, s, uv); return c.rgb; }
            half3 Ground(float3 p, float3 N, out half spec)
            {
                float2 q = p.xz; float4 m = SAMPLE_TEXTURE2D(_Mask, sampler_Mask, (q - _CampBox.xy) * _CampBox.zw); m = (m - .5) * 12;   // metres to road, path, wall, court
                float2 uv = (q - _CampBox.xy) * _CampBox.zw; if (any(uv < 0) || any(uv > 1)) m = 6;
                float n = LibNoise(float3(q * .9, 3)), f = LibNoise(float3(q * 4.3, 7));
                half3 a = Tile(TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap), q / 9.0), b = Tile(TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap), float2(-q.y, q.x) / 23.0 + .37);
                half3 grass = lerp(a, b, .45) * lerp(half3(.86, .92, .74), half3(1.10, 1.02, .80), LibNoise(float3(q * .07, 1)));
                float wear = saturate(1 - (min(m.r, m.g) + (n - .5) * 1.1) / 1.1); grass = lerp(grass, half3(.50, .40, .20) * (.8 + .4 * f), wear * .55);
                half3 road = Tile(TEXTURE2D_ARGS(_Road, sampler_BaseMap), q / 5.0) * half3(2.35, 2.25, 2.5) * (.90 + .18 * n);
                half3 pave = Tile(TEXTURE2D_ARGS(_Pave, sampler_BaseMap), q / 3.4) * half3(.74, .64, .62) * (.92 + .16 * n);
                half3 slab = Tile(TEXTURE2D_ARGS(_Slab, sampler_BaseMap), q / 2.6) * half3(.66, .60, .52);
                float2 g = abs(frac(q / 1.3) - .5); slab *= 1 - .22 * smoothstep(.47, .49, max(g.x, g.y));
                half3 c = grass; spec = .02; float e = (f - .5) * .20;
                float w = smoothstep(.04, -.04, m.b - .55 + e * .3); c = lerp(c, slab, w);
                float k = m.g + e; c = lerp(c, c * .62, smoothstep(.22, .02, k) * (1 - w)); w = smoothstep(.03, -.03, k); c = lerp(c, pave, w); spec = lerp(spec, .10, w);
                w = smoothstep(.02, -.02, m.r); c = lerp(c, road, w); spec = lerp(spec, .16, w);
                float line_ = smoothstep(.05, .02, abs(m.r + .42)); c = lerp(c, half3(.86, .82, .70), line_ * .82 * step(-24.2, -abs(q.y + 21) - 20));
                return c;
            }
            half4 Frag(Varyings i, bool face : SV_IsFrontFace) : SV_Target
            {
                int kind = (int)(_Kind + .5); float3 p = i.world; float t = _Time.y;
                half4 tx = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half3 albedo = tx.rgb * lerp(half3(1,1,1), i.color.rgb * _Tint.rgb, tx.a);
                half ao = i.color.a; half gspec = _Spec; float3 N = normalize(i.normal), V = GetWorldSpaceNormalizeViewDir(p); if (!face) N = -N;
                float4 c = CampAt(p); float s = _Hold >= 0 ? _Hold : CampSick(p, c); half3 light = 0; float overcast = _CampLife.z;
                if (kind == 7) { half3 h = i.color.rgb * (.72 + .28 * LibNoise(float3(p.xz * .05, p.y * .12))); h = lerp(h, lerp(half3(.34, .26, .52), h, .55), 1 - _CampLife.x); return half4(CampFinish(h * lerp(half3(.86,.92,1.06), _LibSky.rgb + _LibSun.rgb * .42, .6), p), 1); }
                if (kind == 11) { half3 h = i.color.rgb * lerp(half3(.86, .80, 1.0), half3(1.04, 1.02, 1.0), _CampLife.x) * lerp(1, .72, overcast); float up = N.y * .5 + .5; h *= lerp(.82, 1.06, up); float d = distance(p, _WorldSpaceCameraPos), f = 1 - exp(-d * _LibFog.a * .45); return half4(lerp(h, _LibFog.rgb, f), 1); }
                if (kind == 6) { albedo = Ground(p, N, gspec); ao = lerp(1, ao, .85); }
                if (kind == 12) { float2 g = frac(i.uv * float2(1, 1)); albedo = lerp(half3(.80,.80,.84), i.color.rgb, step(.16, g.x) * step(g.x, .84)); }
                if (kind == 10)
                {
                    float2 w = float2(LibNoise(float3(p.xz * 1.5, t * .5)), LibNoise(float3(p.xz * 1.5 + 9, t * .5))) - .5; N = normalize(float3(w.x * .32, 1, w.y * .32));
                    float r = LibNoise(float3(p.xz * 1.1 + w, t * .3)); albedo = lerp(half3(.03, .20, .24), half3(.10, .42, .44), r) + smoothstep(.70, .76, r) * .30 + pow(saturate(i.uv.x), 10) * .25; gspec = 1.6;
                    albedo = lerp(albedo, half3(.10, .04, .22) + smoothstep(.62, .70, r) * half3(.3, .1, .5), s);
                }
                if (kind == 1)
                {
                    // a pane reflects the sky; behind it somebody has the light on once the building is clean
                    float3 R = reflect(-V, N); half3 sky = lerp(half3(.36, .52, .62), half3(.55, .80, .98), saturate(R.y * 1.4 + .25)) * lerp(1, .62, overcast); half fres = .16 + .84 * pow(1 - saturate(dot(N, V)), 3);
                    float hsh = i.pick, on = smoothstep(0, .25, 1 - s - hsh * .35); half3 room = i.color.rgb * lerp(.16, .95, _CampLife.y) * (.35 + .75 * i.uv.y) * (.72 + .28 * step(abs(i.uv.x - .5), .47));
                    room *= lerp(step(.62, frac(hsh * 7.31)), 1, saturate((_CampLife.y - .62) * 4)); half3 day = lerp(half3(.10, .19, .27), half3(.26, .44, .56), saturate(i.uv.y * .9 + .25 * step(.5, frac(i.uv.x * .5 + i.uv.y * .7)))) * lerp(.55, 1, _CampLife.x);
                    albedo = half3(.05, .09, .13); light += lerp(half3(.12, .03, .26) * (.6 + .5 * i.uv.y), max(room, day), on) + sky * (.10 + fres * .62) * (1 - .6 * s); gspec = 1.3; ao = 1; s = 0;
                }
                if (kind == 2) { float on = 1 - smoothstep(.2, .7, s); light += i.color.rgb * lerp(half3(.16, .07, .30), lerp(.85, 1.9, _CampLife.y).xxx, on); albedo *= .35; }
                if (kind == 8)
                {
                    float3 R = reflect(-V, N); float fac = LibNoise(p * 2.3 + R * 1.6); float edge = pow(1 - saturate(dot(N, V)), 2.4);
                    light += i.color.rgb * (.30 + .45 * fac) * (.8 + .2 * sin(t * 1.7 + p.x + p.z)) + half3(.70, .34, 1.0) * edge * .55; albedo *= .8; gspec = 1.4; s = 0;
                }
                if (kind == 9) { float a = frac(i.uv.y * .22 - t * .55), b = frac(i.uv.y * .9 - t * 1.4); light += lerp(half3(.30, .10, .55) * .35, i.color.rgb * (.55 + 2.2 * pow(a, 9) + .8 * pow(b, 22)), 1 - s); albedo = i.color.rgb * .4; }
                if (kind == 3 || kind == 4 || kind == 5) { light += CampGlow(p * 1.6, s, c) * .4; }
                else light += CampGlow(p, s, c) * (kind == 6 ? .22 : 1);
                albedo = CampTurn(albedo, s); half metal = _Metal * (1 - .7 * s);
                half3 sum = albedo * lerp(_LibGround.rgb, _LibSky.rgb, N.y * .5 + .5) * ao * ao * (1 - .72 * metal);
                half3 specTint = lerp(half3(1,1,1), albedo * 1.6, metal);
                Light l = GetMainLight(TransformWorldToShadowCoord(p));
                half shade = saturate(1 - (1 - l.shadowAttenuation) / max(_MainLightShadowParams.x, .05)); shade = lerp(1, lerp(shade, 1, GetMainLightShadowFade(p)), _LibSun.a);
                half nl = dot(N, l.direction), d = smoothstep(-.12, .62, nl);
                if (kind == 3 || kind == 5) { d = lerp(d, 1, .30) ; sum += _LibSun.rgb * shade * albedo * .35 * pow(saturate(dot(-V, l.direction) * .5 + .5), 3); }   // light through a leaf
                half k = pow(saturate(dot(N, SafeNormalize(l.direction + V))), _Gloss) * gspec * saturate(nl * 4);
                sum += _LibSun.rgb * shade * (albedo * d * lerp(ao, 1, .5) + specTint * k * lerp(saturate(dot(albedo, 1.6)), 1, metal) * .6);
                sum += (_LibSun.rgb * .6 + _LibSky.rgb * .5) * albedo * lerp(ao, 1, .25) * (.17 + .24 * saturate(dot(N, -l.direction) + .30)) * (1 - .3 * overcast) * (kind == 6 ? .35 : 1);      // light thrown back by the ground and the opposite walls
                half rim = pow(1 - saturate(dot(N, V)), 3.2) * _Rim * ao * saturate(.65 + N.y * .5) * (kind == 6 ? .15 : 1);
                sum += rim * _LibSky.rgb * (albedo * 1.4 + .10);
                if (metal > 0) { float3 R = reflect(-V, N); sum += metal * albedo * (pow(saturate(R.y * .5 + .5), 2) * .55 + .10) * ao; }
                if (kind == 10) { float3 R = reflect(-V, N); sum += lerp(half3(.50, .70, .84), half3(.30, .14, .48), s) * pow(1 - saturate(dot(N, V)), 2.2) * .75; }
                sum += albedo * _Emit + light;
                sum = CampMist(sum, p, s, c);
                return half4(CampFinish(sum, p), 1);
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
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 Vert(Attributes v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(Bend(v), TransformObjectToWorldNormal(v.normal), _LightDirection))); }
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
            #pragma multi_compile_instancing
            float4 Vert(Attributes v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); return TransformWorldToHClip(Bend(v)); }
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
            #pragma multi_compile_instancing
            struct Varyings { float4 position : SV_POSITION; float3 normal : TEXCOORD0; };
            Varyings Vert(Attributes v) { Varyings o; UNITY_SETUP_INSTANCE_ID(v); o.position = TransformWorldToHClip(Bend(v)); o.normal = TransformObjectToWorldNormal(v.normal); return o; }
            half4 Frag(Varyings i) : SV_Target { return half4(normalize(i.normal), 0); }
            ENDHLSL
        }
    }
}
