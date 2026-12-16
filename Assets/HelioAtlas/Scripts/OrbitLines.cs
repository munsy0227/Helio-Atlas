// SPDX-License-Identifier: GPL-3.0-only

using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace HelioAtlas
{
    internal sealed class OrbitLines
    {
        private const int Steps = 384;
        private readonly Sky sky;
        private readonly OrbitView view;
        private readonly Mesh[] orbits = new Mesh[Catalog.All.Length];
        private readonly double[] sampled = new double[Catalog.All.Length];
        private readonly float[] emphasis = new float[Catalog.All.Length];
        private readonly Material line = Geometry.Material("Path");
        private readonly Material dust = Geometry.Material("Dust");
        private readonly Material rocks = Resources.Load<Material>("Atlas/Belt");
        private readonly MaterialPropertyBlock props = new MaterialPropertyBlock();
        private readonly Mesh field;
        private readonly Mesh[] shapes = { Geometry.Shape("rock1"), Geometry.Shape("rock2") };
        private readonly Matrix4x4[] pebbles = new Matrix4x4[280];
        private readonly Vector3[] positions = new Vector3[Steps * 2];
        private readonly Vector3[] compressed = new Vector3[Steps * 2];
        private readonly Vector3[] tangent = new Vector3[Steps * 2];
        private readonly Vector3[] tangentChart = new Vector3[Steps * 2];
        private readonly Vector2[] side = new Vector2[Steps * 2];
        private readonly int[] indices = new int[Steps * 6];

        public bool Enabled = true;

        public OrbitLines(Sky sky, OrbitView view)
        {
            this.sky = sky;
            this.view = view;
            for (int i = 0; i < Steps; i++)
            {
                int a = 2 * i;
                int b = (2 * i + 2) % (Steps * 2);
                side[a] = Vector2.left;
                side[a + 1] = Vector2.right;
                int j = i * 6;
                indices[j] = a;
                indices[j + 1] = a + 1;
                indices[j + 2] = b;
                indices[j + 3] = b;
                indices[j + 4] = a + 1;
                indices[j + 5] = b + 1;
            }
            field = Belts();

        }

        // A reproducible particle population, separate from the measured ephemeris.
        private Mesh Belts()
        {
            var random = new System.Random(379751);
            float Next() => (float)random.NextDouble();
            const int count = 14600;
            var p = new Vector3[count * 4];
            var uv = new Vector2[p.Length];
            var colors = new Color32[p.Length];
            var tris = new int[count * 6];
            for (int i = 0; i < count; i++)
            {
                bool inner = (i & 1) == 0;
                float angle = Next() * Mathf.PI * 2;
                float radial = inner ? 2.06f + 1.23f * Next() : 30.5f + 18.8f * Next();
                float h = (Next() + Next() + Next() - 1.5f) * (inner ? .112f : .172f);
                float alpha = Next();
                var data = new Vector3(angle, radial, h);
                Color c = inner ? new Color(.084f, .07f, .042f, alpha * alpha)
                    : new Color(.027f, .046f, .072f, alpha * alpha);
                for (int j = 0; j < 4; j++)
                {
                    int v = i * 4 + j;
                    p[v] = data;
                    uv[v] = new Vector2((j & 1) == 0 ? -1 : 1, j < 2 ? -1 : 1);
                    colors[v] = c;
                }
                int k = i * 6;
                int n = i * 4;
                tris[k] = n;
                tris[k + 1] = n + 1;
                tris[k + 2] = n + 2;
                tris[k + 3] = n + 2;
                tris[k + 4] = n + 1;
                tris[k + 5] = n + 3;
                if (i < pebbles.Length)
                {
                    var center = new Vector3(Mathf.Cos(angle), h, Mathf.Sin(angle)) * radial;
                    var rotation = Quaternion.Euler(360 * Next(), 360 * Next(), 360 * Next());
                    pebbles[i] = Matrix4x4.TRS(center, rotation, Vector3.one * (.008f + Next() * .012f));
                }
            }
            return new Mesh { name = "Belts", vertices = p, uv = uv, colors32 = colors, triangles = tris };
        }

        private DVec Relative(Body body, double t)
        {
            return sky.Data.Position(body.Id, t) - sky.Data.Position(body.Parent, t);
        }

        // The line is a local orbital ellipse. Position markers always use the full ephemeris.
        private void Sample(Body body)
        {
            int id = body.Id;
            double day = sky.Time.Day;
            if (orbits[id] && Math.Abs(sampled[id] - day) < Math.Min(35, body.Period * .08))
            {
                return;
            }
            sampled[id] = day;
            var radial = Relative(body, day);
            double r = radial.Length;
            var u = radial * (1 / r);
            double dt = Math.Min(.02, body.Period * .0001);
            var v = Relative(body, Math.Min(Ephemeris.DayCount, day + dt)) - Relative(body, Math.Max(0, day - dt));
            double vr = v.x * u.x + v.y * u.y + v.z * u.z;
            var lateral = v - u * vr;
            double vt = lateral.Length;
            var w = lateral * (1 / vt);
            double p = (2 - r / body.SemiMajor) / (1 + vr * vr / (vt * vt));
            double es = p * vr / vt;
            double ec = p - 1;
            bool satellite = body.Parent > 0;
            double scale = satellite ? sky.MoonScale(body) : 0;
            for (int i = 0; i < Steps; i++)
            {
                // Sample in eccentric anomaly to avoid chord errors at distant aphelia.
                double e = Math.Min(.998, Math.Sqrt(ec * ec + es * es));
                double angle = Math.Atan2(es, ec);
                double anomaly = 2 * Math.PI * i / Steps;
                double f = Math.Atan2(Math.Sqrt(1 - e * e) * Math.Sin(anomaly), Math.Cos(anomaly) - e) - angle;
                double cos = Math.Cos(f);
                double sin = Math.Sin(f);
                var pt = (u * cos + w * sin) * (r * p / Math.Max(.0001, 1 + ec * cos - es * sin));
                var mapped = satellite ? pt * scale : Sky.Compress(pt);
                positions[i * 2] = positions[i * 2 + 1] = Sky.World(pt * (1 / Sky.AU));
                compressed[i * 2] = compressed[i * 2 + 1] = Sky.World(mapped * (1 / Sky.AU));
            }
            for (int i = 0; i < Steps * 2; i += 2)
            {
                int prev = (i - 2 + positions.Length) % positions.Length;
                int next = (i + 2) % positions.Length;
                tangent[i] = tangent[i + 1] = positions[next] - positions[prev];
                tangentChart[i] = tangentChart[i + 1] = compressed[next] - compressed[prev];
            }
            bool first = !orbits[id];
            if (first)
            {
                orbits[id] = new Mesh { name = body.Name + " orbit" };
            }
            Mesh m = orbits[id];
            m.vertices = positions;
            m.normals = compressed;
            m.SetUVs(1, tangent);
            m.SetUVs(2, tangentChart);
            if (first)
            {
                m.uv = side;
                m.triangles = indices;
            }
        }

        private RenderParams DrawSettings(Material material)
        {
            return new RenderParams(material)
            {
                worldBounds = new Bounds(Vector3.zero, Vector3.one * 100),
                camera = view.Camera,
                matProps = props,
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false,
                lightProbeUsage = LightProbeUsage.Off
            };
        }

        public void Draw(int highlight, Fidelity quality, bool hidden)
        {
            Vector2 units = view.UnitsPerAu;
            float alpha = 1 - Mathf.SmoothStep(0, 1, view.Detail * 2.4f);
            if (alpha > 0)
            {
                props.SetVector("_Offset", view.Project(default, default));
                props.SetVector("_Rates", new Vector4(units.x, units.y, (float)(sky.Time.Day * (2 * Math.PI / 365.256)), alpha));
                Graphics.RenderMesh(DrawSettings(dust), field, 0, Matrix4x4.identity);
                if (SystemInfo.supportsInstancing && view.ChartMix > .1f && view.Magnification > 1.65f)
                {
                    int count = quality == Fidelity.Performance ? 60 : pebbles.Length / 2;
                    for (int j = 0; j < 2; j++)
                    {
                        Graphics.RenderMeshInstanced(DrawSettings(rocks), shapes[j], 0, pebbles, count, j * count);
                    }
                }
            }
            if (hidden || !Enabled)
            {
                return;
            }
            float width = Mathf.Clamp(Screen.height / 1080f, .85f, 2);
            foreach (Body body in Catalog.All)
            {
                if (body.Id == 0)
                {
                    continue;
                }
                int parent = body.Parent;
                float opacity = alpha;
                if (parent != 0)
                {
                    double extent = body.SemiMajor / Sky.AU * (units.x + units.y * sky.MoonScale(body));
                    if (extent < .165 || extent > 4 || (view.Target >= 0 && parent != view.Target))
                    {
                        continue;
                    }
                    opacity = .28f;
                }
                if (opacity < .01f)
                {
                    continue;
                }
                Sample(body);
                float active = Mathf.MoveTowards(emphasis[body.Id], highlight == body.Id ? 1 : 0,
                    Time.unscaledDeltaTime * 7);
                emphasis[body.Id] = active;
                bool minor = body.Id > 8 && parent == 0;
                var color = minor ? new Vector4(.17f,.193f,.23f,.117f) : new Vector4(.25f,.30f,.37f,.34f);
                color = Vector4.Lerp(color, new Vector4(.95f,.67f,.35f,.79f), active);
                color.w *= opacity;
                view.Location(body.Id, out var bodyCenter, out float radius);
                props.SetVector("_Body", new Vector4(bodyCenter.x,bodyCenter.y,bodyCenter.z,
                    radius * (body.Id >= 6 && body.Id <= 8 ? 2.4f : 1)));
                props.SetVector("_Offset", view.Project(sky.True[parent], sky.Chart[parent]));
                props.SetVector("_Color", color);
                props.SetVector("_Rates", new Vector4(units.x, units.y, width * (1.32f + .31f * active), active));
                Graphics.RenderMesh(DrawSettings(line), orbits[body.Id], 0, Matrix4x4.identity);
            }
        }
    }
}
