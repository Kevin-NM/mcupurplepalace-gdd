// The sky over the gate: three colours from zenith to horizon, a vortex of fog behind the beast, stars, and the sun that finally comes up
Shader "Library/StormSky"
{
    Properties
    {
        _Top ("Zenith", Color) = (.1,.12,.1,1)
        _Mid ("Middle", Color) = (.4,.4,.2,1)
        _Low ("Horizon", Color) = (.9,.7,.3,1)
        _Swirl ("Vortex colour", Color) = (.4,.2,.6,1)
        _Spin ("Vortex", Float) = 1
        _Stars ("Stars", Float) = 0
        _Cloud ("Clouds", Float) = .6
        _Sun ("Sun height", Float) = -1
        [HDR] _SunColor ("Sun", Color) = (3,2,1,1)
        _Flash ("Lightning", Float) = 0
        _Center ("Level origin", Vector) = (0,0,0,0)
        _Ahead ("Gate direction", Vector) = (0,0,1,0)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+450" "RenderType"="Opaque" }
        Pass
        {
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "LibraryCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Top, _Mid, _Low, _Swirl, _SunColor; float _Spin, _Stars, _Cloud, _Sun, _Flash; float4 _Center, _Ahead;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; float3 dir : TEXCOORD0; };
            Varyings Vert(float3 p : POSITION) { Varyings o; float3 w = TransformObjectToWorld(p); o.dir = w - _WorldSpaceCameraPos; o.position = TransformWorldToHClip(w); return o; }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir), f = normalize(_Ahead.xyz), s = normalize(cross(float3(0,1,0), f)); float t = _Time.y, y = d.y;
                half3 c = lerp(_Low.rgb, _Mid.rgb, smoothstep(-.02, .26, y)); c = lerp(c, _Top.rgb, smoothstep(.18, .80, y));
                float2 plane = d.xz / max(.10, y + .16); float n = LibNoise(float3(plane * 1.1 + t * .03, t * .02)) * .6 + LibNoise(float3(plane * 2.9 - t * .02, 4)) * .4;
                float band = smoothstep(.44, .70, n) * smoothstep(-.02, .12, y); c = lerp(c, lerp(_Low.rgb, _Mid.rgb, .35) * 1.12, band * _Cloud * .75); c = lerp(c, _Top.rgb * .8, smoothstep(.40, .20, n) * _Cloud * .45 * smoothstep(0, .2, y));
                // vortex above the gate
                float3 axis = normalize(f * cos(.60) + float3(0, sin(.60), 0)), u = s, v = cross(axis, u); float2 q = float2(dot(d, u), dot(d, v)) / max(.15, dot(d, axis)); float r = length(q), a = atan2(q.y, q.x);
                float arm = sin(a * 3 + 7 * log(r + .05) - t * 1.3 * sign(_Spin)), fog = LibNoise(float3(q * 4 + float2(cos(a), sin(a)) * t * .15, t * .1)); float vor = saturate(smoothstep(1.35, .15, r) * (.45 + .40 * arm + .55 * fog)) * step(0, dot(d, axis)) * saturate(_Spin);
                c = lerp(c, _Swirl.rgb * (.55 + .9 * saturate(arm * .5 + fog * .6)), vor * .92); c += _Swirl.rgb * exp(-r * r * 26) * 1.3 * saturate(_Spin);
                float3 g = floor(d * 130); float star = step(.9965, LibHash(g + 3)) * (.55 + .45 * sin(t * 2.4 + g.x)) * smoothstep(.06, .3, y); c += star * _Stars * (1 - vor);
                float3 sun = normalize(f * cos(_Sun) + float3(0, sin(_Sun), 0) + s * .16); float m = saturate(dot(d, sun)); c += _SunColor.rgb * (smoothstep(.9988, .9994, m) * 1.6 + pow(m, 90) * .40 + pow(m, 9) * .20) * step(-.4, _Sun) ;
                c += _Flash * half3(.55, .5, .7) * (.4 + vor);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
