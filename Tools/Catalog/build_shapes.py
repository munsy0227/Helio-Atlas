# SPDX-License-Identifier: GPL-3.0-only

"""Build OBJ shapes in Blender. See README.md for source data."""

import argparse
from hashlib import sha256
from math import pi
from pathlib import Path
import sys

import bmesh
import bpy
import numpy as np


SHAP5 = 'cg_spc_shap5_199k_cart.wrl'
SHAP5_HASH = 'c2add5869d4d1f3b0464c7a9bfc0866bbb6077edb9ea234ee54990fe50d1d650'
MARS_MOONS = ('b15', 'b16')


def measured_mesh(source):
    """Read the PDS 67P plate model in the Cheops frame."""
    path = source / SHAP5
    if sha256(path.read_bytes()).hexdigest() != SHAP5_HASH:
        raise ValueError(f'Unexpected source data: {path}')
    # PDS WRL encodes one zero-based triangle per line with a -1 sentinel.
    vertices, faces = path.read_text().split('coordIndex [', 1)
    start = vertices.index('\n', vertices.index('99729    199452'))
    vertices = vertices[start:vertices.index(']')]
    coordinates = np.fromstring(vertices, sep=' ')
    records = np.fromstring(
        faces[:faces.index(']')], sep=' ', dtype=np.int32
    ).reshape(-1, 4)
    if not np.all(records[:, 3] == -1):
        raise ValueError('Non-triangular PDS plate')
    # The 199k PDS plate set contains two zero-thickness spurs made
    # of opposing duplicate faces, plus one unused vertex.
    raw = records[:, :3]
    _, ids, counts = np.unique(np.sort(raw, axis=1), axis=0,
                               return_inverse=True, return_counts=True)
    plates = raw[counts[ids.ravel()] == 1]
    used, remap = np.unique(plates, return_inverse=True)
    triangles = remap.reshape(-1, 3).astype(np.int32)
    coordinates = coordinates.reshape(-1, 3)[used]
    return coordinates.reshape(-1, 3), triangles


def synthetic_mesh(name):
    """Sculpt approximate bodies from unit spheres in the body-fixed frame."""
    bm = bmesh.new()
    level = {'b12': 6, 'b15': 8, 'b16': 8, 'b31': 7, 'rock1': 3, 'rock2': 3}[name]
    bmesh.ops.create_icosphere(bm, subdivisions=level, radius=1.0)
    bm.verts.index_update()
    points = np.array([v.co[:] for v in bm.verts])
    faces = np.array([[v.index for v in f.verts] for f in bm.faces], np.int32)
    bm.free()
    if name in MARS_MOONS:
        from mars_moons import sculpt
        return sculpt(name, points), faces
    if name == 'b12':
        # Stellar occultation ellipsoid in the principal axis frame.
        return points * [1.161, .852, .513], faces

    rng = np.random.default_rng({'b31': 1986, 'rock1': 13, 'rock2': 701}[name])
    radius = np.ones(len(points))
    comet = name == 'b31'
    for octave in range(7 if comet else 3):
        freq = 3.3 * 2**octave
        amplitude = (.030 if comet else .057) * .50**octave
        for _ in range(5):
            axis = rng.normal(size=3)
            phase = points @ (axis / np.linalg.norm(axis)) * freq
            radius += amplitude * np.cos(phase + rng.uniform(-pi, pi))
    # Crater depressions with a rim on the unresolved illustrative bodies.
    for _ in range(43 if comet else 3):
        axis = rng.normal(size=3)
        scale = rng.uniform(.055, .29) if comet else rng.uniform(.25, .57)
        center = axis / np.linalg.norm(axis)
        r = np.linalg.norm(points - center, axis=1) / scale
        radius += scale * (.04 * np.exp(-65 * (r - 1)**2)
                           - .16 * np.exp(-2.8 * r**4))
    points *= radius[:, None]
    if comet:
        # Giotto/Vega approximate 15 × 8 × 8 km; rounded, notched larger end.
        x = points[:, 0]
        points[:, 1:] *= (1.11 - .22 * np.exp(-22 * (x - .19)**2)
                          - .12 * x)[:, None]
        points[:, 2] += .22 * (x**2 - .2)
        points[:, 1] += .11 * np.sin(4.2 * x)
        points *= [1.9, 1, .98]
    else:
        points *= [1.47, .82, .67] if name == 'rock1' else [.96, 1, .8]
    return points, faces


def relax_slivers(points, triangles):
    """Undo foldovers from edge collapses on the two radial sculpts only."""
    # Signed projected area relative to edge length also catches tiny slivers.
    ids = triangles.ravel()
    ends = np.roll(triangles, -1, axis=1).ravel()
    degree = np.bincount(ids)
    for _ in range(12):
        a, b, c = points[triangles.T]
        area = np.einsum('ij,ij->i', np.cross(b - a, c - a), a)
        length2 = ((a - b)**2 + (b - c)**2 + (c - a)**2).sum(axis=1)
        bad = np.unique(triangles[area <= .029 * length2])
        if not len(bad):
            return
        neighbours = np.stack([
            np.bincount(ids, weights=axis[ends]) / degree for axis in points.T
        ], axis=1)
        points[bad] += .55 * (neighbours[bad] - points[bad])
    raise ValueError('Could not repair a radial fold after decimation')


def reduced_surface(name, vertices, faces):
    """Blender's quadric simplifier preserves the measured concavities."""
    mesh = bpy.data.meshes.new(name)
    mesh.vertices.add(len(vertices))
    mesh.vertices.foreach_set('co', vertices.astype(np.float32).ravel())
    mesh.loops.add(faces.size)
    mesh.loops.foreach_set('vertex_index', faces.ravel())
    mesh.polygons.add(len(faces))
    loops = np.arange(0, faces.size, 3, np.int32)
    mesh.polygons.foreach_set('loop_start', loops)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    budget = {'b15': 44_000, 'b16': 36_000, 'b32': 48_000,
              'b31': 30_000, 'b12': 20_480, 'rock1': 144, 'rock2': 112}[name]
    if len(faces) > budget:
        modifier = obj.modifiers.new('Preserve silhouette', 'DECIMATE')
        modifier.ratio = budget / len(faces)
        modifier.use_collapse_triangulate = True
    evaluated = obj.evaluated_get(bpy.context.evaluated_depsgraph_get())
    surface = evaluated.to_mesh()
    positions = np.array([v.co[:] for v in surface.vertices])
    triangles = np.array([f.vertices[:] for f in surface.polygons], np.int32)
    if name in MARS_MOONS:
        relax_slivers(positions, triangles)
        surface.vertices.foreach_set('co', positions.astype(np.float32).ravel())
        surface.update()
    normals = np.array([v.normal[:] for v in surface.vertices])
    evaluated.to_mesh_clear()
    bpy.data.objects.remove(obj, do_unlink=True)
    bpy.data.meshes.remove(mesh)

    v0, v1, v2 = positions[triangles.T]
    six_volumes = np.einsum('ij,ij->i', v0, np.cross(v1, v2))
    volume = six_volumes.sum() / 6
    if volume <= 0 or len(triangles) > budget + 2:
        raise ValueError(f'{name} has wrong face orientation or complexity')
    if name != 'b32':
        positions -= (six_volumes @ (v0 + v1 + v2)) / (24 * volume)
    positions /= (volume * 3 / (4 * pi)) ** (1 / 3)
    return positions, normals, triangles


def write_obj(output, name, points, normals, faces):
    """Write one indexed mesh. Mirror OBJ X for Unity, keeping Y up."""
    longitude = .5 + np.arctan2(points[:, 1], points[:, 0]) / (2 * pi)
    latitude = .5 + np.arctan2(points[:, 2], np.linalg.norm(
        points[:, :2], axis=1)) / pi
    us = longitude[faces]
    # Unwrap each seam triangle into the smallest contiguous U interval.
    us = us - np.rint(us - us[:, :1])
    uv = np.stack((us, latitude[faces]), axis=-1)
    polar = np.max(np.abs(uv[:, :, 1] - .5), axis=1) > .4999999
    for row in np.flatnonzero((np.ptp(us, axis=1) > .5) | polar):
        closest = np.argmax(np.abs(uv[row, :, 1] - .5))
        left, right = (closest + 1) % 3, (closest + 2) % 3
        a, b = us[row, left], us[row, right]
        b -= round(b - a)
        uv[row, right, 0] = b
        uv[row, closest, 0] = (a + b) / 2
    uv, inverse = np.unique(uv.reshape(-1, 2), axis=0, return_inverse=True)
    texture = inverse.reshape(-1, 3) + 1
    target = output / f'{name}.obj'
    with target.open('w', encoding='ascii', newline='\n') as f:
        f.write(f'# Helio Atlas | {name} | See Tools/Catalog\no {name}\n')
        for key, vectors in [('v', points), ('vn', normals)]:
            for x, y, z in vectors:
                f.write(f'{key} {-x:.7f} {z:.7f} {y:.7f}\n')
        for u, v in uv:
            f.write(f'vt {u:.7f} {v:.7f}\n')
        f.write('s 1\n')
        for (i, j, k), (a, b, c) in zip(faces + 1, texture):
            f.write(f'f {i}/{a}/{i} {j}/{b}/{j} {k}/{c}/{k}\n')
    print(name, 'triangles', len(faces), 'max radius',
          round(np.linalg.norm(points, axis=1).max(), 5),
          'diameters XYZ', np.ptp(points, axis=0).round(4), flush=True)


def main():
    sys.path.insert(0, str(Path(__file__).resolve().parent))
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument('--mars-only', action='store_true')
    cli.add_argument('source', type=Path, nargs='?')
    cli.add_argument('output', type=Path)
    args = cli.parse_args(sys.argv[sys.argv.index('--') + 1:])
    if not args.mars_only and args.source is None:
        cli.error('Specify the 67P source directory or use --mars-only.')
    args.output.mkdir(parents=True, exist_ok=True)
    models = MARS_MOONS if args.mars_only else (
        'b12', 'b31', 'rock1', 'rock2', 'b32', *MARS_MOONS
    )
    for name in models:
        raw = measured_mesh(args.source) if name == 'b32' else synthetic_mesh(name)
        write_obj(args.output, name, *reduced_surface(name, *raw))


if __name__ == '__main__':
    main()
