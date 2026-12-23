// Sky of level 16: printed bands round a big sun. In 3D it hangs over the street, in the flat picture it is the upper right corner of the page, with graph paper behind the drawing.
Shader "Library/FoldSky"
{
    Properties { _Haze ("Purple left", Float) = 1 _Page ("Page", Vector) = (0,0,5,1.78)
        _Low ("Horizon", Vector) = (1,.90,.70,0) _Mid ("Middle", Vector) = (.62,.90,.80,0) _High ("Top", Vector) = (.27,.70,.74,0) _SunRim ("Sun rim", Vector) = (1,.86,.42,0) _SunCore ("Sun", Vector) = (.95,.40,.28,0) _SunLit ("Sun light", Vector) = (1,.56,.38,0) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Background" }
        Pass
        {
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "LibraryFold.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Haze; float4 _Page, _Low, _Mid, _High, _SunRim, _SunCore, _SunLit;   // centre of the view on the page, half height, aspect
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; float3 dir : TEXCOORD0; float2 screen : TEXCOORD1; };
            Varyings Vert(float3 v : POSITION)
            {
                Varyings o; o.position = float4(v.xy * 2, UNITY_RAW_FAR_CLIP_VALUE, 1); o.screen = v.xy * 2;
                float3 c = float3(o.screen.x * _Page.w, o.screen.y, 0) * _Page.z;    // half height at unit distance is stored in _Page.z for 3D
                o.dir = c; return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 s = i.screen * float2(_Page.w, 1);
                float3 d = normalize(mul(transpose((float3x3)UNITY_MATRIX_V), float3(s * _FoldEye.w, -1)));
                float along = dot(d, _FoldStreet.xyz), side = dot(d, _FoldDepth.xyz);
                float2 deep = float2(atan2(-side, along), asin(clamp(d.y, -1, 1))) * 1.5, sheet = s;
                float2 sunDeep = float2(-.30, .46), sunFlat = float2(1.02, .52); float k = smoothstep(.1, .95, _Fold.x);
                float2 q = lerp(deep - sunDeep, sheet - sunFlat, k); float h = lerp(deep.y + .06, sheet.y * .55 + .42, k);
                half3 c = lerp(_Low.rgb, _Mid.rgb, smoothstep(-.02, .42, h)); c = lerp(c, _High.rgb, smoothstep(.36, 1.15, h));
                float r = length(q), band = frac(r * 3.2 - .32), ring = smoothstep(.0, .02, band) * smoothstep(.52, .50, band) * smoothstep(1.9, .35, r) * step(.30, r);
                c = lerp(c, c * 1.0 + half3(.13, .10, .04), ring * .75);
                float ray = smoothstep(.48, .52, abs(frac(atan2(q.y, q.x) * 16 / 6.2832 + _Time.y * .012) - .5) * 2) * smoothstep(1.5, .3, r) * step(.30, r); c = lerp(c, half3(1, .95, .74), ray * .16);
                c = lerp(c, _SunRim.rgb, smoothstep(.305, .300, r)); c = lerp(c, _SunCore.rgb, smoothstep(.250, .245, r)); c = lerp(c, _SunLit.rgb, smoothstep(.17, .165, length(q - float2(-.03, .03))) * .55);
                float2 page = _Page.xy + s * _Page.z, g = abs(frac(page) - .5), w = fwidth(page); float grid = max(smoothstep(.5 - w.x * 1.1, .5, g.x), smoothstep(.5 - w.y * 1.1, .5, g.y)); c = lerp(c, half3(.18, .50, .56), grid * .13 * _Fold.z);
                c = lerp(c, half3(.52, .34, .78), saturate((.30 - h) * 1.6) * .55 * _Haze);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
