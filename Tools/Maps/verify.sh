#!/usr/bin/env bash
# SPDX-License-Identifier: GPL-3.0-only

set -euo pipefail
cd "$(dirname "$0")/../../Assets/HelioAtlas/Resources/Atlas/Maps"
for file in b{0..32}.jpg stars.jpg clouds.jpg night.jpg normal.png ocean.png height1.png height4.png height14.png; do
    width=$(vipsheader -f width "$file")
    height=$(vipsheader -f height "$file")
    (( width == height * 2 ))
    if [[ $file == b5.jpg ]]; then
        (( width == 7200 ))
    else
        (( (width & (width - 1)) == 0 ))
    fi
    case "$file" in
        b3.jpg|night.jpg|clouds.jpg|ocean.png|normal.png) (( width == 8192 )) ;;
        height*.png) [[ $(vipsheader -f format "$file") == *VIPS_FORMAT_USHORT* ]] ;;
    esac
done

# Mid-ocean Pacific and Atlantic should be bright, Sahara and Asia dark.
for point in '796 2048 255' '3299 2048 255' '4551 1501 0' '6144 1206 0'; do
    read -r x y expected <<< "$point"
    value=$(vips getpoint ocean.png "$x" "$y")
    (( value == expected ))
done

# Samples from the B ring, Cassini Division, A ring and Encke Gap.
(( $(vipsheader -f width ring.png) == 8192 ))
(( $(vipsheader -f bands ring.png) == 4 ))
for sample in '100000 155 175' '120000 0 15' '126000 95 115' '133550 0 15'; do
    read -r km low high <<< "$sample"
    read -r red green blue value < <(vips getpoint ring.png "$(( (km - 69300) * 8192 / 71700 ))" 1)
    (( low <= value && value <= high ))
done
(( $(vipsheader -f width nightKorea.png) == 4096 ))
(( $(vipsheader -f height nightKorea.png) == 2560 ))
(( $(vipsheader -f bands nightKorea.png) == 1 ))
printf 'Verified 33 surfaces, 10 auxiliary textures, ocean and ring landmarks.\n'
