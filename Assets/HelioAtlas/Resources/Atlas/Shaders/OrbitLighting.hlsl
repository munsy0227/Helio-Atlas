// SPDX-License-Identifier: GPL-3.0-only

#ifndef HELIO_LIGHTING
#define HELIO_LIGHTING
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

float diskVisibility(float separation, float sun, float occluder)
{
    if (separation >= sun + occluder)
    {
        return 1;
    }
    if (separation <= abs(sun - occluder))
    {
        return saturate(1 - occluder * occluder / (sun * sun));
    }
    float a = (separation * separation + sun * sun - occluder * occluder) / (2 * separation);
    float b = separation - a;
    float area = sun * sun * acos(clamp(a / sun, -1, 1))
        + occluder * occluder * acos(clamp(b / occluder, -1, 1))
        - separation * sqrt(max(0, sun * sun - a * a));
    return saturate(1 - area / (PI * sun * sun));
}

// Positions are relative to the receiver, in equatorial radii.
float visibility(float3 position, float3 sunDir, float sunRadius, float4 blocker)
{
    if (blocker.w <= 0)
    {
        return 1;
    }
    float3 ray = blocker.xyz - position;
    float along = dot(ray, sunDir);
    if (along <= 0)
    {
        return 1;
    }
    float d = length(cross(ray, sunDir));
    float radius = max(along * sunRadius, 0.00001);
    return diskVisibility(d, radius, blocker.w);
}

float band(float r, float width, float inner, float outer)
{
    // Integrate the radial interval over the pixel even when individual rings are subpixel.
    return saturate(.5 + (r-inner) / width) - saturate(.5 + (r-outer) / width);
}

TEXTURE2D(_RingTex);
SAMPLER(sampler_RingTex);

float ringDensity(float r, int body, float lod, float footprint)
{
    float width = clamp(footprint, .004, .22);
    float density = .0018 * band(r, width, 1.75, 1.83) + .0008 * band(r, width, 1.36, 1.9);
    if (body == 6)
    {
        float u = (r * 58232 - 69300) / 71700;
        density = SAMPLE_TEXTURE2D_LOD(_RingTex, sampler_RingTex, float2(saturate(u), .5), lod).a
            * band(r, width, 1.19, 2.421);
    }
    else if (body == 7)
    {
        density = .31 * band(r, width, 1.995, 2.017) + .31 * band(r, width, 1.88, 1.89)
            + .23 * band(r, width, 1.845, 1.853) + .2 * band(r, width, 1.745, 1.758)
            + .08 * band(r, width, 1.62, 1.93);
    }
    else if (body == 8)
    {
        density = .075 * band(r, width, 2.54, 2.56) + .029 * band(r, width, 2.145, 2.16) + .005 * band(r, width, 1.7, 2.16);
    }
    return density;
}
#endif
