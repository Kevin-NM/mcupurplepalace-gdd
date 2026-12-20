Shader "PaperGate/GuishanSky"
{
    Properties { _Overcast ("Overcast", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            float _Overcast;
            float3 _SunDirection;
            struct Varyings { float4 position : SV_POSITION; float3 ray : TEXCOORD0; };
            Varyings Vert(float3 vertex : POSITION)
            {
                Varyings o;
                o.position=TransformObjectToHClip(vertex);
                o.ray=vertex;
                return o;
            }
            float Hash(float2 p)
            {
                float3 h=frac(p.xyx*float3(.1031,.11369,.13787));
                h+=dot(h,h.yzx+19.19);
                return frac((h.x+h.y)*h.z);
            }
            float Noise(float2 p)
            {
                float2 a=floor(p), u=frac(p);
                u=u*u*(3-2*u);
                return lerp(lerp(Hash(a),Hash(a+float2(1,0)),u.x),
                            lerp(Hash(a+float2(0,1)),Hash(a+1),u.x),u.y);
            }
            float Ridge(float2 p)
            {
                return .14*Noise(p)+.053*Noise(p*3.6)+.021*Noise(p*9)+.009*Noise(p*61);
            }
            half4 Frag(Varyings input) : SV_Target
            {
                float3 d=normalize(input.ray);
                float h=d.y, wet=_Overcast;
                float3 horizon=lerp(float3(1,.91,.73),float3(.72,.8,.84),wet);
                float3 zenith=lerp(float3(.18,.56,.86),float3(.28,.39,.53),wet);
                float3 c=lerp(horizon,zenith,smoothstep(-.12,.72,h));
                float sun=saturate(dot(d,_SunDirection));
                c+=float3(1,.78,.39)*(pow(sun,18)*.32+smoothstep(.995,.996,sun))*(1-wet);
                // 兩層雲邊保留紙張堆疊的亮邊和陰影。
                float2 uv=d.xz/max(.12,h+.06)*1.7+float2(_Time.y*.009,0);
                float cloud=.63*Noise(uv)+.27*Noise(uv*2.9)+.1*Noise(uv*6.8)+wet*.17;
                float3 shadow=lerp(float3(.81,.9,.96),float3(.47,.58,.72),wet);
                float3 white=lerp(float3(1,.99,.94),float3(.75,.8,.85),wet);
                float cover=smoothstep(.09,.32,h);
                c=lerp(c,shadow,cover*smoothstep(.565,.58,cloud));
                c=lerp(c,white,cover*smoothstep(.595,.615,cloud));
                // 使用水平單位圓取樣，東西接縫處也連續。
                float2 a=d.xz/max(.001,length(d.xz));
                float farEdge=.127+Ridge(a*4.2);
                float midEdge=.057+Ridge(a*6.7+19);
                float nearEdge=-.021+Ridge(a*10.2+52);
                c=lerp(c,float3(.54,.73,.79),smoothstep(-.002,.001,farEdge-h));
                c=lerp(c,float3(.35,.61,.65),smoothstep(-.002,.001,midEdge-h));
                c=lerp(c,float3(.23,.49,.46),smoothstep(-.002,.001,nearEdge-h));
                float mist=saturate((.32-h)*1.25+wet*.46);
                c=lerp(c,horizon,mist*smoothstep(-.01,.01,max(farEdge,max(midEdge,nearEdge))-h));
                #ifndef UNITY_COLORSPACE_GAMMA
                c=SRGBToLinear(saturate(c));
                #endif
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
