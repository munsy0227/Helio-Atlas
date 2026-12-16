// SPDX-License-Identifier: GPL-3.0-only

// Project planetocentric grids to game UVs, retaining positive-up metres.
#include <vips/vips8>

#include <filesystem>
#include <iostream>
#include <stdexcept>

using vips::VImage;
namespace fs = std::filesystem;

void bake(const VImage& raw, int sourceWidth, double metresPerCode, const fs::path& target)
{
    if (raw.width() != sourceWidth || raw.height() != sourceWidth / 2 ||
        raw.bands() != 1 || raw.format() != VIPS_FORMAT_SHORT)
    {
        throw std::runtime_error("Unexpected elevation grid");
    }
    if (raw.min() == -32768)
    {
        throw std::runtime_error("Grid includes a missing elevation sentinel");
    }
    const int width = 8192;
    // Both sources start at 0°E. Put that meridian at u=.5 after resampling.
    auto reduced = raw.resize(double(width) / sourceWidth,
        VImage::option()->set("kernel", VIPS_KERNEL_LANCZOS3));
    auto height = reduced.wrap(VImage::option()->set("x", width / 2)->set("y", 0));
    auto unorm = (height * metresPerCode + 32768.5).cast(VIPS_FORMAT_USHORT);
    unorm.pngsave(target.c_str(), VImage::option()->set("bitdepth", 16)->set("strip", true));
    auto decoded = VImage::new_from_file(target.c_str());
    if (decoded.width() != width || decoded.height() != width / 2 ||
        decoded.format() != VIPS_FORMAT_USHORT || decoded.bands() != 1)
    {
        throw std::runtime_error("Expected R16 PNG");
    }
    std::cout << target << "  " << decoded.min() - 32768 << " to "
              << decoded.max() - 32768 << " metres\n";
}

int main(int argc, char** argv)
{
    if (argc != 3 || VIPS_INIT(argv[0]))
    {
        std::cerr << "Usage: quantize input-directory output-directory\n";
        return 1;
    }
    vips_cache_set_max(0);
    fs::path input = argv[1];
    fs::path output = argv[2];
    fs::create_directories(output);
    auto img = input / "megt90n000fb.img";
    if (fs::file_size(img) != 11520 * 5760 * 2)
    {
        throw std::runtime_error("Unexpected MOLA file size");
    }
    auto mars = VImage::rawload(img.c_str(), 11520, 5760, 1,
        VImage::option()->set("format", VIPS_FORMAT_SHORT));
#if G_BYTE_ORDER == G_LITTLE_ENDIAN
    mars = mars.byteswap();
#endif
    bake(mars, 11520, 1, output / "height4.png");
    auto mercury = input / "Mercury_Messenger_USGS_DEM_Global_665m_v2.tif";
    // GeoTIFF metadata tag 42112 specifies SCALE=0.5, OFFSET=0.
    bake(VImage::new_from_file(mercury.c_str()), 23040, .5, output / "height1.png");
    vips_shutdown();
}
