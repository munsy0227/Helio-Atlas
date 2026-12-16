#!/usr/bin/env bash
# SPDX-License-Identifier: GPL-3.0-only

set -euo pipefail
tools="$(cd "$(dirname "$0")" && pwd)"
mkdir -p "${1:?usage: rebuild.sh /path/to/working-directory}"
cd "$1"
name=BlackMarble_2016_D1_geo_gray.tif
if [[ ! -f $name ]]; then
    curl --fail --show-error --location --proto '=https' --proto-redir '=https' \
        --retry 2 --output "$name.part" \
        "https://assets.science.nasa.gov/content/dam/science/esd/eo/images/imagerecords/144000/144897/$name"
    mv "$name.part" "$name"
fi
printf '%s  %s\n' '719db9af7dc1ecdea4081445beb43408f8a6e0c5fa229c2d1b3950d132686a86' "$name" | sha256sum --check
c++ -std=c++17 -O3 "$tools/bake.cpp" -o bake $(pkg-config --cflags --libs vips-cpp)
./bake "$name" nightKorea.png
vips resize nightKorea.png preview.png 0.25
vips crop nightKorea.png preview_strait.png 1100 1180 750 540
sha256sum nightKorea.png
