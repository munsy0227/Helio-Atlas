#!/usr/bin/env bash
# SPDX-License-Identifier: GPL-3.0-only

# Convert source geodata into Unity texture data. Run with a scratch directory
# holding solar/ and sources/ (see Credits.md). Requires libvips CLI.
set -euo pipefail
scratch="${1:?usage: pack_major.sh /path/to/map-sources}"
output="$(cd "$(dirname "$0")/../../Assets/HelioAtlas/Resources/Atlas/Maps" && pwd)"
cd "$scratch"
mkdir -p packed

for entry in b0:8k_sun b1:8k_mercury b2:4k_venus_atmosphere b3:8k_earth_daymap \
    b4:8k_mars b6:8k_saturn b7:2k_uranus b8:2k_neptune \
    b11:2k_eris_fictional b12:2k_haumea_fictional b13:2k_makemake_fictional \
    night:8k_earth_nightmap clouds:8k_earth_clouds stars:8k_stars_milky_way
do
    cp "solar/${entry#*:}.jpg" "packed/${entry%:*}.jpg"
done

vips extract_band solar/8k_earth_specular_map.tif packed/ocean.png 0
vips copy solar/8k_earth_normal_map.tif packed/normal.png
vips copy sources/moon.tif 'packed/b14.jpg[Q=96,strip,optimize-coding,subsample-mode=off]'

# LOLA unsigned samples use half-metres with a 10 km height bias.
# Recenter the signed signal at 32768 so the shader can scale around .5.
vips linear sources/ldem.tif centered.v 1 12768
vips resize centered.v downsampled.v 0.7111111111111111
vips cast downsampled.v packed/height14.png ushort

for file in packed/*; do
    case "${file##*/}" in
        b5.jpg|ring.png|height1.png|height4.png) continue ;;
    esac
    if ! cmp -s "$file" "$output/${file##*/}"; then
        cp "$file" "$output/"
    fi
done
