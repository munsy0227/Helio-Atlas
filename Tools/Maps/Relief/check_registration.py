# SPDX-License-Identifier: GPL-3.0-only

"""Measure texture-to-terrain registration without modifying either input."""

import argparse
from pathlib import Path

import numpy as np
from PIL import Image


def samples(path, *, color):
    with Image.open(path) as image:
        assert image.size == (8192, 4096)
        if color:
            image.draft("L", image.size)
            return np.asarray(image)
        data = np.asarray(image)
        assert data.ndim == 2 and data.dtype == np.uint16
        return data


def quarter(field):
    return field.reshape(1024, 4, 2048, 4).mean(axis=(1, 3), dtype=np.float32)


def detail(field, window):
    # A local brightness gradient is insensitive to color tint and deep basins.
    residual = sum(
        field - np.roll(field, shift, axis)
        for axis in (0, 1)
        for shift in (-5, 5)
    )
    interior = residual[160:-160] if window is None else residual * window
    return interior / interior.std()


def correlation(light, height, window=None):
    slopes = np.gradient(height)
    # Do not assume the direction of light in a composited albedo map.
    x = np.fft.rfft2(detail(light, window))
    score = sum(
        np.fft.irfft2(x * np.fft.rfft2(detail(component, window)).conj()) ** 2
        for component in slopes
    )
    return np.sqrt(score) / score.size


def fine_offset(light, elevation):
    taper = np.hanning(512).astype(np.float32)
    window = np.outer(taper, taper)
    scores = []
    for y in range(512, 3584, 512):
        for x in range(0, 8192, 1024):
            region = np.s_[y:y + 512, x:x + 512]
            score = correlation(
                light[region].astype(np.float32),
                elevation[region].astype(np.float32),
                window,
            )
            scores.append(np.roll(score, (7, 7), axis=(0, 1))[:15, :15].copy())
    average = np.mean(scores, axis=0)
    y, x = np.unravel_index(average.argmax(), average.shape)
    return int(x) - 7, int(y) - 7


def verify_heights(planet, elevation):
    # Signed metre samples near the deepest basin and highest region in each
    # original grid, before DDS compression or runtime mip selection.
    checks = {
        1: [(57.04, 27.60, -5382), (350.54, -2.44, 4497)],
        4: [(62.20, -32.86, -8206), (226.92, 17.33, 21181)],
    }
    for lon, lat, expected in checks[planet]:
        x = int(((lon + 180) % 360) * 8192 / 360)
        y = int((90 - lat) * 4096 / 180)
        actual = int(elevation[y, x]) - 32768
        assert abs(actual - expected) < 60, (planet, lon, lat, actual)
    seam = np.abs(elevation[:, 0].astype(float) - elevation[:, -1]).mean()
    nearby = np.abs(elevation[:, 1].astype(float) - elevation[:, 0]).mean()
    assert seam < 1.5 * nearby


def verify(root, output):
    for planet in (1, 4):
        light = samples(root / f"b{planet}.jpg", color=True)
        elevation = samples(output / f"height{planet}.png", color=False)
        verify_heights(planet, elevation)
        low_light, low_height = quarter(light), quarter(elevation)
        result = correlation(low_light, low_height)
        flipped = [
            correlation(low_light, np.flip(low_height, axis)).max()
            for axis in (0, 1, (0, 1))
        ]
        offset = fine_offset(light, elevation)
        assert result[0, 0] > 5 * max(flipped)
        assert abs(offset[0]) <= 3 and abs(offset[1]) <= 1
        print(
            f"b{planet} color offset {offset} px at 8192 x 4096, "
            f"quarter-res peak {result.max():.5f}, zero {result[0, 0]:.5f}, "
            f"strongest reflected peak {max(flipped):.5f}"
        )


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("maps", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    verify(args.maps, args.output)
