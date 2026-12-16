// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Random = System.Random;

namespace HelioAtlas.Editor
{
    public static class AtlasChecks
    {
        private static int checks;

        private static void Require(bool condition, string label)
        {
            if (!condition)
            {
                throw new InvalidDataException(label);
            }
            checks++;
        }

        [MenuItem("Helio Atlas/Verify simulation")]
        public static void Verify()
        {
            checks = 0;
            var sky = new Sky();
            Require(Catalog.All.Length == 33, "catalogue");
            var random = new Random(4051);
            var time = sky.Time;
            time.Seek(DateTime.MinValue);
            time.Direction = -1;
            time.Tick(1);
            Require(time.Paused && time.Utc == AtlasTime.Epoch, "start boundary");
            time.Seek(DateTime.MaxValue);
            time.Paused = false;
            time.Direction = 1;
            time.Tick(1);
            Require(time.Paused && time.Utc == AtlasTime.Last, "end boundary");
            time.Paused = false;
            for (int i = 0; i < 2000; i++)
            {
                time.Rate = i % AtlasTime.Rates.Length;
                time.Seek(AtlasTime.Epoch.AddDays(4 + random.NextDouble() * (AtlasTime.End - 8)));
                double day = time.Day;
                double step = random.NextDouble() * .01;
                int id = 1 + i % 32;
                var position = sky.Data.Position(id, day);
                time.Direction = 1;
                time.Tick(step);
                time.Direction = -1;
                time.Tick(step);
                Require(Math.Abs(day - time.Day) < 1e-10, "time reversal");
                Require((position - sky.Data.Position(id, time.Day)).Length < .01, "return to same position");
                var mapped = Sky.Compress(position);
                Require(Sky.Compress(position * 1.001).Length > mapped.Length, "monotonic chart radius");
                Require((mapped * (position.Length / mapped.Length) - position).Length < 1e-4, "chart direction");
            }

            var camera = new GameObject("Test camera", typeof(Camera)).GetComponent<Camera>();
            try
            {
                foreach (var aspect in new[] { 4f/3, 16f/10, 16f/9, 21f/9 })
                {
                    camera.aspect = aspect;
                    var view = new OrbitView(sky, camera);
                    double savedDay = time.Day;
                    view.StartOpening();
                    for (int frame = 0; frame <= 90; frame++)
                    {
                        view.Location(3, out var earth, out float r);
                        Require(float.IsFinite(earth.sqrMagnitude) && earth.magnitude > r, "orbit above ground");
                        if (frame <= 44)
                        {
                            view.Location(0, out var star, out float starRadius);
                            var screen = camera.WorldToViewportPoint(star);
                            Require(Math.Abs(screen.x - .4f) < .002f && Math.Abs(screen.y - .55f) < .002f,
                                "solar principal point");
                            float apparent = Mathf.Asin(r / earth.magnitude) * Mathf.Rad2Deg;
                            float edge = Vector3.Angle(star, earth) - apparent;
                            float disc = Mathf.Asin(starRadius / star.magnitude) * Mathf.Rad2Deg;
                            Require(frame > 10 || edge < -disc, "solar disc initially below horizon");
                            Require(frame < 26 || edge > disc, "solar disc fully above horizon");
                        }
                        view.Fly(.1f, false);
                    }
                    Require(!view.Opening && view.Target == -1 && Math.Abs(savedDay - time.Day) < 1.2e-8,
                        "intro restores clock");
                    view.Select(14);
                    view.Update(3);
                    view.ToggleMoonObserver();
                    for (int n = 0; n < 120; n++)
                    {
                        time.Seek(AtlasTime.Epoch.AddDays(n * 48.33));
                        sky.Update();
                        view.Update(.016f);
                        view.Location(3, out var observer, out _);
                        view.Location(14, out var lunarPosition, out float lunarRadius);
                        float apparent = lunarRadius / Mathf.Sqrt(lunarPosition.sqrMagnitude - lunarRadius * lunarRadius)
                            / Mathf.Tan(.5f * camera.fieldOfView * Mathf.Deg2Rad);
                        Require(sky.IlluminatedMoon >= 0 && sky.IlluminatedMoon <= 1, "lunar fraction");
                        Require(observer.magnitude < .002f && Mathf.Abs(apparent - Mathf.Min(.75f,.46f * aspect)) < .001f,
                            "lunar telescope");
                    }
                    view.Orbit(Vector2.one);
                    Require(!view.EarthObserver, "drag releases telescope");
                    view.Select(-1);
                    view.Update(3);
                    for (int i = 0; i < 33; i++)
                    {
                        time.Seek(AtlasTime.Epoch.AddDays(random.NextDouble() * AtlasTime.End));
                        sky.Update();
                        view.Select(i);
                        for (int n = 0; n <= 50; n++)
                        {
                            view.Update(.05f);
                            view.Location(i, out var center, out float r);
                            Require(float.IsFinite(center.magnitude) && float.IsFinite(r) && r > 0, "finite trajectory");
                        }
                        view.Location(i, out var focus, out float radius);
                        var p = camera.WorldToViewportPoint(focus);
                        Require(Math.Abs(p.x - .32f) < .001f && Math.Abs(p.y - .4f) < .001f, "sketch composition " + p);
                        if (i == 3)
                        {
                            float f = 1 / Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * .5f);
                            float diameter = f * radius / Mathf.Sqrt(focus.sqrMagnitude - radius * radius);
                            Require(Math.Abs(diameter - Mathf.Min(.75f,.46f * aspect)) < .002f, "Earth diameter");
                        }
                        var source = sky.True[i];
                        view.ToggleScale();
                        view.Update(.1f);
                        Require((sky.True[i] - source).Length == 0, "scale leaves positions unchanged");
                        view.Select(-1);
                        view.Update(3);
                        Require(view.Detail == 0 && !view.Moving, "return to map");
                    }
                    view.Select(3);
                    view.Update(3);
                    view.Select(14);
                    view.Update(.45f * OrbitView.Duration);
                    Require(view.ChartMix == 0 && view.Detail > .4f, "Earth to Moon local transfer");
                    foreach (int id in new[] { 3, 14 })
                    {
                        view.Location(id, out var center, out float radius);
                        var screen = camera.WorldToViewportPoint(center);
                        Require(screen.z > 0 && screen.x > 0 && screen.x < 1 && screen.y > 0 && screen.y < 1,
                            "both endpoints visible in transit");
                    }
                    for (int n = 0; n < 240; n++)
                    {
                        int next = random.Next(33);
                        view.Select(next);
                        view.Update((float)random.NextDouble() * OrbitView.Duration);
                        view.Location(next, out var center, out float radius);
                        Require(float.IsFinite(center.sqrMagnitude) && float.IsFinite(radius) && radius > 0,
                            "interrupting a flight");
                    }
                    view.Select(-1);
                    view.Update(3);
                    if (!view.RealScale)
                    {
                        view.ToggleScale();
                        view.Update(3);
                    }
                    view.Zoom(100);
                    view.Update(3);
                    view.ToggleScale();
                    view.Update(3);
                    view.Location(0, out var sun, out float solarRadius);
                    Require(sun.magnitude > solarRadius, "switch scale at maximum zoom");
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(camera.gameObject);
            }
            foreach (var b in Catalog.All)
            {
                var map = Resources.Load<Texture2D>("Atlas/Maps/b" + b.Id);
                Require(map && map.streamingMipmaps, "map " + b.Id);
                Require(b.Id == 0 || b.Parent >= 0 && b.Parent < b.Id, "parent " + b.Id);
                Require(Catalog.All[b.Id] == b && b.Radius > 0 && b.Description.Length > 20, "details " + b.Id);
            }
            foreach (string name in new[] { "height1", "height4", "height14" })
            {
                var terrain = Resources.Load<Texture2D>("Atlas/Maps/" + name);
                Require(terrain && terrain.format == TextureFormat.R16 && terrain.streamingMipmaps, "DEM " + name);
            }
            var inset = Resources.Load<Texture2D>("Atlas/Maps/nightKorea");
            Require(inset && inset.width == 4096 && inset.height == 2560 && inset.format == TextureFormat.R8,
                "Northeast Asia night inset");
            var weather = Resources.Load<TextAsset>("Atlas/Weather");
            Require(weather && weather.bytes.Length == 128 * 128 * 128 * 2, "weather volume");
            var ring = Resources.Load<Texture2D>("Atlas/Maps/ring");
            Require(ring && ring.format == TextureFormat.RGBA32 && ring.width == 8192, "ring opacity channel");
            var optics = Resources.Load<UnityEngine.Rendering.VolumeProfile>("Atlas/Observatory");
            Require(optics && optics.Has<UnityEngine.Rendering.Universal.Bloom>()
                && optics.Has<UnityEngine.Rendering.Universal.Tonemapping>(), "photographic post-processing");
            foreach (var name in new[] { "b12","b15","b16","b31","b32","rock1","rock2" })
            {
                var prefab = Resources.Load<GameObject>("Atlas/Shapes/" + name);
                var shape = prefab.GetComponentInChildren<MeshFilter>().sharedMesh;
                if (Array.IndexOf(ShapeOcclusion.Shapes, name) >= 0)
                {
                    Require(shape.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color), "baked occlusion " + name);
                }
                Require(shape.bounds.extents.magnitude > .9f && shape.bounds.extents.magnitude < 3.5f,
                    "mesh dimensions " + name + " " + shape.bounds);
            }
            Debug.Log("ATLAS CHECKS PASSED " + checks);
        }
    }
}
