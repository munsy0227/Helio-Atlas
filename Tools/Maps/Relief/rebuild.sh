#!/usr/bin/env bash
# SPDX-License-Identifier: GPL-3.0-only

# Output stays in the supplied directory so an existing Unity asset isn't replaced.
set -euo pipefail
tools="$(cd "$(dirname "$0")" && pwd)"
maps="$tools/../../../Assets/HelioAtlas/Resources/Atlas/Maps"
mkdir -p "${1:?usage: rebuild.sh /path/to/working-directory}"
cd "$1"

fetch_grid()
{
    local url="$1" hash="$2" file="${1##*/}"
    if [[ ! -f "$file" ]]; then
        curl --fail --show-error --location --proto '=https' --proto-redir '=https' \
            --retry 2 --output "$file.part" "$url"
        printf '%s  %s\n' "$hash" "$file.part" | sha256sum --check
        mv "$file.part" "$file"
    fi
    printf '%s  %s\n' "$hash" "$file" | sha256sum --check
}

fetch_grid 'https://pds-geosciences.wustl.edu/mgs/urn-nasa-pds-mgs_mola_topography_derived/meg032/megt90n000fb.img' \
    09ae1c0956afcdc869bd82c55993849f67c16ef0efe73f38cb1ea204c186ad8b
fetch_grid 'https://planetarymaps.usgs.gov/mosaic/Mercury_Messenger_USGS_DEM_Global_665m_v2.tif' \
    defce776241dcaf44cb0f081ee508c17dbea28aa5a22880bf7a5e8c25f96cbea

c++ -std=c++17 -O3 "$tools/quantize.cpp" -o quantize $(pkg-config --cflags --libs vips-cpp)
./quantize . baked
python3 "$tools/check_registration.py" "$maps" baked
