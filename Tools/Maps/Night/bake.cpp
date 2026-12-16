// SPDX-License-Identifier: GPL-3.0-only

// Extract NASA's 2016 Black Marble D1 500 m grayscale VIIRS layer.
#include <vips/vips8>

#include <cmath>
#include <iostream>
#include <stdexcept>

using vips::VImage;

int main(int argc, char** argv)
{
    if (argc != 3 || VIPS_INIT(argv[0]))
    {
        std::cerr << "Usage: bake BlackMarble_2016_D1_geo_gray.tif nightKorea.png\n";
        return 1;
    }
    auto tile = VImage::new_from_file(argv[1]);
    if (tile.width() != 21600 || tile.height() != 21600 || tile.bands() != 3)
    {
        throw std::runtime_error("Expected Black Marble grayscale tile D1");
    }

    // D1 starts at 90E, 90N. Longitude goes east; source rows run south.
    const int ppd = 240;
    auto image = tile.crop((115 - 90) * ppd, (90 - 49) * ppd, 40 * ppd, 25 * ppd);
    // The display-stretched source is not calibrated radiance. Retain a low
    // linear shoulder so dimmer towns remain visible after area reduction.
    auto x = (image.extract_band(0).cast(VIPS_FORMAT_FLOAT) - 1) / 254;
    x = (x > 0).ifthenelse(x, 0);
    auto intensity = x * (.20 + .80 * x);
    auto regional = intensity.resize(4096. / 9600,
        VImage::option()->set("kernel", VIPS_KERNEL_LINEAR));
    auto mask = (regional * 255 + .5).cast(VIPS_FORMAT_UCHAR);
    mask.pngsave(argv[2], VImage::option()->set("strip", true));

    auto decoded = VImage::new_from_file(argv[2]);
    if (decoded.width() != 4096 || decoded.height() != 2560 || decoded.bands() != 1 ||
        decoded.format() != VIPS_FORMAT_UCHAR)
    {
        throw std::runtime_error("Expected 4096x2560 R8");
    }
    auto regionMean = [&decoded](double lon, double lat)
    {
        int i = std::round((lon - 115) * 4096 / 40);
        int j = std::round((49 - lat) * 2560 / 25);
        return decoded.crop(i - 10, j - 10, 20, 20).avg() / 255;
    };
    if (regionMean(126.978, 37.566) < .5 || regionMean(139.69, 35.68) < .5 ||
        regionMean(129.074, 35.178) < .2 || regionMean(132, 39) > .001)
    {
        throw std::runtime_error("Check source, orientation and georeferencing");
    }
    std::cout << "R8 mean " << decoded.avg() / 255 << ", std "
              << decoded.deviate() / 255 << ", max " << decoded.max() / 255 << '\n';
}
