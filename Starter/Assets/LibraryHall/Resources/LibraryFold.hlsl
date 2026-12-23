// Level 16. The street is real depth in 3D; folding squeezes every depth onto the page the player stands on, in a wave that starts at the player.
#ifndef LIBRARY_FOLD
#define LIBRARY_FOLD
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "LibraryCommon.hlsl"
float4 _FoldStreet;   // xyz the street's direction in the world, w player's place along it
float4 _FoldDepth;    // xyz the depth direction, w depth of the page
float4 _FoldBase;     // xyz world position of the level's origin
float4 _Fold;         // x 0 deep .. 1 flat, y peek hole on, z how loud the graph paper is, w thickness left in the page
float4 _FoldEye;      // xyz world position of the player's chest
float4 _FoldInk;      // rgb the pale ink scenery fades into on the flat page, each page of the book has its own
#define FoldPage _FoldInk.rgb

float FoldAt(float along) { float d = saturate(abs(along - _FoldStreet.w) / 46); return smoothstep(0, 1, saturate(_Fold.x * 1.45 - d * .45)); }
float FoldLong(float3 p) { return dot(p - _FoldBase.xyz, _FoldStreet.xyz); }
float FoldFar(float3 p) { return dot(p - _FoldBase.xyz, _FoldDepth.xyz); }
/// squeezes a world position; far keeps the true depth
float3 FoldPress(float3 p, out float far, out float k)
{
    far = FoldFar(p); k = FoldAt(FoldLong(p));
    return p - _FoldDepth.xyz * ((far - _FoldDepth.w) * k * (1 - _Fold.w));
}
/// draws a thing a step nearer without moving it on the page
float4 FoldLift(float4 c, float3 p, float step)
{
    if (step == 0) return c;
    float4 n = TransformWorldToHClip(p + UNITY_MATRIX_V[2].xyz * step);
    c.z = n.z / n.w * c.w; return c;
}
half FoldShade(float3 p)
{
    Light s = GetMainLight(TransformWorldToShadowCoord(p));
    half shade = saturate(1 - (1 - s.shadowAttenuation) / max(_MainLightShadowParams.x, .05));
    return lerp(1, lerp(shade, 1, GetMainLightShadowFade(p)), _LibSun.a);
}
half3 FoldLit(half3 albedo, float3 N, float3 p, half shadows)
{
    half nl = saturate(dot(N, _MainLightPosition.xyz) * .85 + .15);
    return albedo * (lerp(_LibGround.rgb, _LibSky.rgb, N.y * .5 + .5) + _LibSun.rgb * nl * lerp(1, FoldShade(p), shadows));
}
float FoldDither(float2 pixel) { return frac(52.9829189 * frac(dot(floor(pixel), float2(.06711056, .00583715)))); }
/// things between the camera and the player open a round hole in 3D; floors never do
void FoldPeek(float3 p, float3 N, float2 pixel)
{
    if (_Fold.y <= .01 || abs(N.y) > .6) return;
    float3 c = _WorldSpaceCameraPos, a = _FoldEye.xyz - c; float l = length(a); a /= l; float t = dot(p - c, a);
    if (t > l - .9) return;
    float r = _Fold.y * 1.55 * (t / l) + .02, d = length(p - c - a * t);
    if (d < r) clip(smoothstep(r * .78, r, d) - FoldDither(pixel) - .001);
}
/// something big between the camera and the player turns into a see-through screen, so it still looms but never hides the way
void FoldVeil(float3 p, float2 pixel, float veil, float flatness)
{
    if (veil <= 0 || flatness > .5) return;
    float3 a = _FoldEye.xyz - _WorldSpaceCameraPos; float l = length(a), t = dot(p - _WorldSpaceCameraPos, a / l);
    clip(lerp(1, .24, saturate((l + 1.2 - t) / 1.5) * veil) - FoldDither(pixel) * .998 - .001);
}
/// a wall across the street that the player has already passed steps aside while the camera is still behind it
void FoldPassed(float3 p, float2 pixel)
{
    float x = FoldLong(p), eye = FoldLong(_WorldSpaceCameraPos); if (eye > x + .2) return;
    clip(1 - saturate((_FoldStreet.w - x - .25) / .7) * saturate(_Fold.y * 1.6) - FoldDither(pixel) * .998 - .001);
}
#endif
