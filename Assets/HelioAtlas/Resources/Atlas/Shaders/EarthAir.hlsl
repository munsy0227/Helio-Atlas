// SPDX-License-Identifier: GPL-3.0-only

#ifndef HELIO_EARTH_AIR
#define HELIO_EARTH_AIR

// Kilometres in the planet's sphere-normalized space. The two exponential
// profiles approximate molecular and aerosol extinction, respectively.
static const float PlanetKm = 6371;
static const float TopKm = 85;
static const float2 ScaleKm = float2(8.0, 1.45);
static const float3 Molecular = float3(.0058, .0135, .0331);
static const float3 Aerosol = float3(.014, .013, .012);
float _AtlasDetail;

float distanceToLayer(float cosine, float altitude)
{
    float x = PlanetKm * cosine;
    return sqrt(x * x + altitude * (2 * PlanetKm + altitude)) - x;
}

float3 clearPath(float2 column)
{
    return exp(-Molecular * column.x - Aerosol * column.y);
}

// Approximate a spherical slant column. For a setting Sun subtract the
// outward path from the full chord, and smoothly cover the finite solar disc.
float3 sunlightAt(float height, float cosine, float2 density)
{
    float2 curvature = .63662 * ScaleKm / PlanetKm;
    float2 column = density * ScaleKm / (.5 * abs(cosine) + sqrt(.25 * cosine * cosine + curvature));
    float lowest = height - .5 * PlanetKm * min(cosine,0) * min(cosine,0);
    if (cosine < 0)
    {
        column = 2 * exp(-max(0,lowest) / ScaleKm) * ScaleKm * rsqrt(curvature) - column;
    }
    return clearPath(max(0,column)) * smoothstep(-1.9,1.9,lowest);
}

struct AirPath
{
    float3 transmission;
    float3 radiance;
};

AirPath airAlong(float3 pointKm, float3 V, float3 L, float pathKm, int steps)
{
    float ct = clamp(dot(-V,L),-1,1);
    float rPhase = .059683 * (1 + ct * ct);
    const float g = .84;
    float k = 1 + g*g - 2*g*ct;
    float mPhase = .079577 * (1 - g*g) * rsqrt(k) / k;
    float stepKm = pathKm / steps;
    float2 traveled = 0;
    float3 sum = 0;
    [loop]
    for (int i = 0; i < steps; ++i)
    {
        float3 q = pointKm + V * (pathKm - (i + .5) * stepKm);
        float radius = length(q);
        float height = max(0, radius - PlanetKm);
        float2 density = exp(-height / ScaleKm);
        float2 segment = stepKm * density;
        float3 direct = sunlightAt(height, dot(q,L) / radius, density);
        float3 toEye = clearPath(traveled + .5 * segment);
        sum += direct * toEye * (rPhase * Molecular * segment.x + .88 * mPhase * Aerosol * segment.y);
        traveled += segment;
    }
    AirPath air;
    air.transmission = clearPath(traveled);
    air.radiance = 9.2 * sum;
    return air;
}
#endif
