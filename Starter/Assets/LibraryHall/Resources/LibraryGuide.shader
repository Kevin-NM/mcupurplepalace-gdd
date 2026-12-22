// Alpha-blended guides that stay readable in bright daylight, where additive glow washes out.
// _Mode 0 rounded cell tile (fill and border, uv = one cell), 1 the same with moving warning stripes, 2 soft puff from the texture, 3 plain glass with a rim, 4 wide fog
Shader "Library/Guide"
{
    Properties
    {
        _BaseMap ("Mask", 2D) = "white" {}
        _Color ("Colour", Color) = (1,1,1,1)
        _Mode ("Mode", Float) = 0
        _Fill ("Fill", Float) = .3
        _Line ("Border", Float) = .9
        _ZTest ("ZTest", Float) = 4
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest [_ZTest]
            Cull Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; half4 _Color; float _Mode, _Fill, _Line, _ZTest;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; float3 normal : TEXCOORD2; half4 color : COLOR; };
            Varyings Vert(float3 p : POSITION, float3 n : NORMAL, float2 uv : TEXCOORD0, half4 c : COLOR)
            {
                Varyings o; o.world = TransformObjectToWorld(p); o.position = TransformWorldToHClip(o.world); o.normal = TransformObjectToWorldNormal(n); o.uv = uv; o.color = c; return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half a = _Color.a * i.color.a; half3 c = _Color.rgb;
                if (_Mode < 1.5)
                {
                    float2 q = abs(i.uv - .5) - (.47 - .10);
                    float d = length(max(q, 0)) + min(max(q.x, q.y), 0) - .10, w = fwidth(d) + .002;
                    half inside = smoothstep(w, -w, d), rim = inside * smoothstep(-.075 - w, -.075 + w, d);
                    half fill = _Fill;
                    if (_Mode > .5) { half s = smoothstep(.40, .60, abs(frac((i.uv.x + i.uv.y) * 2 - _Time.y * .8) * 2 - 1)); fill = lerp(_Fill * .45, _Fill * 1.7, s); }
                    a *= saturate(lerp(fill * inside, _Line, rim));
                    c = lerp(c, half3(1,1,1), rim * .25);
                }
                else if (_Mode < 2.5) { a *= SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).r; c *= i.color.rgb; }
                else if (_Mode > 3.5) a *= pow(saturate(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).r), .42);
                else
                {
                    half rim = 1 - saturate(abs(dot(normalize(i.normal), GetWorldSpaceNormalizeViewDir(i.world))));
                    a *= saturate(_Fill + _Line * pow(rim, 2.5));
                }
                return half4(c, a);
            }
            ENDHLSL
        }
    }
}
