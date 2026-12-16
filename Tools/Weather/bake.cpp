// SPDX-License-Identifier: GPL-3.0-only

// Original periodic Perlin-Worley density and cellular erosion fields for Helio Atlas.
#include <algorithm>
#include <array>
#include <cassert>
#include <cmath>
#include <cstdint>
#include <fstream>
#include <iostream>
#include <vector>

constexpr int Side = 128;
using Field = std::array<float, 2>;

struct Point
{
    float x, y, z;
};

uint32_t hash(int x, int y, int z, int cells, uint32_t seed)
{
    auto wrap = [cells](int i)
    {
        int a = i % cells;
        return uint32_t(a < 0 ? a + cells : a);
    };
    uint32_t h = wrap(x) * 0xd1b54a35u ^ wrap(y) * 0x9e3779b9u
               ^ wrap(z) * 0x85ebca6bu ^ seed;
    h = (h ^ (h >> 16)) * 0x7feb352du;
    h = (h ^ (h >> 15)) * 0x846ca68bu;
    return h ^ (h >> 16);
}

float fade(float a)
{
    return a * a * a * (a * (6 * a - 15) + 10);
}

float perlin(Point p, int n, uint32_t seed)
{
    static constexpr Point gradients[] =
    {
        {1, 1, 0}, {-1, 1, 0}, {1, -1, 0}, {-1, -1, 0},
        {0, 1, 1}, {0, -1, 1}, {0, 1, -1}, {0, -1, -1},
        {1, 0, 1}, {-1, 0, 1}, {1, 0, -1}, {-1, 0, -1}
    };
    int x = std::floor(p.x * n), y = std::floor(p.y * n), z = std::floor(p.z * n);
    float u = p.x * n - x, v = p.y * n - y, w = p.z * n - z;
    float a = fade(u), b = fade(v), c = fade(w);
    float value = 0;
    for (int vertex = 0; vertex < 8; ++vertex)
    {
        int i = vertex & 1, j = vertex >> 1 & 1, k = vertex >> 2;
        Point g = gradients[hash(x + i, y + j, z + k, n, seed) % 12];
        float d = g.x * (u - i) + g.y * (v - j) + g.z * (w - k);
        value += d * (i ? a : 1 - a) * (j ? b : 1 - b) * (k ? c : 1 - c);
    }
    return value * .70710678f;
}

float cells(Point p, int n, uint32_t seed)
{
    int x = std::floor(p.x * n), y = std::floor(p.y * n), z = std::floor(p.z * n);
    float u = p.x * n - x, v = p.y * n - y, w = p.z * n - z;
    float distance2 = 1;
    for (int neighbor = 0; neighbor < 27; ++neighbor)
    {
        int i = neighbor % 3 - 1, j = neighbor / 3 % 3 - 1, k = neighbor / 9 - 1;
        uint32_t key = hash(x + i, y + j, z + k, n, seed);
        auto jitter = [](uint32_t bits)
        {
            return .058f + .884f * (bits & 1023u) / 1023.f;
        };
        // Wrap the feature ID only. Its distance is measured in the local cell.
        float dx = u - i - jitter(key);
        float dy = v - j - jitter(key >> 10);
        float dz = w - k - jitter(key >> 20);
        distance2 = std::min(distance2, dx * dx + dy * dy + dz * dz);
    }
    return 1 - std::sqrt(distance2);
}

Field sample(Point p)
{
    // Low-frequency flow perturbs the cellular lattice without breaking tiling.
    Point q =
    {
        p.x + .048f * perlin(p, 3, 171),
        p.y + .048f * perlin(p, 3, 391),
        p.z + .048f * perlin(p, 3, 739)
    };
    float mass = 0, amplitude = 1;
    for (int n = 3; n <= 48; n *= 2)
    {
        mass += amplitude * perlin(q, n, 9633u + n);
        amplitude *= .54f;
    }
    float billows = .56f * cells(q, 6, 153) + .28f * cells(q, 12, 263)
                  + .16f * cells(q, 24, 375);
    float erosion = .56f * cells(q, 9, 849) + .28f * cells(q, 18, 253)
                  + .16f * cells(q, 36, 949);
    float edge = .81f * (1 - billows);
    return {(.725f + .46f * mass - edge) / (1 - edge), 1.64f * erosion - .27f};
}

void verifyPeriod()
{
    for (int i = 0; i < Side; ++i)
    {
        float u = (i + .5f) / Side, v = ((i * 71) % Side + .5f) / Side;
        auto check = [](Field a, Field b)
        {
            assert(std::abs(a[0] - b[0]) < .00005f && std::abs(a[1] - b[1]) < .00005f);
        };
        check(sample({0, u, v}), sample({1, u, v}));
        check(sample({v, 0, u}), sample({v, 1, u}));
        check(sample({u, v, 0}), sample({u, v, 1}));
        check(sample({u - 1, u, v}), sample({u, u + 1, v - 1}));
    }
}

void verifyEdges(const std::vector<uint8_t>& data)
{
    for (int stride : {1, Side, Side * Side})
    {
        for (int c = 0; c < 2; ++c)
        {
            double seam = 0, interior = 0;
            for (int i = 0; i < Side * Side * Side; ++i)
            {
                bool end = i / stride % Side == Side - 1;
                int j = i + (end ? 1 - Side : 1) * stride;
                (end ? seam : interior) += std::abs(data[2 * i + c] - data[2 * j + c]);
            }
            // Centers on opposite sides of the seam are one texel apart.
            double ratio = seam * (Side - 1) / interior;
            std::cout << "XYZ"[stride == 1 ? 0 : stride == Side ? 1 : 2]
                      << "RG"[c] << " edge ratio=" << ratio << '\n';
            assert(ratio > .75 && ratio < 1.25);
        }
    }
}

int main(int argc, char** argv)
{
    if (argc != 2)
    {
        std::cerr << "Usage: bake output.rg8\n";
        return 1;
    }
    verifyPeriod();
    std::vector<uint8_t> data(2 * Side * Side * Side);
    double sum[2] = {}, squares[2] = {};
    for (int i = 0; i < Side * Side * Side; ++i)
    {
        Field value = sample({(i % Side + .5f) / Side,
                              (i / Side % Side + .5f) / Side,
                              (i / (Side * Side) + .5f) / Side});
        for (int c = 0; c < 2; ++c)
        {
            assert(std::isfinite(value[c]));
            uint8_t byte = std::lround(255 * std::clamp(value[c], 0.f, 1.f));
            data[2 * i + c] = byte;
            double a = byte / 255.;
            sum[c] += a;
            squares[c] += a * a;
        }
    }
    for (int c = 0; c < 2; ++c)
    {
        double mean = sum[c] * 2 / data.size();
        double sigma = std::sqrt(squares[c] * 2 / data.size() - mean * mean);
        std::cout << "RG"[c] << " mean=" << mean << " std=" << sigma << '\n';
        assert(mean > .35 && mean < .65 && sigma > .10 && sigma < .3);
    }
    verifyEdges(data);
    std::ofstream out(argv[1], std::ios::binary);
    out.write(reinterpret_cast<const char*>(data.data()), data.size());
    out.close();
    return out ? 0 : 1;
}
