// SPDX-License-Identifier: GPL-3.0-only

// Build equirectangular surface textures from planetary science rasters.
// Build instructions, input sources and illustrative regions are in Credits.md.
#include <vips/vips8>

#include <algorithm>
#include <array>
#include <cassert>
#include <cmath>
#include <cstdint>
#include <filesystem>
#include <iostream>
#include <vector>

using vips::VImage;
using Color = std::array<float, 3>;
namespace fs = std::filesystem;

struct Body
{
    int id;
    const char* file;
    int width;
    bool center180;
    float median;
    Color tint;
    float contrast;
};

const Body bodies[] =
{
    {9, "pluto.jpg", 4096, true, 155, {173, 145, 130}, 1},
    {10, "Ceres_Dawn_FC_DLR_global_20ppd_Oct2015.tif", 4096, true, 131, {115, 112, 108}, .89f},
    {15, "mar1kuu2.tif", 2048, false, 100, {122, 110, 99}, .94f},
    {16, "mar2kuu2.tif", 2048, false, 111, {137, 123, 109}, .83f},
    {17, "Io_GalileoSSI-Voyager_Global_Mosaic_ClrMerge_1km.tif", 4096, false, 122, {164, 140, 91}, 1},
    {18, "europa.tif", 4096, true, 153, {190, 170, 148}, .89f},
    {19, "ganymede.tif", 4096, true, 113, {130, 120, 111}, 1},
    {20, "Callisto_Voyager_GalileoSSI_global_mosaic_1km.tif", 4096, true, 55, {85, 76, 68}, 1.12f},
    {21, "Titan_ISS_P19658_Mosaic_Global_4km.tif", 2048, true, 134, {215, 155, 75}, .31f},
    {22, "enceladus.tif", 4096, true, 162, {197, 205, 210}, 1.08f},
    {23, "rheaCassini.jpg", 4096, true, 130, {168, 164, 160}, .85f},
    {24, "ura5vuu2.tif", 2048, false, 103, {151, 148, 145}, 1.02f},
    {25, "ura1vuu2.tif", 2048, false, 107, {163, 163, 162}, 1.21f},
    {26, "ura2vuu2.tif", 2048, false, 130, {94, 92, 91}, 1.1f},
    {27, "ura3vuu2.tif", 2048, false, 141, {142, 133, 127}, .93f},
    {28, "ura4vuu2.tif", 2048, false, 118, {136, 123, 116}, .84f},
    {29, "Triton_Voyager2_ClrMosaic_GlobalFill_600m.tif", 4096, false, 158, {171, 166, 160}, .9f},
    {30, "Charon_NewHorizons_Global_Mosaic_300m_Jul2017_8bit.tif", 4096, false, 124, {143, 142, 140}, .87f},
    {31, "", 2048, false, 100, {81, 74, 67}, 1},
    {32, "", 2048, false, 100, {95, 88, 82}, 1},
};

float mix(float a, float b, float t)
{
    return a + (b - a) * t;
}

float smooth(float a, float b, float x)
{
    float t = std::clamp((x - a) / (b - a), 0.f, 1.f);
    return t * t * (3 - 2 * t);
}

float hash(int x, int y, int z)
{
    uint32_t k = x * 73856093u ^ y * 19349663u ^ z * 83492791u;
    k = (k ^ (k >> 16)) * 0x7feb352du;
    k = (k ^ (k >> 15)) * 0x846ca68bu;
    return ((k ^ (k >> 16)) >> 8) / 16777216.f;
}

float noise(float x, float y, float z)
{
    int i = std::floor(x);
    int j = std::floor(y);
    int k = std::floor(z);
    float u = smooth(0, 1, x - i);
    float v = smooth(0, 1, y - j);
    float w = smooth(0, 1, z - k);
    auto row = [&](int b, int c)
    {
        return mix(hash(i, b, c), hash(i + 1, b, c), u);
    };
    return mix(mix(row(j, k), row(j + 1, k), v),
               mix(row(j, k + 1), row(j + 1, k + 1), v), w);
}

// Synthetic partial coverage is evaluated in 3D so meridians have no seam
// and the apparent grain size does not shrink at the poles.
float regolith(int id, double longitude, double latitude)
{
    float x = std::cos(latitude) * std::cos(longitude);
    float y = std::cos(latitude) * std::sin(longitude);
    float z = std::sin(latitude);
    float height = 0;
    for (int scale = 3; scale <= 768; scale *= 2)
    {
        float u = x * scale + id * 9.1f;
        float v = y * scale + id * 7.4f;
        float w = z * scale + id * 4.5f;
        float sample = noise(u, v, w);
        height += (sample - .5f) * (scale < 192 ? 17.f : 24.f);
        if (id >= 31)
        {
            height += 12 * (.3f - std::abs(2 * sample - 1));
        }
        else if (scale >= 12 && scale < 384)
        {
            // Sparse impact bowls with brighter rims.
            float radius = .08f + .23f * hash(std::floor(u), std::floor(v), std::floor(w));
            float dx = u - std::floor(u) - .5f;
            float dy = v - std::floor(v) - .5f;
            float dz = w - std::floor(w) - .5f;
            float r = std::sqrt(dx * dx + dy * dy + dz * dz) / radius;
            height += 32 * (smooth(.77f, 1.f, r) - smooth(1.f, 1.36f, r))
                    - 28 * (1 - smooth(.46f, .97f, r));
        }
    }
    return height;
}

Color albedo(const Body& body, Color raw, float y)
{
    float gray = (raw[0] + raw[1] + raw[2]) / 3;
    float value = (gray - body.median) * body.contrast;
    Color color = body.tint;
    if (body.id == 9 || body.id == 17 || body.id == 19)
    {
        return raw;
    }
    if (body.id == 18)
    {
        // Grayscale Galileo SSI. The reddish-brown fracture tint is illustrative.
        float ice = smooth(67, 205, gray);
        return {190 + value * .85f, 138 + value + 44 * ice, 106 + value + 62 * ice};
    }
    if (body.id == 21)
    {
        // Low-contrast surface through Titan's orange atmospheric haze.
        value += 12 * std::cos(6.2831853f * (y + .45f));
    }
    if (body.id == 23 || body.id == 29)
    {
        for (int channel = 0; channel < 3; ++channel)
        {
            color[channel] += (raw[channel] - gray) * .45f;
        }
    }
    if (body.id == 30)
    {
        float cap = 1 - smooth(.07f, .26f, y);
        color[0] += 32 * cap;
        color[2] -= 12 * cap;
    }
    for (float& component : color)
    {
        component += value;
    }
    return color;
}

VImage observations(const Body& body, const fs::path& directory)
{
    auto source = VImage::new_from_file((directory / body.file).c_str());
    if (body.id == 22)
    {
        // Schenk's float mosaic uses an extreme negative sentinel outside the grid.
        source = (source > 0).ifthenelse(source * .018 - 32, 162).cast(VIPS_FORMAT_UCHAR);
    }
    auto scale = VImage::option()->set("vscale", .5 * body.width / source.height());
    auto image = source.resize(double(body.width) / source.width(), scale).cast(VIPS_FORMAT_UCHAR);
    return body.center180 ? image.wrap(VImage::option()->set("x", body.width / 2)->set("y", 0)) : image;
}

// For partial-hemisphere observations, feather through the photographed
// terminator rather than treating the hard black boundary as terrain.
std::vector<int> limb(const Body& body, const uint8_t* data, int bands, bool north)
{
    int width = body.width;
    int height = width / 2;
    int step = north ? 1 : -1;
    std::vector<int> boundary(width, north ? 0 : height - 1);
    for (int x = 0; x < width; ++x)
    {
        for (int y = boundary[x]; y >= 0 && y < height; y += step)
        {
            if (data[(y * width + x) * bands] > 42)
            {
                boundary[x] = y;
                break;
            }
        }
    }
    for (int pass = 0; pass < 2; ++pass)
    {
        auto copy = boundary;
        int radius = width / 50;
        for (int x = 0; x < width; ++x)
        {
            int sum = 0;
            for (int dx = -radius; dx <= radius; ++dx)
            {
                sum += copy[(x + dx + width) % width];
            }
            boundary[x] = sum / (2 * radius + 1);
        }
    }
    return boundary;
}

void closeMeridian(uint8_t* row, int width)
{
    for (int c = 0; c < 3; ++c)
    {
        for (int x = 0; x < width / 70; ++x)
        {
            auto& a = row[x * 3 + c];
            auto& b = row[(width - 1 - x) * 3 + c];
            float t = .5f * (1 - smooth(0, width / 70, x));
            float delta = t * (b - a);
            a = std::round(a + delta);
            b = std::round(b - delta);
        }
    }
}

void bake(const Body& body, const fs::path& directory, const fs::path& output)
{
    const int width = body.width;
    const int height = width / 2;
    const double pi = std::acos(-1.);
    const bool estimated = body.id >= 31;
    size_t bytes = 0;
    int bands = 0;
    uint8_t* data = nullptr;
    if (!estimated)
    {
        auto raster = observations(body, directory);
        bands = raster.bands();
        data = static_cast<uint8_t*>(raster.write_to_memory(&bytes));
        assert((bands == 1 || bands == 3) && raster.width() == width);
        assert(raster.height() == height && bytes == size_t(width * height * bands));
    }
    bool north = body.id >= 24 && body.id <= 29;
    bool south = body.id == 9 || body.id == 30;
    std::vector<int> boundary;
    if (north || south)
    {
        boundary = limb(body, data, bands, north);
    }
    std::vector<uint8_t> pixels(width * height * 3);
    for (int y = 0; y < height; ++y)
    {
        float v = (y + .5f) / height;
        for (int x = 0; x < width; ++x)
        {
            int index = y * width + x;
            Color raw{};
            if (data)
            {
                for (int c = 0; c < 3; ++c)
                {
                    raw[c] = data[index * bands + c % bands];
                }
            }
            float gray = (raw[0] + raw[1] + raw[2]) / 3;
            float coverage = estimated ? 0 : smooth(5, body.id == 20 ? 22 : 39, gray);
            if (body.id == 30 && v < .5f)
            {
                coverage = 1;
            }
            if (north || south)
            {
                float distance = (north ? y - boundary[x] : boundary[x] - y) / float(height);
                coverage *= smooth(.005f, .14f, distance);
            }
            if (body.id == 29)
            {
                coverage *= 1 - smooth(.79f, .87f, v);
            }
            if (body.id == 16)
            {
                coverage = 1 - smooth(158, 176, gray) * (1 - smooth(.14f, .4f, v));
            }
            Color color = albedo(body, raw, v);
            if (coverage < 1)
            {
                float delta = regolith(body.id, (2 * (x + .5) / width - 1) * pi, (.5 - v) * pi);
                for (int c = 0; c < 3; ++c)
                {
                    color[c] = mix(body.tint[c] + delta, color[c], coverage);
                }
            }
            float pole = smooth(.94f, .999f, std::abs(2 * v - 1));
            for (int c = 0; c < 3; ++c)
            {
                if (body.id != 30 || v > .5f)
                {
                    color[c] = mix(color[c], body.tint[c], pole);
                }
                pixels[index * 3 + c] = std::clamp(color[c] + .5f, 0.f, 255.f);
            }
        }
        if (body.id == 15 || body.id == 16 || north)
        {
            closeMeridian(pixels.data() + y * width * 3, width);
        }
    }
    g_free(data);
    auto texture = VImage::new_from_memory(pixels.data(), pixels.size(), width, height, 3, VIPS_FORMAT_UCHAR);
    auto file = output / ("b" + std::to_string(body.id) + ".jpg");
    texture.jpegsave(file.c_str(), VImage::option()->set("Q", 94)->set("optimize_coding", true)->set("strip", true));
    std::cout << file << ' ' << width << 'x' << height << std::endl;
}

int main(int argc, char** argv)
{
    if (argc != 3 || VIPS_INIT(argv[0]))
    {
        std::cerr << "Usage: bake_surfaces source_directory output_directory\n";
        return 1;
    }
    vips_cache_set_max(0);
    fs::create_directories(argv[2]);
    for (const auto& body : bodies)
    {
        for (int sample = -90; sample <= 90; ++sample)
        {
            const double pi = std::acos(-1.);
            const double latitude = sample * pi / 180;
            float first = regolith(body.id, -pi, latitude);
            float last = regolith(body.id, pi, latitude);
            assert(std::isfinite(first) && std::abs(first - last) < .001f);
        }
        bake(body, argv[1], argv[2]);
    }
    vips_shutdown();
}
