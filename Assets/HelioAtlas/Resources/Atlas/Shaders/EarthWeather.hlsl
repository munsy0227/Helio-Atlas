// SPDX-License-Identifier: GPL-3.0-only

#ifndef HELIO_EARTH_WEATHER
#define HELIO_EARTH_WEATHER

TEXTURE3D(_Weather);
SAMPLER(sampler_Weather);

// Geometry follows the curved Earth. The cloud image controls coverage; the
// two periodic channels determine where vapour condenses within each column.
float cloudDensity(float3 p, float coverage, float height)
{
    float2 cells = SAMPLE_TEXTURE3D_LOD(_Weather, sampler_Weather, p / 220.0, 0).rg;
    float erosion = SAMPLE_TEXTURE3D_LOD(_Weather, sampler_Weather, p.zxy / 61.0, 0).g;
    float shape = saturate((cells.r - .82 + .62 * coverage - .15 * (1-cells.g) - .14 * (.6-erosion)) * 3.4);
    float band = smoothstep(.014,.165,height) * (1-smoothstep(.38,1,height));
    return shape * band * smoothstep(.02,.14,coverage);
}

float4 weatherLayer(float2 layer, float2 sight, float3 N, float3 L, float3 V, float mu)
{
    float a = distanceToLayer(mu, 1.1);
    float b = distanceToLayer(mu, 12);
    int steps = _AtlasDetail < .5 ? 6 : (_AtlasDetail < 1.5 ? 10 : 15);
    float ds = (b - a) / steps;
    float trans = 1;
    float3 scattered = 0;
    float3 ground = TransformWorldToObjectDir(N) * PlanetKm;
    float3 towardEye = TransformWorldToObjectDir(V);
    float3 sunward = TransformWorldToObjectDir(L);
    float forward = pow(saturate(dot(L,-V)),12);
    [loop]
    for (int step = 0; step < steps; ++step)
    {
        float s = b - (step + .5) * ds;
        float2 coord = layer + sight * (s / PlanetKm);
        float cover = SAMPLE_TEXTURE2D_LOD(_Clouds, sampler_Albedo, coord, 0).r;
        float coverage = smoothstep(.022,.69,cover);
        float3 layerPos = ground + s * towardEye;
        float altitude = length(layerPos) - PlanetKm;
        float normalized = (altitude - 1.1) / 10.9;
        float3 p = layerPos * (1 + (altitude - 1) * (1.7 / PlanetKm));
        float density = cloudDensity(p, coverage, normalized);
        if (density > .001)
        {
            float sun = dot(normalize(layerPos), sunward);
            float shadow = cloudDensity(p + sunward * 8, coverage, normalized + .74 * sun);
            float3 direct = sunlightAt(altitude, sun, exp(-altitude / ScaleKm));
            float3 tint = lerp(float3(.048,.083,.14), float3(.19,.31,.47), smoothstep(-.18,.3,sun));
            float3 skyLight = tint * (.35 + .65 * normalized) * (.84 - .38 * shadow);
            float3 highlights = direct * (.35 + 1.3 * saturate(sun) + 1.44 * forward)
                * exp(-2.4 * shadow) * (.48 + normalized);
            float alpha = 1 - exp(-.28 * density * ds);
            scattered += trans * alpha * (skyLight + highlights);
            trans *= 1 - alpha;
            if (trans < .015)
            {
                break;
            }
        }
    }
    return float4(scattered, trans);
}
#endif
