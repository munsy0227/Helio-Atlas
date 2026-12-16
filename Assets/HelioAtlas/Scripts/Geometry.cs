// SPDX-License-Identifier: GPL-3.0-only

using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace HelioAtlas
{
    internal static class Geometry
    {
        public static Mesh Sphere(int rings)
        {
            int sides = rings * 2;
            Vector3[] p = new Vector3[(rings + 1) * (sides + 1)];
            Vector2[] uv = new Vector2[p.Length];
            for (int i = 0; i <= rings; i++)
            {
                float v = (float)i / rings;
                float lat = (v - .5f) * Mathf.PI;
                float y = Mathf.Sin(lat);
                float r = Mathf.Cos(lat);
                for (int j = 0; j <= sides; j++)
                {
                    float u = (float)j / sides;
                    float lon = (u - .5f) * 2 * Mathf.PI;
                    int k = i * (sides + 1) + j;
                    p[k] = new Vector3(r * Mathf.Cos(lon), y, r * Mathf.Sin(lon));
                    uv[k] = new Vector2(u, v);
                }
            }
            var mesh = new Mesh
            {
                name = "Globe " + rings,
                vertices = p,
                normals = p,
                uv = uv,
                triangles = Grid(sides, rings)
            };
            mesh.UploadMeshData(true);
            return mesh;
        }

        private static int[] Grid(int cols, int rows)
        {
            var triangles = new int[cols * rows * 6];
            int t = 0;
            for (int i = 0; i < rows; i++)
            {
                for (int j = 0; j < cols; j++)
                {
                    int a = i * (cols + 1) + j;
                    int b = a + cols + 1;
                    triangles[t++] = a;
                    triangles[t++] = b;
                    triangles[t++] = a + 1;
                    triangles[t++] = b;
                    triangles[t++] = b + 1;
                    triangles[t++] = a + 1;
                }
            }
            return triangles;
        }

        public static Mesh Ring()
        {
            const int sides = 512;
            var p = new Vector3[2 * (sides + 1)];
            for (int i = 0; i <= sides; i++)
            {
                float a = 2 * Mathf.PI * i / sides;
                var radial = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                p[i] = radial * 1.07f;
                p[i + sides + 1] = radial * 2.6f;
            }
            var mesh = new Mesh { name = "Ring", vertices = p, triangles = Grid(sides, 1) };
            mesh.UploadMeshData(true);
            return mesh;
        }

        public static Mesh Shape(string key)
        {
            GameObject shape = Resources.Load<GameObject>("Atlas/Shapes/" + key);
            if (shape == null)
            {
                throw new InvalidOperationException("Missing shape " + key);
            }
            return shape.GetComponentInChildren<MeshFilter>().sharedMesh;
        }

        public static MeshRenderer Instance(string name, Transform parent, Mesh mesh, Material material)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            return renderer;
        }

        public static Material Material(string shader)
        {
            return new Material(Resources.Load<Shader>("Atlas/Shaders/" + shader)) { name = shader };
        }
    }
}
