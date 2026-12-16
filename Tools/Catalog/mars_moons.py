# SPDX-License-Identifier: GPL-3.0-only

"""Sculpt two original Martian moons from an icosphere, in kilometres.

Only axes, a few named landmark locations and diameters are measurements.
Relief, small craters, ridges, slopes and grooves are illustrative.
See the adjacent README for the reference frame and observation sources.
"""

from math import pi

import numpy as np

# NAIF generic PCK 00011, BODY401_RADII and BODY402_RADII.
AXES = {'b15': (13.0, 11.4, 9.1), 'b16': (7.8, 6.0, 5.1)}

# West longitude, latitude, diameter (km), artist-selected depth (km).
# Positions are approximate map locations in the game's radial UV projection.
LANDMARKS = {
    'b15': (
        (49, 1, 9, 2.10),          # Stickney
        (54, -11, 2, .39),         # Limtoc, within Stickney
        (92, 36.5, 4.2, .64),      # Drunlo
        (91, 60, 3.4, .54),        # Clustril
        (210, -80, 5.4, .68),      # Hall
    ),
    'b16': (
        (3.5, 22, 1.90, .21),      # Voltaire
        (358.2, 12.5, 1.00, .10),  # Swift
    ),
}

# Additional bowls placed by eye on the existing Viking mosaics. No DEM.
BOWLS = {
    'b15': (
        (39, 46, 3.4, .51), (53, 42, 2.1, .32), (150, -9, 2, .31),
        (295, -7, 1.9, .32), (114, -56, 2.7, .38), (310, -43, 1.8, .25),
        (359, -5, 1.5, .23), (222, -1, 2.5, .28), (316, 52, 2.1, .29),
        (349, 60, 2.4, .36), (260, -50, 2.2, .22), (198, 49, 2.7, .38),
        (64, 18, .84, .11), (101, -10, .91, .13), (19, 23, 1.2, .16),
        (277, 28, 1.4, .23), (11, -41, 1.5, .19), (151, 31, 1.2, .23),
    ),
    'b16': (
        (24, -19, 1.34, .14), (73, 40, 1.64, .22), (51, -40, 1.38, .15),
        (270, 50, 1.43, .14), (59, -26, .92, .12), (19, 0, 1.16, .13),
        (83, 62, 1.30, .16), (132, 4, 1.18, .15), (59, -62, .95, .11),
        (341, -14, .83, .07), (286, 0, 1.20, .09), (33, 17, .77, .10),
    ),
}


def direction(west, latitude):
    lon, lat = np.deg2rad([-west, latitude])
    return np.array([np.cos(lat) * np.cos(lon), np.cos(lat) * np.sin(lon),
                     np.sin(lat)])


def flanks(name, rays):
    """Broad asymmetric shoulders and worn planes before impact sculpting."""
    x, y, z = rays.T
    if name == 'b15':
        # A sloping upper shoulder and broader trailing hemisphere.
        return (.60 * x * y - .53 * y * z + .73 * x * (y*y - z*z)
                + .42 * np.sin(3*x + 1.6*z) * np.sin(3*y - .4)
                - .60 * np.exp(-6 * (z + .62*x - .9)**2) * y*y
                + .29 * np.cos(4*y - 2*x) * np.cos(3*z + x))
    # Rounded polygonal outline with a broad saddle across the south.
    return (.50 * x * z + .40 * y * (z*z - x*x)
            + .36 * np.sin(3*y - x + .5) * np.cos(2*x + 2*z)
            - .80 * np.exp(-5 * (x + .28*y)**2 - 3.5 * (z + .9)**2)
            + .19 * np.cos(4*x + y) * np.sin(3*z + 1.3))


def grooves(rays):
    """Two discontinuous groups of narrow, sinuous troughs on Phobos."""
    x, y, z = rays.T
    warp = .012 * np.sin(8*y + 5*x) + .006 * np.sin(20*z - 7*y)
    channels = np.zeros(len(x))
    for v, weight, tracks in (
        (z + .22*y - .13*x, np.clip(1.4*x + .38, 0, 1),
         (-.60, -.386, -.31, -.24, -.175, .04, .19, .28, .33, .37, .5)),
        (.87*y + .37*x + .08*z, np.clip(.65 - 1.6*x, 0, 1),
         (-.73, -.68, -.62, -.30, -.23, .11, .17, .22, .32, .45)),
    ):
        for i, offset in enumerate(tracks):
            width = .012 + .003 * (i % 4)
            active = np.clip(.72 + .45 * np.sin(3*x + 6*y + i), 0, 1)
            distance = (v + warp - offset) / width
            channels -= .061 * weight * active * np.exp(-distance**2)
    return channels


def sculpt(name, rays):
    axes = np.array(AXES[name])
    phobos = name == 'b15'
    power = 2.19 if phobos else 2.28
    rays = rays / np.linalg.norm(rays, axis=1, keepdims=True)
    radius = np.sum(np.abs(rays / axes)**power, axis=1)**(-1 / power)
    radius += flanks(name, rays)

    # Deterministic multi-scale relief on the sphere, continuous at U=0.
    rng = np.random.default_rng(401 if phobos else 402)
    for octave in range(6):
        amplitude = (.093 if phobos else .043) * .56**octave
        for _ in range(5):
            wave = rng.normal(size=3)
            wave *= (7.5 * 1.93**octave) / np.linalg.norm(wave)
            radius += amplitude * np.sin(rays @ wave + rng.uniform(0, 2*pi))

    x, y, z = rays.T
    roughness = .039 * np.sin(13*x + 9*z) * np.cos(17*y - 3*x)
    roughness += .017 * np.cos(31*z + 7*y)
    if phobos:
        radius += grooves(rays)
    for west, lat, diameter, depth in BOWLS[name] + LANDMARKS[name]:
        pole = direction(west, lat)
        scale = 1 / np.linalg.norm(pole / axes)
        chord = np.sqrt(np.maximum(0, 2 - 2 * (rays @ pole)))
        r = chord * (1 + roughness) * (2 * scale / diameter)
        # Ejecta aprons taper continuously into the surrounding terrain.
        wall = np.maximum(0, 1 - r**2.6)**1.62
        rim = np.exp(-((r - 1.02) / (.158 if phobos else .23))**2)
        radius += depth * ((.18 if phobos else .11) * rim - wall)

    return rays * radius[:, None]
