#ifndef LIBRARY_CAMPUS
#define LIBRARY_CAMPUS
#include "LibraryCommon.hlsl"
// The campus asks one small map what the fog has taken: r = how sick this spot is, g = the bright edge of a cleaning wave, b = height of the ground.
TEXTURE2D(_CampFog); SAMPLER(sampler_CampFog);
float4 _CampBox;      // x0, z0, 1/width, 1/depth
float4 _CampLife;     // x share of the campus that is clean, y lamps, z overcast, w party
float4 _CampWind;     // x strength, y player x, z player z, w player y
float4 CampAt(float3 p)
{
    float2 uv = (p.xz - _CampBox.xy) * _CampBox.zw;
    float4 c = SAMPLE_TEXTURE2D_LOD(_CampFog, sampler_CampFog, uv, 0);
    float2 e = saturate(min(uv, 1 - uv) * 40); c.rg *= e.x * e.y;
    return c;
}
float CampSick(float3 p, float4 c)
{
    if (c.r <= .002) return 0;
    float n = LibNoise(p * float3(.55, .8, .55)) * .7 + LibNoise(p * 1.9) * .3;
    return smoothstep(.30, .62, c.r + (n - .5) * .42 * step(c.r, .97) );
}
half3 CampTurn(half3 a, float s)
{
    half l = sqrt(dot(a, half3(.30, .55, .15)));
    half3 d = lerp(half3(.050, .034, .12), half3(.56, .44, .74), l);
    return lerp(a, d + a * .25, s * .74);
}
// veins that crawl over sick surfaces, and a violet mist that is thickest at the ground
half3 CampGlow(float3 p, float s, float4 c)
{
    if (s <= .01) return 0;
    float t = _Time.y; float n = LibNoise(p * .85 + float3(0, -t * .10, 0)) * .65 + LibNoise(p * 2.1 + float3(t * .07, 0, 0)) * .35;
    float vein = pow(saturate(1 - abs(n * 2 - 1)), 18);
    return half3(.60, .16, 1.0) * vein * s * (.30 + .22 * sin(t * 1.3 + p.x * .3 + p.z * .2));
}
half3 CampMist(half3 col, float3 p, float s, float4 c)
{
    float up = max(0, p.y - c.b), n = LibNoise(float3(p.xz * .22, _Time.y * .14)) ;
    float k = c.r * exp(-up * (.95 - .35 * n)) * (.12 + .72 * n * n);
    col = lerp(col, half3(.36, .17, .62) * (.8 + .5 * n), saturate(k) * .62);
    return col + c.g * half3(1.0, .86, .52) * .9;                       // the wave front
}
half3 CampFinish(half3 col, float3 p)
{
    half l = dot(col, half3(.30, .55, .15)); col = lerp(l.xxx, col, lerp(.96, 1.08, _CampLife.x) - .16 * _CampLife.z);
    float dist = distance(p, _WorldSpaceCameraPos), fog = 1 - exp(-dist * _LibFog.a);
    return lerp(col, _LibFog.rgb, fog);
}
#endif
