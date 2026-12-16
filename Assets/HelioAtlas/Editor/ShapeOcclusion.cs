// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HelioAtlas.Editor
{
    // Blender exports ambient visibility before Unity splits the vertices at UV seams.
    internal sealed class ShapeOcclusion : AssetPostprocessor
    {
        private const string Root = "Assets/HelioAtlas/Resources/Atlas/Shapes/";
        public static readonly string[] Shapes = { "b15", "b16", "b31", "b32" };

        private static Vector3Int Key(Vector3 p) => Vector3Int.RoundToInt(p * 10000);

        private static float Lookup(Dictionary<Vector3Int, (Vector3 p, float ao)> values, Vector3 p)
        {
            Vector3Int key = Key(p);
            if (values.TryGetValue(key, out var v) && (v.p - p).sqrMagnitude < 1e-9f)
            {
                return v.ao;
            }
            for (int i = -1; i <= 1; i++)
            {
                for (int j = -1; j <= 1; j++)
                {
                    for (int k = -1; k <= 1; k++)
                    {
                        if (values.TryGetValue(key + new Vector3Int(i,j,k), out v) && (v.p - p).sqrMagnitude < 1e-9f)
                        {
                            return v.ao;
                        }
                    }
                }
            }
            throw new InvalidDataException("Mesh does not match baked visibility at " + p.ToString("F6"));
        }

        private void OnPostprocessModel(GameObject root)
        {
            if (!assetPath.StartsWith(Root, StringComparison.Ordinal))
            {
                return;
            }
            string name = Path.GetFileNameWithoutExtension(assetPath);
            if (Array.IndexOf(Shapes, name) < 0)
            {
                return;
            }
            string path = "Tools/Catalog/Occlusion/" + name + ".bin";
            using var reader = new BinaryReader(File.OpenRead(path));
            int count = reader.ReadInt32();
            if (count < 1 || count > 1000000 || 4 + count * 16 != reader.BaseStream.Length)
            {
                throw new InvalidDataException(path);
            }
            var values = new Dictionary<Vector3Int, (Vector3, float)>(count);
            for (int i = 0; i < count; i++)
            {
                var p = new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                float ao = reader.ReadSingle();
                if (!(ao >= 0 && ao <= 1))
                {
                    throw new InvalidDataException(path);
                }
                values.Add(Key(p), (p, ao));
            }
            var mesh = root.GetComponentInChildren<MeshFilter>().sharedMesh;
            var points = mesh.vertices;
            var colors = new Color32[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                byte visibility = (byte)Mathf.RoundToInt(255 * Lookup(values,points[i]));
                colors[i] = new Color32(visibility,visibility,visibility,255);
            }
            mesh.colors32 = colors;
        }
    }
}
