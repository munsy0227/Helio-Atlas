// SPDX-License-Identifier: GPL-3.0-only

using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace HelioAtlas
{
    internal static class StarField
    {
        public static void Create(Transform parent)
        {
            using var stream = File.OpenRead(Path.Combine(Application.streamingAssetsPath, "Stars", "HYG.bin"));
            if (stream.Length % 20 != 0 || stream.Length / 20 != 25791)
            {
                throw new InvalidDataException("Invalid HYG data");
            }
            using var reader = new BinaryReader(stream);
            int count = (int)(stream.Length / 20);
            var directions = new Vector3[count * 4];
            var coords = new Vector2[count * 4];
            var colors = new Color[count * 4];
            var triangles = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                Vector3 p = new Vector3(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
                float mag = reader.ReadSingle();
                float bv = reader.ReadSingle();
                Color shade = bv < .6f ? Color.Lerp(new Color(.48f,.66f,1),Color.white,(bv + .36f) / .96f)
                    : Color.Lerp(Color.white,new Color(1,.45f,.19f), (bv - .6f) / 1.25f);
                Color color = shade * Mathf.Min(3.5f,.28f * Mathf.Pow(1.64f, 6 - mag));
                color.a = Mathf.Clamp(2.39f - .14f * mag, 1.36f, 3.25f);
                int t = i * 6;
                int k = i * 4;
                for (int j = 0; j < 4; j++)
                {
                    directions[k + j] = p;
                    coords[k + j] = new Vector2((j & 1) == 0 ? -1 : 1, j < 2 ? -1 : 1);
                    colors[k + j] = color;
                }
                triangles[t] = k;
                triangles[t + 1] = k + 1;
                triangles[t + 2] = k + 2;
                triangles[t + 3] = k + 2;
                triangles[t + 4] = k + 1;
                triangles[t + 5] = k + 3;
            }
            var mesh = new Mesh
            {
                name = "HYG",
                indexFormat = IndexFormat.UInt32,
                vertices = directions,
                uv = coords,
                colors = colors,
                triangles = triangles
            };
            mesh.UploadMeshData(true);
            Geometry.Instance("Star field", parent, mesh, Geometry.Material("Stars"));
        }
    }
}
