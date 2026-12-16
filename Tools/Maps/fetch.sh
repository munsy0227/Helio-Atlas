#!/usr/bin/env bash
# SPDX-License-Identifier: GPL-3.0-only

# Download only the original rasters listed in sources.tsv.
set -euo pipefail
registry="$(cd "$(dirname "$0")" && pwd)/sources.tsv"
mkdir -p "${1:?usage: fetch.sh /path/to/map-sources}"
cd "$1"
mkdir -p solar sources
{
    read -r header
    while IFS=$'\t' read -r path digest url; do
        [[ $path =~ ^(sources|solar)/[A-Za-z0-9_-]+\.(jpg|tif|png)$ ]]
        [[ $digest =~ ^[a-f0-9]{64}$ && $url == https://* ]]
        if [[ -f $path ]]; then
            printf '%s  %s\n' "$digest" "$path" | sha256sum --check
        else
            curl --fail --show-error --location --proto '=https' --proto-redir '=https' \
                 --retry 2 --output "$path.part" "$url"
            printf '%s  %s\n' "$digest" "$path.part" | sha256sum --check
            mv "$path.part" "$path"
        fi
    done
} < "$registry"
