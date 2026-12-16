// SPDX-License-Identifier: GPL-3.0-only

// Produce a numeric radial lookup table from a Cassini color transect and
// the Voyager 2 PPS delta Scorpii occultation. Run in the reference directory.
#include <vips/vips8>

#include <algorithm>
#include <array>
#include <cmath>
#include <cstdio>
#include <cstdint>
#include <fstream>
#include <stdexcept>
#include <string>
#include <vector>

namespace
{
    using vips::VImage;
    using RGB = std::array<double, 3>;
    constexpr int width = 8192;
    constexpr int firstKm = 72000;
    constexpr int lastKm = 142500;
    constexpr double startKm = 69300;
    constexpr double endKm = 141000;
    constexpr double stepKm = (endKm - startKm) / width;

    // Corresponding landmarks in the two observations. Index zero denotes
    // the center of the leftmost Cassini pixel in scanline 720.
    constexpr struct Mark
    {
        double radius;
        double x;
    } marks[] =
    {
        {74490, 1112}, {77865, 1689}, {87508, 3302}, {88707, 3506},
        {90199, 3753}, {91975, 4040}, {117505, 8100.5}, {117805, 8134},
        {120041, 8479}, {122080, 8837}, {133417, 10558.5}, {133747, 10607},
        {136511, 11025}, {136773, 11064.5}, {140378, 11634}, {141000, 11730}
    };

    std::vector<RGB> measureColor()
    {
        auto image = VImage::new_from_file("PIA11142.tif");
        if (image.width() != 12126 || image.height() != 1439 ||
            image.bands() != 3 || image.format() != VIPS_FORMAT_UCHAR)
        {
            throw std::runtime_error("Expected full-resolution PIA11142 TIFF");
        }
        auto center = image.crop(0, 718, image.width(), 5);
        size_t bytes;
        auto samples = static_cast<uint8_t*>(center.write_to_memory(&bytes));
        std::vector<RGB> linear(image.width());
        for (int x = 0; x < image.width(); x++)
        {
            for (int c = 0; c < 3; c++)
            {
                std::array<uint8_t, 5> values;
                for (int y = 0; y < 5; y++)
                {
                    values[y] = samples[3 * (y * image.width() + x) + c];
                }
                std::sort(values.begin(), values.end());
                double s = values[2] / 255.0;
                linear[x][c] = s < .04045 ? s / 12.92 : std::pow((s + .055) / 1.055, 2.4);
            }
        }
        g_free(samples);
        return linear;
    }

    std::vector<double> measureOpacity()
    {
        std::vector<double> opacity;
        for (int part = 107; part <= 114; part++)
        {
            std::ifstream table("PS1P0" + std::to_string(part) + ".TAB");
            std::string line;
            while (std::getline(table, line))
            {
                double radius, tau;
                if (std::sscanf(line.c_str(), "%lf,%*f,%*f,%lf", &radius, &tau) != 2 ||
                    radius != firstKm + opacity.size() || !std::isfinite(tau))
                {
                    throw std::runtime_error("Unexpected PPS table data");
                }
                // 99 denotes complete opacity. Average before clipping the
                // measurements near zero to avoid adding a positive bias.
                opacity.push_back(tau == 99 ? 1 : -std::expm1(-tau));
            }
        }
        if (opacity.size() != lastKm - firstKm + 1)
        {
            throw std::runtime_error("Incomplete PPS table");
        }
        return opacity;
    }

    double pixelAt(double radius)
    {
        const auto* b = std::lower_bound(std::begin(marks) + 1, std::end(marks), radius,
            [](const Mark& m, double r)
            {
                return m.radius < r;
            });
        const auto& a = *(b - 1);
        return a.x + (radius - a.radius) / (b->radius - a.radius) * (b->x - a.x);
    }

    uint8_t quantize(double value)
    {
        return static_cast<uint8_t>(std::lround(std::clamp(value, 0.0, 1.0) * 255));
    }
}

int main(int, char** argv)
{
    if (VIPS_INIT(argv[0]))
    {
        return 1;
    }
    const auto color = measureColor();
    const auto opacity = measureOpacity();
    std::vector<uint8_t> profile(width * 4 * 4);
    for (int i = 0; i < width; i++)
    {
        double lo = startKm + i * stepKm;
        double hi = lo + stepKm;
        RGB rgb = {};
        double alpha = 0;
        for (int km = static_cast<int>(lo); km <= std::ceil(hi); km++)
        {
            // Low-SNR exterior of the A ring except the measured F ring.
            if (km < marks[0].radius || (km > 136790 && (km < 140320 || km > 140430)))
            {
                continue;
            }
            double overlap = std::min(hi, km + .5) - std::max(lo, km - .5);
            if (overlap <= 0)
            {
                continue;
            }
            double weight = overlap / stepKm;
            alpha += weight * opacity[km - firstKm];
            double x = pixelAt(km);
            int j = static_cast<int>(x);
            for (int c = 0; c < 3; c++)
            {
                rgb[c] += weight * (color[j][c] + (x - j) * (color[j + 1][c] - color[j][c]));
            }
        }
        for (int c = 0; c < 3; c++)
        {
            double s = rgb[c] < .0031308 ? 12.92 * rgb[c] : 1.055 * std::pow(rgb[c], 1.0 / 2.4) - .055;
            profile[4*i+c] = quantize(s);
        }
        profile[4*i+3] = quantize(alpha);
    }
    for (int row = 1; row < 4; row++)
    {
        std::copy_n(profile.begin(), 4 * width, profile.begin() + row * 4 * width);
    }
    auto alpha = [&](int km)
    {
        return profile[4 * int((km - startKm) / stepKm) + 3];
    };
    if (alpha(103000) < 200 || alpha(119900) > 10 || alpha(129000) < 75 ||
        alpha(133600) > 10 || alpha(136511) > 12 || alpha(140378) < 25)
    {
        throw std::runtime_error("Unexpected positions of Saturn ring features");
    }
    auto data = VImage::new_from_memory(profile.data(), profile.size(), width, 4, 4, VIPS_FORMAT_UCHAR);
    data.copy(VImage::option()->set("interpretation", VIPS_INTERPRETATION_sRGB))
        .pngsave("ring_cassini.png", VImage::option()->set("strip", true));
}
