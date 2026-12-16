// SPDX-License-Identifier: GPL-3.0-only

using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace HelioAtlas
{
    internal static class PerformanceTour
    {
        // Opt in with --benchmark. All measurements come from the standalone player.
        public static IEnumerator Run(Sky sky, OrbitView view, Orrery planets, Hud hud)
        {
            var args = System.Environment.GetCommandLineArgs();
            var preset = System.Array.IndexOf(args, "--ultra") >= 0 ? Fidelity.Ultra :
                System.Array.IndexOf(args, "--high") >= 0 ? Fidelity.High : Fidelity.Performance;
            planets.SetQuality(preset);
            sky.Time.Seek(new System.DateTime(2026, 12, 16, 12, 0, 0, System.DateTimeKind.Utc));
            sky.Time.Rate = 2;
            sky.Update();
            Application.targetFrameRate = -1;
            var report = new StringBuilder();
            report.AppendLine("GPU,VRAM_MiB,API,Width,Height,Quality,Scene,Frames,RenderedFrames,FPS,Median_ms,P95_ms,P99_ms,Textures_MiB");
            var times = new List<double>(16384);
            foreach (string scene in new[] { "Dawn", "Map", "Earth", "Saturn", "Sun", "AsteroidBelt", "Transit" })
            {
                bool dawn = scene == "Dawn";
                bool transit = scene == "Transit";
                if (dawn)
                {
                    view.StartOpening();
                }
                else
                {
                    int id = scene switch
                    {
                        "Earth" => 3, "Saturn" => 6, "Sun" => 0, _ => -1
                    };
                    hud.Select(id);
                    view.Update(3);
                    if (scene == "AsteroidBelt")
                    {
                        view.Zoom(4);
                    }
                    if (transit)
                    {
                        view.Reset();
                        view.Update(3);
                    }
                }
                yield return new WaitForSecondsRealtime(dawn ? .7f : 1.6f);
                if (transit)
                {
                    hud.Select(3);
                }
                double seconds = dawn ? 3.65 : 6;
                times.Clear();
                int rendered = Time.renderedFrameCount;
                var timer = Stopwatch.StartNew();
                double last = 0;
                while (timer.Elapsed.TotalSeconds < seconds)
                {
                    yield return null;
                    double current = timer.Elapsed.TotalMilliseconds;
                    times.Add(current - last);
                    last = current;
                    if (transit && view.Target == 3 && current >= 3000)
                    {
                        hud.Select(14);
                    }
                }
                rendered = Time.renderedFrameCount - rendered;
                times.Sort();
                int n = times.Count;
                string line = string.Format(CultureInfo.InvariantCulture,
                    "\"{0}\",{1},{2},{3},{4},{5},{6},{7},{8},{9:F2},{10:F3},{11:F3},{12:F3},{13}",
                    SystemInfo.graphicsDeviceName, SystemInfo.graphicsMemorySize, SystemInfo.graphicsDeviceType,
                    Screen.width, Screen.height, planets.Quality, scene, n, rendered, rendered * 1000 / last, times[n / 2],
                    times[(int)(n * .95)], times[(int)(n * .99)], Texture.currentTextureMemory / 1048576);
                report.AppendLine(line);
                Debug.Log("BENCHMARK " + line);
                if (dawn)
                {
                    view.Fly(0, true);
                }
            }
            string path = Path.Combine(Application.persistentDataPath,
                "HelioAtlas-" + System.DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + ".csv");
            File.WriteAllText(path, report.ToString(), Encoding.UTF8);
            Debug.Log("Benchmark complete " + path);
            Application.Quit(0);
        }
    }
}
