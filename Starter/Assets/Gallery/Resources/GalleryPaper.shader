Shader "Gallery/Cut Paper"
{
    Properties
    {
        _BaseMap ("Print", 2D) = "white" {}
        _BaseColor ("Paper", Color) = (1,1,1,1)
        _Pattern ("Floor check", Float) = 0
        _Lettering ("Font alpha mask", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                float _Pattern;
                float _Lettering;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; float fog : TEXCOORD1; };
            Varyings Vert(float3 position : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.position = TransformObjectToHClip(position);
                o.uv = TRANSFORM_TEX(uv, _BaseMap);
                o.fog = ComputeFogFactor(o.position.z);
                return o;
            }
            half4 Frag(Varyings input) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor;
                clip(c.a - .5);
                if (_Lettering > 0) c.rgb = _BaseColor.rgb;
                if (_Pattern > 0)
                {
                    float2 tile = input.uv * float2(10,12);
                    float2 check = step(.5, frac(tile * .5));
                    c.rgb *= 1 - half3(.09,.18,.22) * (check.x + check.y);
                    c.rgb *= .88 + .12 * smoothstep(0,.012,min(frac(tile.x),frac(tile.y)));
                }
                return half4(MixFog(c.rgb,input.fog),1);
            }
            ENDHLSL
        }
    }
}
