# SPDX-License-Identifier: GPL-3.0-only

"""Check the exported OBJ files using only the Python standard library."""

import argparse
from collections import Counter
import math
from pathlib import Path

BOUNDS = {
    'b12': 1.46, 'b15': 1.30, 'b16': 1.30, 'b31': 1.68, 'b32': 1.61,
    'rock1': 1.85, 'rock2': 1.23,
}


def dot(a, b):
    return a[0]*b[0] + a[1]*b[1] + a[2]*b[2]


def check_moon(name, vertices, normals, count):
    """Check the final OBJ, independently of the Blender generator."""
    if name == 'b15':
        radius, spans, limit = 11.08, (26, 18.2, 22.8), 44_000
        bowls = ((49, 1, 9, 1.25), (54, -11, 2, .10))
    else:
        radius, spans, limit = 6.2, (15.6, 10.2, 12), 36_000
        bowls = ((3.5, 22, 1.9, .09), (358.2, 12.5, 1, .025))
    assert count <= limit
    for axis, span in zip(zip(*vertices), spans):
        assert math.isclose((max(axis) - min(axis)) * radius, span,
                            rel_tol=.06)
    assert all(dot(p, n) > 0 for p, n in zip(vertices, normals))
    # Check the floor is below the rim at independently known map locations.
    # OBJ is Y-up with the prime meridian on -X and west toward -Z.
    for west, latitude, diameter, minimum in bowls:
        w, lat = map(math.radians, (west, latitude))
        target = (-math.cos(w)*math.cos(lat), math.sin(lat),
                  -math.sin(w)*math.cos(lat))
        floor, rim = [], []
        for point in vertices:
            size = math.hypot(*point)
            distance = math.sqrt(max(0, 2 - 2 * dot(
                point, target) / size)) * (2 * radius / diameter)
            if distance < .25:
                floor.append(size)
            elif .85 < distance < 1.15:
                rim.append(size)
        assert floor and rim, (name, west, latitude)
        depth = (sum(rim)/len(rim) - sum(floor)/len(floor)) * radius
        assert depth > minimum, (name, west, latitude, depth)


def check(path, bound):
    vertices, normals, uv = [], [], []
    edges = Counter()
    volume = 0.
    misaligned = 0
    count = 0
    for line in path.read_text(encoding='ascii').splitlines():
        kind, *data = line.split()
        if kind in ('v', 'vt', 'vn'):
            {'v': vertices, 'vt': uv, 'vn': normals}[kind].append(
                tuple(map(float, data)))
        elif kind == 'f':
            count += 1
            corners = [tuple(int(n) - 1 for n in s.split('/')) for s in data]
            assert len(corners) == 3
            a, b, c = [row[0] for row in corners]
            edges.update(((a, b), (b, c), (c, a)))
            x0, y0, z0 = vertices[a]
            x1, y1, z1 = vertices[b]
            x2, y2, z2 = vertices[c]
            signed = (x0 * (y1*z2 - z1*y2) + y0 * (z1*x2 - x1*z2)
                      + z0 * (x1*y2 - y1*x2))
            if path.stem in ('b15', 'b16'):
                assert signed > 0, (path.name, 'folded face', count)
            volume += signed / 6
            face_u = []
            for v, t, n in corners:
                assert n == v and 0 <= v < len(vertices) and 0 <= t < len(uv)
                x, y, z = vertices[v]
                u, lat = uv[t]
                face_u.append(u)
                target = math.atan2(y, math.hypot(x, z)) / math.pi + .5
                assert abs(target - lat) < 1e-5
                # Unity mirrors OBJ X. Poles have no azimuth.
                expected = .5 + math.atan2(z, -x) / math.tau
                delta = math.remainder(u - expected, 1)
                if abs(delta) > 1e-4 and math.hypot(x, z) > 1e-6:
                    # A pole within a face needs a special UV.
                    cross = (x0*z1 - z0*x1, x1*z2 - z1*x2, x2*z0 - z2*x0)
                    assert min(cross) >= 0 or max(cross) <= 0
                    misaligned += 1
            assert max(face_u) - min(face_u) <= .500001
    assert len(vertices) == len(normals)
    assert all(abs(1 - math.hypot(*n)) < 1e-5 for n in normals)
    assert all(n == 1 and edges[j, i] == 1 for (i, j), n in edges.items())
    assert len(vertices) - len(edges) // 2 + count == 2
    assert misaligned <= 2
    assert abs(volume - 4 * math.pi / 3) < 1e-5
    radius = max(math.hypot(*v) for v in vertices)
    if path.stem in ('b15', 'b16'):
        check_moon(path.stem, vertices, normals, count)
        assert radius < bound, 'outside the camera framing limit'
    else:
        assert bound - .02 < radius < bound
    print(f'{path.name}: {count} triangles, max radius {radius:.6f}')


if __name__ == '__main__':
    root = Path(__file__).resolve().parents[2]
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument('--mars-only', action='store_true')
    cli.add_argument('folder', type=Path, nargs='?',
                     default=root / 'Assets/HelioAtlas/Resources/Atlas/Shapes')
    args = cli.parse_args()
    for model in (('b15', 'b16') if args.mars_only else BOUNDS):
        check(args.folder / f'{model}.obj', BOUNDS[model])
