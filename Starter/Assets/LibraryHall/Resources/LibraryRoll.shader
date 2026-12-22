// One material for the whole of level 02. uv2.x says which surface a face is made of; the tiles sit in a texture array, the prints in one atlas.
// _Cut: things too big to pick up open a hole between the camera and the ball. _Grain: fine paint grain that follows the size of the ball, so close-ups stay crisp at every scale.
Shader "Library/Roll"
{
    Properties
    {
        _Tiles ("Tiles", 2DArray) = "" {}
        _Print ("Prints", 2D) = "white" {}
        _Cut ("See-through", Float) = 0
        _Grain ("Grain", Float) = 0
        _Flash ("Flash", Float) = 0
        _Lift ("Bounced light", Float) = 0
        _Tint ("Tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "LibraryCommon.hlsl"
        TEXTURE2D_ARRAY(_Tiles); SAMPLER(sampler_Tiles); TEXTURE2D(_Print); SAMPLER(sampler_Print);
        CBUFFER_START(UnityPerMaterial)
            float4 _Tiles_ST, _Print_ST; half4 _Tint; float _Cut, _Grain, _Flash, _Lift;
        CBUFFER_END
        float4 _RollBall, _RollRoot; float _RollMend;       // ball: world position and radius. root: origin of the level and world units per metre
        static const int Slice[32] = {0,0,0,0,0,0,0,1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16,17,18,19,20,21,22,23,0,0};
        static const half4 Look[32] = {                     // highlight, its size, metal, glow
            half4(.12,20,0,.02), half4(.10,18,0,0), half4(.85,70,0,0), half4(.95,44,.75,0), half4(1.4,38,1,0), half4(.10,16,0,0), half4(0,20,0,1.35), half4(.20,24,0,0),
            half4(.05,14,0,0), half4(.05,14,0,0), half4(.05,8,0,0), half4(.14,22,0,0), half4(.55,70,0,0), half4(.30,40,0,0), half4(.12,20,0,0), half4(.04,10,0,0),
            half4(.05,10,0,0), half4(.05,8,0,0), half4(.45,60,0,0), half4(.12,20,0,0), half4(.06,14,0,0), half4(.12,22,0,0), half4(.36,46,0,0), half4(.10,18,0,.02),
            half4(.5,60,0,.03), half4(.3,40,0,.05), half4(.26,34,0,0), half4(.08,14,0,0), half4(.12,18,0,0), half4(.16,26,0,0), half4(.9,40,0,.32), half4(.10,14,0,0)};
        void Open(float3 p, float4 pix)
        {
            if (_Cut < .5) return;
            float3 a = _WorldSpaceCameraPos, ab = _RollBall.xyz - a; float l = length(ab), t = dot(p - a, ab) / (l * l);
            if (t <= 0 || t * l > l - _RollBall.w * 1.25) return;
            float d = length(p - a - ab * t), lim = _RollBall.w * (.35 + 1.15 * t), k = smoothstep(lim * .80, lim * 1.12, d);
            uint2 q = uint2(pix.xy) & 3; static const float B[16] = {.03,.53,.16,.66,.78,.28,.91,.41,.22,.72,.09,.59,.97,.47,.84,.34};
            clip(k - B[q.y * 4 + q.x]);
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
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            struct Attributes { float3 position : POSITION; float3 normal : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; float2 kind : TEXCOORD1; };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; float3 normal : TEXCOORD2; float4 color : COLOR; nointerpolation float kind : TEXCOORD3; };
            Varyings Vert(Attributes v)
            {
                Varyings o; o.world = TransformObjectToWorld(v.position); o.position = TransformWorldToHClip(o.world); o.normal = TransformObjectToWorldNormal(v.normal); o.color = v.color; o.uv = v.uv; o.kind = v.kind.x * 64; return o;
            }
            half4 Frag(Varyings i, bool face : SV_IsFrontFace) : SV_Target
            {
                Open(i.world, i.position);
                int kind = clamp((int)i.kind, 0, 31); half4 look = Look[kind]; bool fogged = kind == 30;
                float2 dx = ddx(i.uv), dy = ddy(i.uv);
                half4 t = kind == 0 ? half4(SAMPLE_TEXTURE2D_GRAD(_Print, sampler_Print, i.uv, dx, dy).rgb, 1) : SAMPLE_TEXTURE2D_ARRAY_GRAD(_Tiles, sampler_Tiles, i.uv, Slice[kind], dx, dy);
                half3 albedo = t.rgb * lerp(half3(1,1,1), i.color.rgb, t.a) * _Tint.rgb; half ao = i.color.a;
                float3 metre = (i.world - _RollRoot.xyz) / _RollRoot.w;
                if (_Grain > 0 && !fogged)
                {
                    // two octaves of noise, cross-faded while the ball grows
                    float o = log2(_RollRoot.w / _RollBall.w) + 3.4, f = floor(o), s = exp2(f); float n = lerp(LibNoise(metre * s), LibNoise(metre * s * 2), o - f);
                    albedo *= 1 + (n - .5) * .20 * _Grain;
                }
                if (fogged) albedo = lerp(albedo, half3(.92, .13, .46) * (.7 + .3 * ao), _RollMend);
                float3 N = normalize(i.normal), V = GetWorldSpaceNormalizeViewDir(i.world); if (!face) N = -N;
                half nv = saturate(dot(N, V)); half3 sum = albedo * lerp(_LibGround.rgb, _LibSky.rgb, N.y * .5 + .5) * ao * ao * (1 - .72 * look.z); half3 specTint = lerp(half3(1,1,1), albedo * 1.6, look.z);
                Light s = GetMainLight(TransformWorldToShadowCoord(i.world));
                half shade = saturate(1 - (1 - s.shadowAttenuation) / max(_MainLightShadowParams.x, .05)); shade = lerp(1, lerp(shade, 1, GetMainLightShadowFade(i.world)), _LibSun.a);
                half nl = dot(N, s.direction), d = smoothstep(-.12, .62, nl), k = pow(saturate(dot(N, SafeNormalize(s.direction + V))), look.y) * look.x * saturate(nl * 4);
                sum += _LibSun.rgb * shade * (albedo * d * lerp(ao, 1, .5) + specTint * k * lerp(saturate(dot(albedo, 1.6)), 1, look.z) * .6);
                half rim = pow(1 - nv, 3.2) * (look.z > 0 ? .22 : .6) * ao * saturate(.65 + N.y * .5); sum += rim * _LibSky.rgb * (albedo * 1.4 + .16);
                sum += look.z * albedo * pow(saturate(reflect(-V, N).y * .5 + .5), 3) * .07 * ao; sum += albedo * (look.w + _Lift * ao);
                if (fogged) { float w = LibNoise(metre * 1.6 + float3(0, -_Time.y * .35, 0)); sum += lerp(half3(.62, .22, 1.0), half3(1.0, .22, .58), _RollMend) * (pow(1 - nv, 2) * .75 + smoothstep(.55, .85, w) * .35); }
                sum = lerp(sum, half3(1.0, .97, .90), _Flash);
                half fog = 1 - exp(-distance(i.world, _WorldSpaceCameraPos) * _LibFog.a); return half4(lerp(sum, _LibFog.rgb, fog), 1);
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 Vert(float3 p : POSITION, float3 n : NORMAL) : SV_POSITION { return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(p), TransformObjectToWorldNormal(n), _LightDirection))); }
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
            struct Varyings { float4 position : SV_POSITION; float3 world : TEXCOORD0; };
            Varyings Vert(float3 p : POSITION) { Varyings o; o.world = TransformObjectToWorld(p); o.position = TransformWorldToHClip(o.world); return o; }
            half Frag(Varyings i) : SV_Target { Open(i.world, i.position); return i.position.z; }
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
            struct Varyings { float4 position : SV_POSITION; float3 normal : TEXCOORD0; float3 world : TEXCOORD1; };
            Varyings Vert(float3 p : POSITION, float3 n : NORMAL) { Varyings o; o.world = TransformObjectToWorld(p); o.position = TransformWorldToHClip(o.world); o.normal = TransformObjectToWorldNormal(n); return o; }
            half4 Frag(Varyings i) : SV_Target { Open(i.world, i.position); return half4(normalize(i.normal), 0); }
            ENDHLSL
        }
    }
}
