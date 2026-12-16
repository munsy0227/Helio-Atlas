// SPDX-License-Identifier: GPL-3.0-only

// Reproject the 2019 OPAL cloud map for the scaled sphere in Geometry.cs.
#include <vips/vips8>

#include <algorithm>
#include <array>
#include <cmath>
#include <cstdint>
#include <iostream>
#include <vector>

using vips::VImage;

namespace
{
    constexpr int width = 7200;
    constexpr int height = 3600;
    constexpr int rows = 3196;
    constexpr double equatorial = 71492.0;
    constexpr double polar = 66854.0;
    constexpr double limit = 79.8;
    constexpr double radians = 3.14159265358979323846 / 180.0;
    using Color = std::array<double, 3>;

    double linear(double v)
    {
        return v <= 0.04045 ? v / 12.92 : std::pow((v + 0.055) / 1.055, 2.4);
    }

    uint8_t encode(double v)
    {
        double encoded = v <= 0.0031308 ? 12.92 * v : 1.055 * std::pow(v, 1 / 2.4) - 0.055;
        return static_cast<uint8_t>(std::lround(std::clamp(encoded, 0.0, 1.0) * 255));
    }
}

int main(int argc, char** argv)
{
    if (argc != 3 || VIPS_INIT(argv[0]))
    {
        std::cerr << "Usage: project heic1914b.tif b5.jpg\n";
        return 1;
    }

    auto image = VImage::new_from_file(argv[1]);
    if (image.width() != width || image.height() != rows || image.bands() != 3
        || image.format() != VIPS_FORMAT_UCHAR || !image.get_typeof(VIPS_META_ICC_NAME))
    {
        std::cerr << "Expected 7200 x 3196 RGB OPAL image with its embedded profile.\n";
        return 2;
    }
    // The source TIFF is ProPhoto RGB. The Unity texture is imported as sRGB.
    auto srgb = image.icc_transform("srgb", VImage::option()->set("embedded", true)).copy_memory();
    const auto* source = static_cast<const uint8_t*>(srgb.data());
    std::array<double, 256> lut;
    for (int i = 0; i < 256; ++i)
    {
        lut[i] = linear(i / 255.0);
    }

    // Estimate the unobserved polar colour from the nearest 1.6° of each hemisphere.
    Color means[2] = {};
    constexpr int band = 32;
    for (int pole = 0; pole < 2; ++pole)
    {
        for (int j = 2; j < band + 2; ++j)
        {
            int row = pole == 0 ? j : rows - 1 - j;
            for (int i = 0; i < width * 3; ++i)
            {
                means[pole][i % 3] += lut[source[row * width * 3 + i]] / (width * band);
            }
        }
    }

    // A meridian converges at each pole. Widen the support of the boundary
    // average accordingly, avoiding streaks from a stretched single pixel.
    std::vector<Color> sums[2];
    for (int pole = 0; pole < 2; ++pole)
    {
        sums[pole].resize(2 * width + 1);
        int row = pole == 0 ? 1 : rows - 3;
        for (int i = 0; i < 2 * width; ++i)
        {
            int pos = 3 * (row * width + (i + width / 2) % width);
            for (int c = 0; c < 3; ++c)
            {
                double a = lut[source[pos + c]];
                double b = lut[source[pos + width * 3 + c]];
                sums[pole][i + 1][c] = sums[pole][i][c] + (a + b) * 0.5;
            }
        }
    }

    std::vector<uint8_t> map(width * height * 3);
    for (int y = 0; y < height; ++y)
    {
        // Latitude on the unscaled UV sphere is the ellipsoid's reduced latitude.
        double beta = (90 - (y + 0.5) / 20) * radians;
        double phi = std::atan2(equatorial * std::sin(beta), polar * std::cos(beta)) / radians;
        double row = (rows - 1) * 0.5 - 20 * std::clamp(phi, -limit, limit);
        int upper = static_cast<int>(row);
        double fy = row - upper;
        double t = std::max(0.0, std::abs(phi) - limit) / (90 - limit);
        double mix = t * t * (3 - 2 * t);
        int pole = phi < 0 ? 1 : 0;
        auto& prefix = sums[pole];
        double arc = 20 * (std::abs(phi) - limit) / std::cos(phi * radians);
        int radius = static_cast<int>(std::clamp(arc, 0.0, width / 2 - 1.0));
        for (int x = 0; x < width; ++x)
        {
            // OPAL runs 360°W to 0°W. Atlas runs 180°W to 180°E.
            int u = (x + width / 2) % width;
            int sourceIndex = 3 * (upper * width + u);
            for (int c = 0; c < 3; ++c)
            {
                double a = lut[source[sourceIndex + c]];
                double b = lut[source[sourceIndex + width * 3 + c]];
                double v = a + fy * (b - a);
                if (radius > 0)
                {
                    int center = u + width / 2;
                    v = (prefix[center + radius + 1][c] - prefix[center - radius][c])
                        / (2 * radius + 1);
                }
                map[3 * (y * width + x) + c] = encode(v + mix * (means[pole][c] - v));
            }
        }
    }
    auto result = VImage::new_from_memory(map.data(), map.size(), width, height, 3, VIPS_FORMAT_UCHAR);
    result.jpegsave(argv[2], VImage::option()->set("Q", 97)
        ->set("subsample_mode", VIPS_FOREIGN_SUBSAMPLE_OFF)->set("strip", true));
}
