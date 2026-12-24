#ifndef LIBRARY_GARDEN
#define LIBRARY_GARDEN
// Level 14: a season turn is a wave that runs outward from the player. Every garden shader asks the same question: which season is this point in now?
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "LibraryCommon.hlsl"
#if defined(SHADER_API_GLES3) || defined(SHADER_API_VULKAN)
// the phone path goes through FXC, which crashes on min16 numbers in these long functions ("Incompatible min precision type"); full floats compile
#define half float
#define half2 float2
#define half3 float3
#define half4 float4
#endif
float4 _GardenWave;   // centre, radius
float4 _GardenTurn;   // season before, season after (4 = each quarter keeps its own), metres per second, unused
float4 _GardenHeart;  // where the four quarters meet, wind strength
float4 _GardenBase;   // level origin
float4 _GardenLamp;   // the season lantern: centre, radius (0 when there is none)
float4 _GardenLampIs; // its season

bool GardenLit(float3 w) { float3 d = w - _GardenLamp.xyz; return _GardenLamp.w > .01 && dot(d, d) < _GardenLamp.w * _GardenLamp.w; }

float GardenQuarter(float3 w) { float2 d = w.xz - _GardenHeart.xz; return d.y < 0 ? (d.x < 0 ? 0 : 1) : (d.x < 0 ? 3 : 2); }
float GardenPick(float which, float3 w) { return GardenLit(w) ? _GardenLampIs.x : which > 3.5 ? GardenQuarter(w) : which; }
float GardenAge(float3 w) { return GardenLit(w) ? 9 : (_GardenWave.w - distance(w, _GardenWave.xyz)) / _GardenTurn.z; }   // seconds since the wave passed
bool GardenStill() { return abs(_GardenTurn.x - _GardenTurn.y) < .5; }
half4 GardenOne(float s) { return half4(s < .5, s > .5 && s < 1.5, s > 1.5 && s < 2.5, s > 2.5); }

/// season under this pixel, with a torn paper edge. lip: 1 on the fresh white edge, shade: darkening just ahead of it
float GardenSeason(float3 w, out half lip, out half shade)
{
    lip = 0; shade = 1;
    float n = LibNoise((w - _GardenBase.xyz) * 1.4) * .7 + LibNoise((w - _GardenBase.xyz) * 5.3) * .3 - .5;
    float3 q = w; if (_GardenTurn.y > 3.5) { q.xz += n * 1.1; float2 e = abs(q.xz - _GardenHeart.xz); lip = step(min(e.x, e.y), .045); }
    if (_GardenLamp.w > .01) { float e = distance(w, _GardenLamp.xyz) + n * .28 - _GardenLamp.w; lip = max(lip, step(abs(e), .035)); q += normalize(w - _GardenLamp.xyz + 1e-4) * n * .28; }
    if (GardenStill() || GardenLit(w)) return GardenPick(_GardenTurn.y, q);
    float age = GardenAge(w) + n * .10;
    if (age < 0) { shade = lerp(.62, 1, saturate(-age / .07)); lip = 0; return GardenPick(_GardenTurn.x, q); }
    lip = max(lip, step(age, .030)); return GardenPick(_GardenTurn.y, q);
}

half3 GardenLight(half3 albedo, half ao, float3 N, float3 V, float3 w, float4 clip, half spec, half gloss, half metal, half rimk, half through)
{
    half nv = saturate(dot(N, V));
    half3 sum = albedo * lerp(_LibGround.rgb, _LibSky.rgb, N.y * .5 + .5) * ao * ao * (1 - .72 * metal);
    half3 specTint = lerp(half3(1,1,1), albedo * 1.6, metal);
    Light s = GetMainLight(TransformWorldToShadowCoord(w));
    half sh = saturate(1 - (1 - s.shadowAttenuation) / max(_MainLightShadowParams.x, .05));
    sh = lerp(1, lerp(sh, 1, GetMainLightShadowFade(w)), _LibSun.a);
    half nl = dot(N, s.direction), d = smoothstep(-.12, .62, nl);
    d = max(d, through * smoothstep(-.1, .9, -nl) * .75);
    half k = pow(saturate(dot(N, SafeNormalize(s.direction + V))), gloss) * spec * saturate(nl * 4);
    sum += _LibSun.rgb * sh * (albedo * d * lerp(ao, 1, .5) + specTint * k * lerp(saturate(dot(albedo, 1.6)), 1, metal) * .6);
    InputData inputData = (InputData)0; inputData.positionWS = w; inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(clip);
#if defined(_ADDITIONAL_LIGHTS) || defined(_CLUSTER_LIGHT_LOOP)
    uint count = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(count)
        Light l = GetAdditionalLight(lightIndex, w, half4(1,1,1,1)); half3 e = l.color * l.distanceAttenuation; e /= 1 + .30 * max(e.r, max(e.g, e.b));
        half a = saturate((dot(N, l.direction) + .22) / 1.22); sum += e * albedo * a * a * lerp(ao, 1, .45);
    LIGHT_LOOP_END
#endif
    half rim = pow(1 - nv, 3.2) * rimk * ao * saturate(.65 + N.y * .5);
    sum += rim * _LibSky.rgb * (albedo * 1.4 + .16);
    sum += metal * albedo * pow(saturate(reflect(-V, N).y * .5 + .5), 3) * .22 * ao;
    return sum;
}
half3 GardenFog(half3 c, float3 w) { return lerp(c, _LibFog.rgb, 1 - exp(-distance(w, _WorldSpaceCameraPos) * _LibFog.a)); }
#endif
