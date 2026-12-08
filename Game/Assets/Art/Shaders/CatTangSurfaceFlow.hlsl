#ifndef CAT_TANG_SURFACE_FLOW_INCLUDED
#define CAT_TANG_SURFACE_FLOW_INCLUDED

// Shared by the opaque fire, its outline and the additive shell.
// No random per-renderer seed: body and glow must keep the same holes and tips.
float SurfaceHash(float3 p)
{
    p = frac(p * 0.3183099 + 0.1); p *= 17.0;
    return frac(p.x * p.y * p.z * (p.x + p.y + p.z));
}
float SurfaceNoise(float3 p)
{
    float3 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
    return lerp(lerp(lerp(SurfaceHash(i), SurfaceHash(i + float3(1,0,0)), f.x),
                     lerp(SurfaceHash(i + float3(0,1,0)), SurfaceHash(i + float3(1,1,0)), f.x), f.y),
                lerp(lerp(SurfaceHash(i + float3(0,0,1)), SurfaceHash(i + float3(1,0,1)), f.x),
                     lerp(SurfaceHash(i + float3(0,1,1)), SurfaceHash(i + float3(1,1,1)), f.x), f.y), f.z);
}
float2 SurfacePlane(float3 p) { return _SurfaceFlow.y > 0.5 ? p.xy : p.xz; }

float3 SurfaceDeform(float3 p)
{
    float t = _SurfaceTime;
    if (_SurfaceFlow.x > 0.5 && _SurfaceFlow.x < 1.5)
    {
        float h = saturate(p.y / max(0.1, _SurfaceFlow.z));
        float a = atan2(p.z, p.x);
        float flutter = sin(a * 7 + t * 8.1) * 0.16 + sin(a * 13 - t * 11.7) * 0.09;
        float curl = sin(a * 5 - h * 4 + t * 5.4);
        p.y *= 1 + h * flutter;
        p.xz += float2(-p.z, p.x) * h * h * curl * 0.14;
        p.xz *= 1 + h * sin(a * 9 + t * 7.3) * 0.055;
    }
    else if (_SurfaceFlow.x >= 1.5)
    {
        float2 q = SurfacePlane(p);
        float a = atan2(q.y, q.x);
        float ripple = sin(a * 11 - t * 8) * 0.018 + sin(a * 19 + t * 5) * 0.009;
        if (_SurfaceFlow.y > 0.5) p.xy *= 1 + ripple;
        else p.xz *= 1 + ripple;
    }
    return p;
}

// Signed coverage: opaque pass clips at zero; glow gets a soft edge from it.
float SurfaceCoverage(float3 p)
{
    if (_SurfaceFlow.x < 0.5) return 1;
    float t = _SurfaceTime;
    if (_SurfaceFlow.x < 1.5)
    {
        float h = saturate(p.y / max(0.1, _SurfaceFlow.z));
        float n = SurfaceNoise(float3(p.x * 7, p.y * 5 - t * 4.5, p.z * 7));
        float fine = SurfaceNoise(float3(p.x * 15, p.y * 9 - t * 7, p.z * 15));
        // Preserve the silhouette. Cutting across a whole ribbon made rigid chunks.
        return 1;
    }
    float2 q = SurfacePlane(p) / max(0.1, _SurfaceFlow.w);
    float a = atan2(q.y, q.x);
    float n = 0.52 + sin(a * 5 + t * 2.8) * 0.25 + sin(a * 11 - t * 4.1) * 0.16;
    float threshold = lerp(0.25, 0.70, smoothstep(0, 1, _SurfaceAge));
    // A pressure-wave crest stays connected; variation belongs in light and alpha.
    return 1;
}

float SurfaceHeat(float3 p)
{
    float t = _SurfaceTime;
    float result = 0.4;
    if (_SurfaceFlow.x < 1.5)
    {
        float h = saturate(p.y / max(0.1, _SurfaceFlow.z));
        float n = SurfaceNoise(float3(p.x * 7, p.y * 5 - t * 4.5, p.z * 7));
        // Saturated flowing body, small hot roots; white restricted to tiny accents.
        result = min(_SurfaceFlow.z < 0.22 ? 0.58 : 0.79, 0.41 + n * 0.28 + (1 - h) * 0.12);
    }
    else
    {
        float2 q = SurfacePlane(p) / max(0.1, _SurfaceFlow.w);
        float a = atan2(q.y, q.x);
        float streak = pow(saturate(sin(a * 17 + length(q) * 23 - t * 9)), 8);
        result = 0.36 + streak * 0.24 - _SurfaceAge * 0.10;
    }
    return result;
}
#endif
