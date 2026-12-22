#ifndef LIBRARY_GATE
#define LIBRARY_GATE
// Two searchlights of level 17. pos.w = range, dir.w = cosine of the edge, on.x / on.y = power of each lamp
float4 _GateLampPos[2], _GateLampDir[2], _GateLampOn, _GateMurk;
float GateBeam(float3 p)
{
    float sum = 0;
    [unroll] for (int k = 0; k < 2; k++)
    {
        float3 d = p - _GateLampPos[k].xyz; float l = max(length(d), .001), c = dot(d / l, _GateLampDir[k].xyz);
        sum = max(sum, (k == 0 ? _GateLampOn.x : _GateLampOn.y) * smoothstep(_GateLampDir[k].w, lerp(_GateLampDir[k].w, 1, .45), c) * saturate(1.3 - l / _GateLampPos[k].w));
    }
    return sum;
}
#endif
