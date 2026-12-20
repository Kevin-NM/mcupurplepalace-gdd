#ifndef LIBRARY_COMMON
#define LIBRARY_COMMON
float4 _LibSky, _LibGround, _LibFog;      // fog.a = density
float4 _LibSun;                           // rgb, a = shadow depth. black in candle-lit rooms
float4 _LibLampPos, _LibLampDir, _LibLampOn; // pos.w range, dir.w cosine of the beam edge, on.x focus, on.y idle glow

float LibBeam(float3 p)
{
    float3 d = p - _LibLampPos.xyz;
    float l = max(length(d), .001);
    float c = dot(d / l, _LibLampDir.xyz);
    return smoothstep(_LibLampDir.w, lerp(_LibLampDir.w, 1, .55), c) * saturate(1.15 - l / _LibLampPos.w);
}
float LibHash(float3 p) { p = frac(p * .3183099 + .1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
float LibNoise(float3 x)
{
    float3 i = floor(x), f = frac(x); f = f * f * (3 - 2 * f);
    return lerp(lerp(lerp(LibHash(i), LibHash(i + float3(1,0,0)), f.x), lerp(LibHash(i + float3(0,1,0)), LibHash(i + float3(1,1,0)), f.x), f.y),
                lerp(lerp(LibHash(i + float3(0,0,1)), LibHash(i + float3(1,0,1)), f.x), lerp(LibHash(i + float3(0,1,1)), LibHash(i + float3(1,1,1)), f.x), f.y), f.z);
}
#endif
