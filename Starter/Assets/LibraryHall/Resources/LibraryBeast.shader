// Library/Surface for the exam beast: loose sheets flap (second uv set), fog hides it until a searchlight lands, blows flash, rage glows between the pages,
// and at the end it comes apart sheet by sheet.
Shader "Library/Beast"
{
    Properties
    {
        _BaseMap ("Paint", 2D) = "white" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        _Emit ("Glow", Float) = 0
        _Spec ("Highlight", Float) = .15
        _Gloss ("Highlight size", Float) = 24
        _Metal ("Brass", Float) = 0
        _Sway ("Cloth sway", Float) = 0
        _Rim ("Rim", Float) = .6
        _Flap ("Flapping", Float) = .3
        _Hit ("Struck", Float) = 0
        _Rage ("Rage", Float) = 0
        _Veil ("Hidden in fog", Float) = 0
        _Seen ("Shows through fog", Float) = 0
        _Break ("Coming apart", Float) = 0
        _Ghost ("Gone unless lit", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "LibraryCommon.hlsl"
        #include "LibraryGate.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _Tint; float _Emit, _Spec, _Gloss, _Metal, _Sway, _Rim, _Flap, _Hit, _Rage, _Veil, _Seen, _Break, _Ghost;
        CBUFFER_END
        struct Attributes { float3 position : POSITION; float3 normal : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; float2 loose : TEXCOORD1; };
        float3 Swayed(float3 p, float3 n, float2 loose)
        {
            float3 w = TransformObjectToWorld(p), N = TransformObjectToWorldNormal(n); float t = _Time.y, s = loose.y;
            float a = loose.x * (_Flap * (.55 + .45 * sin(t * (2.2 + s * 2.4) + s * 40)) + _Flap * .5 * sin(t * (7 + s * 5) + s * 90 + w.y * 1.5));
            w += N * a * .42;
            // the last blow: every sheet leaves on its own beat
            float go = saturate(_Break * 1.9 - s * .9); w += (N * (3 + 9 * s) + float3(sin(s * 60) * 4, 7 * go + 4 * s, cos(s * 47) * 4)) * go * go * step(.0001, loose.x + loose.y);
            return w;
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
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; float3 normal : TEXCOORD2; float4 color : COLOR; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.world = Swayed(v.position, v.normal, v.loose);
                o.position = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.color = v.color; o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }
            half4 Frag(Varyings i, bool face : SV_IsFrontFace) : SV_Target
            {
                if (_Ghost > 0)
                {
                    // inside the fog only the eyes are left; the searchlight brings the rest back, dot by dot
                    float2 c = floor(fmod(i.position.xy, 4)); float dot4 = frac(dot(c, float2(.5, .3125)) + .03125 * (c.x + 1)); clip(1 - _Ghost * (1 - _Seen) * (1 - saturate(GateBeam(i.world) * 2.2)) - max(.02, dot4 * .96));
                }
                if (_Break > 0) clip(LibNoise(i.world * 1.7) + 1.02 - _Break * 1.05);
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half3 albedo = t.rgb * lerp(half3(1,1,1), i.color.rgb * _Tint.rgb, t.a);
                half ao = i.color.a;
                float3 N = normalize(i.normal), V = GetWorldSpaceNormalizeViewDir(i.world);
                if (!face) N = -N;
                half nv = saturate(dot(N, V));
                half3 sum = albedo * lerp(_LibGround.rgb, _LibSky.rgb, N.y * .5 + .5) * ao * ao * (1 - .72 * _Metal);
                half3 specTint = lerp(half3(1,1,1), albedo * 1.6, _Metal);

                if (_LibSun.r + _LibSun.g + _LibSun.b > .001)
                {
                    // direction and shadow map come from the campus sun, colour and shadow depth from the level
                    Light s = GetMainLight(TransformWorldToShadowCoord(i.world));
                    half shade = saturate(1 - (1 - s.shadowAttenuation) / max(_MainLightShadowParams.x, .05));
                    shade = lerp(1, lerp(shade, 1, GetMainLightShadowFade(i.world)), _LibSun.a);
                    half nl = dot(N, s.direction), d = smoothstep(-.12, .62, nl);
                    half k = pow(saturate(dot(N, SafeNormalize(s.direction + V))), _Gloss) * _Spec * saturate(nl * 4);
                    sum += _LibSun.rgb * shade * (albedo * d * lerp(ao, 1, .5) + specTint * k * lerp(saturate(dot(albedo, 1.6)), 1, _Metal) * .6);
                }
                InputData inputData = (InputData)0;
                inputData.positionWS = i.world;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.position);
            #if defined(_ADDITIONAL_LIGHTS) || defined(_CLUSTER_LIGHT_LOOP)
                uint count = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(count)
                #if USE_CLUSTER_LIGHT_LOOP
                    // lamps that cannot reach this spot, or shine on its back, add nothing: skip them before the costly shadow lookup
                    Light l = GetAdditionalPerObjectLight(lightIndex, i.world);
                    UNITY_BRANCH if (l.distanceAttenuation <= 0 || dot(N, l.direction) <= -.22) continue;
                    l.shadowAttenuation = AdditionalLightShadow(lightIndex, i.world, l.direction, half4(1,1,1,1), half4(1,1,1,1));
                #else
                    Light l = GetAdditionalLight(lightIndex, i.world, half4(1,1,1,1));
                #endif
                    half3 e = l.color * l.distanceAttenuation;
                    e /= 1 + .30 * max(e.r, max(e.g, e.b));            // keep near surfaces from burning out
                    half nl = dot(N, l.direction);
                    half d = saturate((nl + .22) / 1.22); d *= d * .35 + .65;
                    e *= lerp(l.shadowAttenuation, 1, .04);
                    half3 H = SafeNormalize(l.direction + V);
                    half s = pow(saturate(dot(N, H)), _Gloss) * _Spec * saturate(nl * 4) * lerp(saturate(dot(albedo, 1.6)), 1, _Metal);
                    sum += e * (albedo * d * lerp(ao, 1, .45) + specTint * s);
                LIGHT_LOOP_END
            #endif
                half rim = pow(1 - nv, 3.2) * _Rim * ao * saturate(.65 + N.y * .5);
                sum += rim * _LibSky.rgb * (albedo * 1.4 + .16);
                sum += _Metal * albedo * pow(saturate(reflect(-V, N).y * .5 + .5), 3) * .07 * ao;
                sum += albedo * _Emit;
                sum += _Rage * half3(.62, .08, .70) * pow(saturate(1 - ao * 1.15), 1.5) * (.75 + .35 * sin(_Time.y * 5 + i.world.y * 2));
                sum = lerp(sum, half3(1.5, 1.25, .9), saturate(_Hit) * (.10 + .55 * pow(1 - nv, 1.6)));
                float lit = GateBeam(i.world);
                sum += albedo * lit * half3(1.15, 1.02, .78) * (.25 + .75 * nv) * .38;
                float veil = saturate(_Veil * (1 - saturate(lit * 1.7)) * (1 - saturate(_Seen)));
                sum = lerp(sum, _GateMurk.rgb * (1 + .10 * nv), veil);
                float dist = distance(i.world, _WorldSpaceCameraPos);
                half fog = 1 - exp(-dist * _LibFog.a);
                return half4(lerp(sum, _LibFog.rgb, fog), 1);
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
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            float4 Vert(Attributes v) : SV_POSITION
            {
                float3 p = Swayed(v.position, v.normal, v.loose), n = TransformObjectToWorldNormal(v.normal), d = _LightDirection;
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                d = normalize(_LightPosition - p);
            #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, n, d)));
            }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Vert(Attributes v) : SV_POSITION { return TransformWorldToHClip(Swayed(v.position, v.normal, v.loose)); }
            half Frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormalsOnly"
            Tags { "LightMode"="DepthNormalsOnly" }
            ZWrite On Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            struct Varyings { float4 position : SV_POSITION; float3 normal : TEXCOORD0; };
            Varyings Vert(Attributes v) { Varyings o; o.position = TransformWorldToHClip(Swayed(v.position, v.normal, v.loose)); o.normal = TransformObjectToWorldNormal(v.normal); return o; }
            half4 Frag(Varyings i) : SV_Target { return half4(normalize(i.normal), 0); }
            ENDHLSL
        }
    }
}
