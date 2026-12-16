// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using UnityEngine;

namespace HelioAtlas
{
    public enum Fidelity
    {
        Performance, High, Ultra
    }

    internal sealed class Orrery
    {
        internal sealed class Globe
        {
            public MeshRenderer Surface, Rings, Halo;
            public MeshFilter Filter;
            public Mesh Shape;
            public Vector3 Scale;
            public Vector3 Screen;
            public float Pixels;
            public bool Visible;
            public int LastMax;
            public readonly List<Texture2D> Maps = new List<Texture2D>();
        }

        public readonly Globe[] Bodies = new Globe[Catalog.All.Length];
        private readonly Sky sky;
        private readonly OrbitView view;
        private readonly Mesh[] spheres = { Geometry.Sphere(12), Geometry.Sphere(36), Geometry.Sphere(90), Geometry.Sphere(156) };
        private readonly Mesh rings = Geometry.Ring();
        private readonly Mesh quad;
        private readonly Material background;
        private readonly Vector4[] blockers = new Vector4[4];
        public Optics Optics { get; }
        private readonly Texture2D ringMap;
        private readonly int[] shadowKeys =
        {
            Shader.PropertyToID("_BlockA"), Shader.PropertyToID("_BlockB"),
            Shader.PropertyToID("_BlockC"), Shader.PropertyToID("_BlockD")
        };
        public Fidelity Quality { get; private set; }
#if ATLAS_REVIEW
        [NonSerialized] public bool PortraitOnly;
#endif

        public Orrery(Sky sky, OrbitView view, Transform parent)
        {
            this.sky = sky;
            this.view = view;
            var camera = view.Camera;
            Optics = new Optics(parent, camera);
            camera.useOcclusionCulling = false;
            camera.clearFlags = CameraClearFlags.Skybox;
            background = Geometry.Material("Sky");
            background.SetTexture("_StarMap", Load("stars"));
            RenderSettings.skybox = background;
            RenderSettings.fog = false;
            StarField.Create(parent);
            quad = new Mesh
            {
                name = "Corona",
                vertices = new[] { new Vector3(-1, -1), new Vector3(-1, 1), new Vector3(1, 1), new Vector3(1, -1) },
                triangles = new[] { 0, 1, 2, 2, 3, 0 },
                bounds = new Bounds(Vector3.zero, Vector3.one * 2)
            };
            ringMap = Load("ring");
            SetQuality(SystemInfo.graphicsMemorySize >= 7800 ? Fidelity.Ultra :
                SystemInfo.graphicsMemorySize >= 3600 ? Fidelity.High : Fidelity.Performance);
            foreach (Body body in Catalog.All)
            {
                Bodies[body.Id] = Create(body, parent);
            }
        }

        private static Texture2D Load(string key)
        {
            var texture = Resources.Load<Texture2D>("Atlas/Maps/" + key);
            if (!texture)
            {
                throw new InvalidOperationException("Missing map " + key);
            }
            return texture;
        }

        private static Texture3D MakeWeather()
        {
            const int resolution = 128;
            var source = Resources.Load<TextAsset>("Atlas/Weather");
            var bytes = source ? source.bytes : null;
            if (bytes == null || bytes.Length != resolution * resolution * resolution * 2)
            {
                throw new InvalidOperationException("Expected a 128³ two-channel weather volume");
            }
            var weather = new Texture3D(resolution, resolution, resolution, TextureFormat.RG16, true)
            {
                name = "Cloud density and erosion",
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear
            };
            weather.SetPixelData(bytes, 0);
            weather.Apply(true, true);
            Resources.UnloadAsset(source);
            return weather;
        }

        public void SetQuality(Fidelity quality)
        {
            Quality = quality;
            QualitySettings.vSyncCount = 0;
            QualitySettings.streamingMipmapsActive = true;
            QualitySettings.streamingMipmapsMemoryBudget = quality == Fidelity.Performance ? 160 : quality == Fidelity.High ? 320 : 640;
            QualitySettings.streamingMipmapsMaxLevelReduction = 6;
            Optics.SetQuality(quality);
            Shader.SetGlobalFloat("_AtlasDetail", (int)quality);
            Application.targetFrameRate = 120;
        }

        private Globe Create(Body body, Transform parent)
        {
            int id = body.Id;
            var result = new Globe();
            var mat = Geometry.Material("Globe");
            Texture2D Use(string name, string key)
            {
                var map = Load(key);
                mat.SetTexture(name, map);
                result.Maps.Add(map);
                return map;
            }

            Texture2D albedo = Use("_Albedo", "b" + id);
            if (id == 3)
            {
                Use("_City", "night");
                Use("_CityInset", "nightKorea");
                Use("_Clouds", "clouds");
                Use("_Ocean", "ocean");
                Use("_Bump", "normal");
                mat.SetTexture("_Weather", MakeWeather());
            }
            if (id == 1 || id == 4 || id == 14)
            {
                Use("_Terrain", "height" + id);
                mat.SetFloat("_Relief", (float)((id == 14 ? 32.7675 : 65.535) / body.Radius));
            }

            float flattening = id switch
            {
                3 => .003353f, 4 => .00589f, 5 => .06487f, 6 => .09796f, 7 => .02293f, 8 => .01708f,
                _ => 0
            };
            float eq = Mathf.Pow(1 - flattening, -1f / 3);
            result.Scale = eq * new Vector3(1, 1 - flattening, 1);
            if (id == 12 || id == 15 || id == 16 || id >= 31)
            {
                result.Shape = Geometry.Shape("b" + id);
            }
            result.Surface = Geometry.Instance(body.English, parent, spheres[0], mat);
            result.Filter = result.Surface.GetComponent<MeshFilter>();
            if (id >= 5 && id <= 8)
            {
                var ringMat = Geometry.Material("Rings");
                ringMat.SetTexture("_RingTex", ringMap);
                mat.SetTexture("_RingTex", ringMap);
                result.Rings = Geometry.Instance("Rings", result.Surface.transform, rings, ringMat);
            }
            Vector4 air = id switch
            {
                3 => new Vector4(.085f, .306f, .80f, .009f),
                2 => new Vector4(.96f, .63f, .31f, .014f),
                4 => new Vector4(.65f, .25f, .135f, .006f),
                5 or 6 => new Vector4(.42f, .34f, .26f, .003f),
                7 or 8 => new Vector4(.19f, .39f, .57f, .005f),
                21 => new Vector4(.78f, .43f, .17f, .021f),
                _ => Vector4.zero
            };
            mat.SetVector("_Tint", air);
            if (id == 0 || air.w > 0)
            {
                var halo = Geometry.Material(id == 0 ? "Corona" : "Halo");
                if (id != 0)
                {
                    halo.SetVector("_Tint", air);
                }
                if (id == 0)
                {
                    halo.SetTexture("_Fire", albedo);
                }
                result.Halo = Geometry.Instance(id == 0 ? "Corona" : "Atmosphere", parent, quad, halo);
            }
            return result;
        }

        private void Lighting(Body body, Globe globe, Vector3 p, float radius, Quaternion rotation)
        {
            int id = body.Id;
            double distance = sky.True[id].Length;
            Vector3 light = id == 0 ? Vector3.up : -Sky.World(sky.True[id]).normalized;
            float solarRadius = id == 0 ? 0 : (float)(Catalog.All[0].Radius / distance);
            var sun = new Vector4(light.x, light.y, light.z, solarRadius);
            var pole = rotation * Vector3.up;
            Vector4 axis = new Vector4(pole.x, pole.y, pole.z, id);
            var mat = globe.Surface.sharedMaterial;
            mat.SetVector("_LightDir", sun);
            mat.SetVector("_Pole", axis);
            float eq = globe.Scale.x;
            mat.SetVector("_Shape", new Vector4(eq, eq, eq, Mathf.Lerp(.015f, .132f, view.ChartMix)));
            float sunGlare = 1 - Mathf.SmoothStep(0, 1,
                Mathf.InverseLerp(.055f,.32f,globe.Pixels / Screen.height));
            if (id == 0)
            {
                mat.SetFloat("_Glare", sunGlare);
                mat.SetFloat("_Dawn", view.Opening ? Mathf.Clamp01(5.25f - view.FlightTime) : 0);
            }
            if (id == 3)
            {
                var tint = mat.GetVector("_Tint");
                tint.w = (float)((sky.Time.Day * .057) % 1);
                mat.SetVector("_Tint", tint);
                mat.SetFloat("_NearView", Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.22f, .81f, radius / p.magnitude)));
            }

            int count = 0;
            if (id != 0)
            {
                foreach (Body other in Catalog.All)
                {
                    if (other.Id == 0 || other.Id == id)
                    {
                        continue;
                    }
                    var v = Sky.World((sky.True[other.Id] - sky.True[id]) * (1 / body.Radius));
                    float range = Vector3.Dot(v, light);
                    float r = (float)(other.Radius / body.Radius);
                    if (range <= 0 || range * body.Radius >= distance ||
                        Vector3.Cross(v, light).magnitude > r + solarRadius * range + 1.5f)
                    {
                        continue;
                    }
                    blockers[count++] = new Vector4(v.x, v.y, v.z, r);
                    if (count == blockers.Length)
                    {
                        break;
                    }
                }
            }
            for (int j = 0; j < blockers.Length; j++)
            {
                mat.SetVector(shadowKeys[j], j < count ? blockers[j] : Vector4.zero);
            }
            if (globe.Rings)
            {
                globe.Rings.sharedMaterial.SetVector("_LightDir", sun);
                globe.Rings.sharedMaterial.SetVector("_Pole", axis);
            }
            if (globe.Halo)
            {
                float extent = id == 0 ? Mathf.Lerp(2.8f, 13, sunGlare) : 1.22f;
                float depth = Mathf.Max(.001f, p.magnitude);
                extent *= 1 / Mathf.Sqrt(Mathf.Max(.02f, 1 - radius * radius / (depth * depth)));
                var halo = globe.Halo.sharedMaterial;
                if (id == 0)
                {
                    float dawn = 0;
                    if (view.Opening && view.FlightTime < 5.1f)
                    {
                        view.Location(3, out var earth, out float r);
                        float edge = Vector3.Angle(earth,p) - Mathf.Asin(r / earth.magnitude) * Mathf.Rad2Deg;
                        dawn = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-.13f,.74f,edge))
                            * Mathf.InverseLerp(5.1f,4.65f,view.FlightTime);
                        extent += dawn * 19;
                    }
                    halo.SetVector("_SolarDisc", new Vector4(radius, extent, dawn, sunGlare));
                }
                else
                {
                    halo.SetVector("_Sun", sun);
                    halo.SetVector("_AirShell", new Vector4(radius * eq, extent,
                        id == 3 && globe.Pixels > 80 ? 1 + mat.GetFloat("_NearView") : 0, halo.GetVector("_Tint").w));
                    halo.SetVector("_Ellipsoid", new Vector4(pole.x, pole.y, pole.z, eq / globe.Scale.y - 1));
                }
                globe.Halo.transform.position = p;
                globe.Halo.transform.localScale = Vector3.one * radius * eq * extent;
            }
        }

        private void SetResolution(Globe globe, int id)
        {
            int max = (2048 << (int)Quality);
            int target = view.Target == id || globe.Pixels > 160 ? max :
                globe.Pixels > 50 ? 1024 : globe.Pixels > 6 ? 512 : 128;
            if (globe.LastMax == target)
            {
                return;
            }
            globe.LastMax = target;
            foreach (var map in globe.Maps)
            {
                if (map.streamingMipmaps)
                {
                    map.requestedMipmapLevel = Mathf.Max(0, Mathf.CeilToInt(Mathf.Log((float)map.width / target, 2)));
                }
            }
        }

        public void Update()
        {
            background.SetFloat("_Level", Mathf.Lerp(2.35f, .48f, view.Detail));
            float focal = Screen.height / (2 * Mathf.Tan(view.Camera.fieldOfView * Mathf.Deg2Rad * .5f));
            foreach (Body body in Catalog.All)
            {
                int id = body.Id;
                Globe globe = Bodies[id];
                view.Location(id, out var p, out float r);
                Vector3 s = view.Camera.WorldToScreenPoint(p);
                float pixels = r * focal / Mathf.Max(.001f, s.z);
                float margin = Mathf.Max(45, pixels * (id == 0 ? 13 : 3));
                globe.Visible = !(id == 3 && view.TrackingMoon)
                    && s.z > 0 && s.x > -margin && s.y > -margin
                    && s.x < Screen.width + margin && s.y < Screen.height + margin;
                globe.Screen = s;
                globe.Pixels = globe.Visible ? pixels : 0;
                SetResolution(globe, id);
                bool draw = globe.Visible && pixels > .32f;
#if ATLAS_REVIEW
                draw &= !PortraitOnly || id == view.Target;
#endif
                globe.Surface.enabled = draw;
                if (globe.Halo)
                {
                    globe.Halo.enabled = draw && pixels > 3;
                }
                if (globe.Rings)
                {
                    globe.Rings.enabled = draw && pixels > 2;
                }
                if (!draw)
                {
                    continue;
                }
                int lod = pixels < 20 ? 0 : pixels < 120 ? 1 : Quality == Fidelity.Ultra ? 3 : 2;
                globe.Filter.sharedMesh = globe.Shape ? globe.Shape : spheres[lod];
                Quaternion rotation = sky.Rotation(body);
                if (id == 9 || id == 30)
                {
                    // New Horizons maps use the opposite pole from the retrograde spin convention.
                    rotation *= Quaternion.AngleAxis(180, Vector3.right);
                }
                globe.Surface.transform.SetPositionAndRotation(p, rotation);
                globe.Surface.transform.localScale = globe.Scale * r;
                Lighting(body, globe, p, r, rotation);
            }
            Optics.Update(view.Detail, Bodies[0].Pixels / Screen.height);
        }
    }
}
