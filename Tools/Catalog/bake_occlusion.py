# SPDX-License-Identifier: GPL-3.0-only

"""Bake diffuse sky visibility with Blender. Verify with ordinary Python."""

import argparse
import math
from pathlib import Path
from struct import Struct
import sys

HERE = Path(__file__).resolve().parent
SHAPES = HERE.parents[1] / 'Assets/HelioAtlas/Resources/Atlas/Shapes'
BODIES = ('b15', 'b16', 'b31', 'b32')
SAMPLES = 96
COUNT = Struct('<I')
RECORD = Struct('<4f')
FLOAT = Struct('<f')


def read_obj(name):
    positions, normals, faces = [], [], []
    with (SHAPES / f'{name}.obj').open(encoding='ascii') as stream:
        for line in stream:
            key, *row = line.split()
            if key == 'v':
                positions.append(tuple(map(float, row)))
            elif key == 'vn':
                normals.append(tuple(map(float, row)))
            elif key == 'f':
                triangle = []
                for ref in row:
                    v, _, n = ref.split('/')
                    if v != n or not 1 <= int(v) <= len(positions):
                        raise ValueError(f'{name}: unexpected smooth vertex')
                    triangle.append(int(v) - 1)
                if len(triangle) != 3:
                    raise ValueError(f'{name}: not a triangle')
                faces.append(tuple(triangle))
    if not faces or len(normals) != len(positions):
        raise ValueError(f'{name}: missing geometry')
    return positions, normals, faces


def hemisphere():
    from mathutils import Vector

    # Equal solid-angle spiral. Weight each direction by the incident cosine.
    step = math.pi * (3 - math.sqrt(5))
    for i in range(SAMPLES):
        z = (i + .5) / SAMPLES
        r = math.sqrt(1 - z*z)
        yield Vector((r * math.cos(step*i), r * math.sin(step*i), z)), 2*i + 1


def bake(positions, normals, faces):
    from mathutils import Vector
    from mathutils.bvhtree import BVHTree

    cast = BVHTree.FromPolygons(positions, faces, all_triangles=True).ray_cast
    rays = list(hemisphere())
    total = sum(weight for _, weight in rays)
    up = Vector((0, 0, 1))
    output = bytearray(COUNT.pack(len(positions)))
    for point, unit in zip(positions, normals):
        normal = Vector(unit).normalized()
        # All meshes are unit-volume-radius. Offset avoids hitting the source.
        origin = Vector(point) + normal * .000025
        orient = up.rotation_difference(normal).to_matrix()
        visible = sum(weight for ray, weight in rays
                      if cast(origin, orient @ ray, 4.0)[2] is None)
        x, y, z = point
        output.extend(RECORD.pack(-x, y, z, visible / total))
    return output


def bucket(value):
    # Match Mathf.RoundToInt(localPosition * 10000f), including float rounding.
    return round(FLOAT.unpack(FLOAT.pack(value * 10000))[0])


def validate(name, points, data):
    if (len(data) != COUNT.size + len(points) * RECORD.size
            or COUNT.unpack_from(data)[0] != len(points)):
        raise ValueError(f'{name}: unexpected data length')
    keys = set()
    values = []
    rows = RECORD.iter_unpack(data[COUNT.size:])
    for (x, y, z), (a, b, c, visibility) in zip(points, rows):
        if not math.dist((-x, y, z), (a, b, c)) < 2e-7:
            raise ValueError(f'{name}: coordinate mismatch')
        key = (bucket(a), bucket(b), bucket(c))
        if key in keys or not 0 <= visibility <= 1:
            raise ValueError(f'{name}: ambiguous position or invalid AO')
        keys.add(key)
        values.append(visibility)
    values.sort()
    if values[0] == values[-1]:
        raise ValueError(f'{name}: constant sky visibility')
    print(f'{name} n={len(keys)} min={values[0]:.5f} '
          f'p1={values[len(values)//100]:.5f} '
          f'mean={sum(values)/len(values):.5f} max={values[-1]:.5f}',
          flush=True)


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument('--check', action='store_true')
    cli.add_argument('--mars-only', action='store_true')
    cli.add_argument('--output', type=Path, default=HERE / 'Occlusion')
    start = sys.argv.index('--') + 1 if '--' in sys.argv else 1
    args = cli.parse_args(sys.argv[start:])
    if not args.check:
        args.output.mkdir(parents=True, exist_ok=True)
    for name in (('b15', 'b16') if args.mars_only else BODIES):
        points, normals, triangles = read_obj(name)
        target = args.output / f'{name}.bin'
        data = (target.read_bytes() if args.check else
                bake(points, normals, triangles))
        validate(name, points, data)
        if not args.check:
            target.write_bytes(data)


if __name__ == '__main__':
    main()
