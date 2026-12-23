// Level 01: LibrarySurface for things that a sentence can change. _Lit wakes the inked part of a word tile (alpha of the atlas), _Wash recolours a thing
// that has just been given a new property, _Flash is the white blink when a rule takes hold. _Print 1 = the printed face of a tile, 0 = texture x vertex tint.
Shader "Library/Word"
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
        _Print ("Printed face", Float) = 0
        _Ink ("Dark characters", Float) = 0
        _Lit ("Lit", Float) = 0
        _Quiet ("Dim while unlit", Float) = 0
        _Flash ("Blink", Float) = 0
        _Glow ("Light colour", Color) = (.36,1,.93,1)
        _Wash ("Wash", Color) = (1,1,1,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "LibraryCommon.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; half4 _Tint; float _Emit, _Spec, _Gloss, _Metal, _Sway, _Rim, _Print, _Ink, _Lit, _Quiet, _Flash; half4 _Glow, _Wash;
        CBUFFER_END
        struct Attributes { float3 position : POSITION; float3 normal : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; };
        float3 Swayed(float3 p)
        {
            if (_Sway > 0)
            {
                float k = _Sway * saturate((5 - p.y + 100) * .25);
                p.x -= k * (.5 + .5 * sin(_Time.y * .9 + p.z * 1.7)) * (.6 + .4 * sin(_Time.y * 2.3 + p.z * 5));
            }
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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; float3 normal : TEXCOORD2; float4 color : COLOR; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.world = Swayed(TransformObjectToWorld(v.position));
                o.position = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.color = v.color; o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }
            half4 Frag(Varyings i, bool face : SV_IsFrontFace) : SV_Target
            {
                half4 t = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half3 albedo = _Print > .5 ? t.rgb : t.rgb * i.color.rgb * _Tint.rgb;
                half mask = _Print * t.a, dim = _Quiet * (1 - _Lit), grey = dot(albedo, half3(.30,.59,.11));
                albedo = lerp(albedo, grey.xxx * half3(.94,.98,1.04), .42 * dim) * (1 - .16 * dim);
                albedo = lerp(albedo, _Wash.rgb * (.46 + 1.35 * grey), _Wash.a);
                float2 cell = frac(i.uv * 3); half edge = min(min(cell.x, 1 - cell.x), min(cell.y, 1 - cell.y));
                half wake = mask * _Lit * (_Ink > .5 ? step(edge, .105) : 1);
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
                sum += albedo * (_Emit + .30 * _Lit);
                half rimmed = step(edge, .105);                       // the frame shines in the light colour, the character stays close to white
                sum = lerp(sum, lerp(half3(1.02,1.12,1.10), _Glow.rgb * (1.18 + .16 * sin(_Time.y * 2.6)), rimmed), wake * .92);
                sum += _Glow.rgb * _Lit * (1 - _Print) * pow(1 - nv, 2.2) * .55;
                sum = lerp(sum, half3(1.5,1.5,1.45), _Flash * .72);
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
                float3 p = Swayed(TransformObjectToWorld(v.position)), n = TransformObjectToWorldNormal(v.normal), d = _LightDirection;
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
            float4 Vert(Attributes v) : SV_POSITION { return TransformWorldToHClip(Swayed(TransformObjectToWorld(v.position))); }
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
            Varyings Vert(Attributes v) { Varyings o; o.position = TransformWorldToHClip(Swayed(TransformObjectToWorld(v.position))); o.normal = TransformObjectToWorldNormal(v.normal); return o; }
            half4 Frag(Varyings i) : SV_Target { return half4(normalize(i.normal), 0); }
            ENDHLSL
        }
    }
}
