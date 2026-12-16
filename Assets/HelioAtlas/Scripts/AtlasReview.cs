// SPDX-License-Identifier: GPL-3.0-only

#if ATLAS_REVIEW
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Debug = UnityEngine.Debug;

namespace HelioAtlas
{
    // This component is only compiled into the automated review player.
    internal sealed class AtlasReview : MonoBehaviour
    {
        private Sky sky;
        private OrbitView view;
        private Orrery planets;
        private Hud hud;
        private string output;
        private int failures;
        private readonly string[] args = Environment.GetCommandLineArgs();

        public void Begin(Sky state, OrbitView observer, Orrery graphics, Hud controls)
        {
            sky = state;
            view = observer;
            planets = graphics;
            hud = controls;
            output = Path.GetFullPath("ReviewFrames");
            Directory.CreateDirectory(output);
            if (Mouse.current == null)
            {
                InputSystem.AddDevice<Mouse>();
            }
            if (Keyboard.current == null)
            {
                var keyboard = InputSystem.AddDevice<Keyboard>();
                keyboard.onTextInput += hud.Type;
            }
            StartCoroutine(Array.IndexOf(args, "--tour") >= 0 ? Tour() : Run());
        }

        private IEnumerator Tour()
        {
            const int fps = 30;
            Time.captureFramerate = fps;
            sky.Time.Paused = false;
            sky.Time.Rate = 2;
            sky.Time.Seek(new DateTime(2026, 12, 16, 6, 15, 0, DateTimeKind.Utc));
            planets.SetQuality(Fidelity.Ultra);
            for (int n = 0; n < 20; n++)
            {
                yield return null;
            }
            var end = new WaitForEndOfFrame();
            const int intro = (int)(fps * OrbitView.OpeningDuration + .5f);
            view.StartOpening();
            for (int frame = -intro; frame < fps * 26; frame++)
            {
                if (frame == 48)
                {
                    hud.Select(3);
                }
                if (frame == 238)
                {
                    hud.Select(14);
                }
                if (frame == 378)
                {
                    hud.Select(6);
                }
                if (frame == 546)
                {
                    hud.Select(0);
                }
                if (frame == 695)
                {
                    hud.Select(-1);
                }
                if (!view.Opening && view.Target >= 0 && !view.Moving)
                {
                    view.Orbit(new Vector2(view.Target == 0 ? .11f : -.09f, .021f));
                }
                yield return end;
                var image = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(output, (frame + intro).ToString("D4") + ".jpg"), image.EncodeToJPG(97));
                Destroy(image);
            }
            Debug.Log("END TOUR");
            Application.Quit(0);
        }

        private void Expect(bool value, string label)
        {
            if (!value)
            {
                ++failures;
                Debug.LogError("CHECK FAILED " + label);
            }
        }

        private IEnumerator Click(Vector2 xy)
        {
            var m = Mouse.current;
            InputSystem.QueueStateEvent(m, new MouseState { position = xy });
            yield return null;
            InputSystem.QueueStateEvent(m, new MouseState { position = xy }.WithButton(MouseButton.Left));
            yield return null;
            InputSystem.QueueStateEvent(m, new MouseState { position = xy });
            yield return null;
        }

        private IEnumerator KeyStroke(Key key)
        {
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(key));
            yield return null;
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
            yield return null;
        }

        // Regress the visible result, including accidental sharing of the Sun's uniforms.
        private void CheckPlanetHalos(Texture2D image)
        {
            Vector2 sun = planets.Bodies[0].Screen;
            for (int id = 2; id <= 8; id++)
            {
                var globe = planets.Bodies[id];
                Vector2 center = globe.Screen;
                float ring = globe.Pixels * (id >= 5 ? 2.7f : 1.6f);
                if (!globe.Visible || globe.Pixels < 3 ||
                    Vector2.Distance(center, sun) < ring + 3 * planets.Bodies[0].Pixels)
                {
                    continue;
                }
                int bright = 0;
                int count = 0;
                for (int sample = 0; sample < 48; sample++)
                {
                    float angle = sample * (Mathf.PI / 24);
                    Vector2 p = center + new Vector2(Mathf.Cos(angle),Mathf.Sin(angle)) * ring;
                    if (p.x < 1 || p.y < 1 || p.x >= image.width - 1 || p.y >= image.height - 1)
                    {
                        continue;
                    }
                    Color c = image.GetPixel((int)p.x, (int)p.y);
                    if (c.r > .66f && c.g > .35f)
                    {
                        bright++;
                    }
                    count++;
                }
                if (count > 12)
                {
                    Expect(bright * 4 < count, "no self illumination " + id);
                    Debug.Log($"HALO CHECK {id} bright={bright}/{count}");
                }
            }
        }

        private IEnumerator Frame(string name)
        {
            for (int i = 0; i < 6; i++)
            {
                yield return null;
            }
            yield return new WaitForEndOfFrame();
            foreach (TMP_Text label in FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
            {
                var r = label.rectTransform.rect;
                if (label.renderedWidth > r.width + 2 || label.renderedHeight > r.height + 2)
                {
                    ++failures;
                    Debug.LogWarning($"OVERFLOW {name} {label.text.Substring(0,Math.Min(18,label.text.Length))} | {label.renderedWidth} {label.renderedHeight} | {r.size}");
                }
            }
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            if (name == "00-map" || name == "beauty-Map")
            {
                CheckPlanetHalos(image);
            }
            File.WriteAllBytes(Path.Combine(output, name + ".png"), image.EncodeToPNG());
            Destroy(image);
            Debug.Log($"CAPTURE {name}: {Screen.width}x{Screen.height} textures={Texture.currentTextureMemory / 1048576} MiB");
        }

        private IEnumerator Measure(string label)
        {
            Application.targetFrameRate = -1;
            for (int i = 0; i < 100; i++)
            {
                yield return null;
            }
            var timer = Stopwatch.StartNew();
            var durations = new List<double>(2000);
            double previous = 0;
            while (timer.Elapsed.TotalSeconds < 4)
            {
                yield return null;
                double elapsed = timer.Elapsed.TotalMilliseconds;
                durations.Add(elapsed - previous);
                previous = elapsed;
            }
            durations.Sort();
            Debug.Log($"PROFILE {label} {planets.Quality} {Screen.width}x{Screen.height} FPS={durations.Count * 1000 / previous:F1} median={durations[durations.Count / 2]:F3} p95={durations[(int)(durations.Count * .95)]:F3} p99={durations[(int)(durations.Count * .99)]:F3} ms TextureMiB={Texture.currentTextureMemory / 1048576}");
            Application.targetFrameRate = 120;
        }

        private static bool Near(Vector3 screen, float x, float y)
        {
            return Math.Abs(screen.x / Screen.width - x) < .005 && Math.Abs(screen.y / Screen.height - y) < .005;
        }

        private IEnumerator OpticsTest()
        {
            foreach (int yaw in new[] { 64, 42, 10, -22, -40, -64, 107, 138 })
            {
                view.Reset();
                view.Orbit(new Vector2(yaw - 64, 0));
                yield return Frame("yaw-" + yaw);
            }
            view.Reset();
            foreach (int id in new[] { -1,3,14,0,6,5,4,1,8,7,2,9,15,32 })
            {
                hud.Select(id);
                view.Update(3);
                string key = id < 0 ? "Map" : id.ToString("00");
                yield return new WaitForSecondsRealtime(.37f);
                yield return Frame("beauty-" + key);
                if (id == 3 || id < 0)
                {
                    planets.Optics.SetBloom(0);
                    yield return Frame("no-bloom-" + key);
                    planets.Optics.SetPostProcessing(false);
                    yield return Frame("ungraded-" + key);
                    planets.Optics.SetPostProcessing(true);
                    planets.Optics.SetBloom(3);
                    yield return Frame("bright-" + key);
                    planets.Optics.SetBloom(2);
                }
                if (id == 3)
                {
                    view.Orbit(new Vector2(87, 10));
                    yield return Frame("angle-east");
                    view.Orbit(new Vector2(-153, -5));
                    yield return Frame("angle-west");
                }
            }
            Debug.Log("END OPTICS failures=" + failures);
            Application.Quit(failures);
        }

        private IEnumerator Portraits()
        {
            const int side = 128;
            var atlas = new Texture2D(side * 6, side * 6, TextureFormat.RGBA32, false);
            atlas.SetPixels32(new Color32[atlas.width * atlas.height]);
            var end = new WaitForEndOfFrame();
            planets.SetQuality(Fidelity.Ultra);
            yield return KeyStroke(Key.F);
            Expect(hud.Hidden, "Hide overlays for catalog photography");
            planets.PortraitOnly = true;
            foreach (var body in Catalog.All)
            {
                hud.Select(body.Id);
                view.Update(3);
                for (int n = 0; n < 5; ++n)
                {
                    yield return null;
                }
                yield return end;
                var image = ScreenCapture.CaptureScreenshotAsTexture();
                Vector2 center = planets.Bodies[body.Id].Screen;
                float size = Screen.height * (body.Id == 0 ? 1.04f : .85f);
                var pixels = new Color32[side * side];
                for (int y = 0; y < side; ++y)
                {
                    for (int x = 0; x < side; ++x)
                    {
                        var pixel = new Vector2(x+.5f, y+.5f) / side - Vector2.one * .5f;
                        Vector2 p = center + pixel * size;
                        Color sum = Color.black;
                        for (int j = -1; j <= 1; j++)
                        {
                            for (int i = -1; i <= 1; i++)
                            {
                                sum += image.GetPixelBilinear((p.x + i*1.7f) / Screen.width,
                                    (p.y + j*1.7f) / Screen.height);
                            }
                        }
                        Color result = sum * (body.Id >= 31 ? 1.46f : 1f) / 9;
                        result.a = Mathf.InverseLerp(.497f, .46f, pixel.magnitude);
                        pixels[y*side+x] = result;
                    }
                }
                atlas.SetPixels32(body.Id % 6 * side, body.Id / 6 * side, side, side, pixels);
                Destroy(image);
            }
            atlas.Apply();
            File.WriteAllBytes(Path.Combine(output, "Portraits.png"), atlas.EncodeToPNG());
            Destroy(atlas);
            Debug.Log("END PORTRAITS failures=" + failures);
            Application.Quit(failures);
        }

        private IEnumerator Sunrise()
        {
            Time.captureFramerate = 30;
            var reference = sky.Time.Utc;
            view.StartOpening();
            var indices = new HashSet<int> { 12, 27, 39, 47, 53, 57, 62, 70, 86, 103, 122, 134,
                144, 153, 162, 174, 185, 200, 210, 216, 228, 241, 252, 262, 272 };
            var end = new WaitForEndOfFrame();
            for (int frame = 0; frame < 275; ++frame)
            {
                yield return end;
                if (indices.Contains(frame))
                {
                    var image = ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(output, "dawn-" + frame.ToString("D3") + ".png"), image.EncodeToPNG());
                    Destroy(image);
                    Debug.Log($"SUNRISE {frame}, t={view.FlightTime:F3}, sun={planets.Bodies[0].Screen}, r={planets.Bodies[0].Pixels:F2}");
                }
            }
            Expect(!view.Opening && view.Target == -1 && sky.Time.Utc == reference, "Return from orbital sunrise");
            Debug.Log("END SUNRISE failures=" + failures);
            Application.Quit(failures);
        }

        private IEnumerator Run()
        {
            bool all = Array.IndexOf(args, "--all") >= 0;
            bool benchmark = Array.IndexOf(args, "--perf") >= 0;
            bool fast = Array.IndexOf(args, "--fast") >= 0;
            if (Array.IndexOf(args, "--low") >= 0)
            {
                planets.SetQuality(Fidelity.Performance);
            }
            var date = new DateTime(2026, 12, 16, 12, 0, 0, DateTimeKind.Utc);
            sky.Time.Seek(date);
            sky.Time.Paused = true;
            Debug.Log("BEGIN REVIEW " + output);
            foreach (var body in Catalog.All)
            {
                var halo = planets.Bodies[body.Id].Halo;
                if (halo)
                {
                    string expected = body.Id == 0 ? "HelioAtlas/Corona" : "HelioAtlas/Halo";
                    Expect(halo.sharedMaterial.shader.name == expected, "light source " + body.Id);
                }
            }
            yield return new WaitForSecondsRealtime(.85f);
            if (Array.IndexOf(args, "--optics") >= 0)
            {
                yield return OpticsTest();
                yield break;
            }
            if (Array.IndexOf(args, "--portraits") >= 0)
            {
                yield return Portraits();
                yield break;
            }
            if (Array.IndexOf(args, "--intro") >= 0)
            {
                yield return Sunrise();
                yield break;
            }
            yield return KeyStroke(Key.I);
            Expect(view.Opening && view.Target == 3, "Keyboard replay");
            yield return Click(new Vector2(Screen.width * .4f, Screen.height * .55f));
            Expect(!view.Opening && view.Target == -1 && sky.Time.Utc == date, "Skip and restore UTC");
            yield return KeyStroke(Key.I);
            yield return KeyStroke(Key.Escape);
            Expect(!view.Opening && view.Target == -1 && sky.Time.Utc == date, "Escape and restore UTC");
            yield return Frame("00-map");
            Vector2 earth = planets.Bodies[3].Screen;
            Debug.Log("EARTH position " + earth);
            yield return Click(earth);
            Expect(view.Target == 3, "Click Earth");
            if (view.Target != 3)
            {
                hud.Select(3);
            }
            if (!fast)
            {
                yield return new WaitForSecondsRealtime(.78f);
                yield return Frame("01-start");
                yield return new WaitForSecondsRealtime(.65f);
                yield return Frame("01-approach");
            }
            yield return new WaitForSecondsRealtime(fast ? 2.7f : 1);
            Expect(Near(planets.Bodies[3].Screen,.32f,.4f), "Earth layout");
            Expect(hud.PanelOpacity > .99f, "Observation panel");
            yield return Frame("02-Earth");
            yield return KeyStroke(Key.F);
            Expect(hud.Hidden, "F hides");
            yield return Frame("03-clean");
            yield return KeyStroke(Key.F);
            yield return KeyStroke(Key.Escape);
            Expect(view.Target < 0, "ESC restores");
            view.Update(3);
            yield return KeyStroke(Key.C);
            yield return Frame("04-objects");
            yield return KeyStroke(Key.Escape);
            yield return KeyStroke(Key.T);
            yield return Frame("05-time");
            float scale = Mathf.Min(Screen.width / 1440f, Screen.height / 1080f);
            var center = new Vector2(Screen.width, Screen.height) * .5f;
            yield return Click(center + new Vector2(-260,-120) * scale);
            view.Update(3);
            Expect(sky.Time.Utc.Year == 2024 && view.Target == 3, "Solar eclipse preset");
            yield return Frame("06-eclipse");
            yield return KeyStroke(Key.T);
            yield return Click(center + new Vector2(0,-120) * scale);
            view.Update(3);
            Expect(sky.Time.Utc.Year == 2022 && view.Target == 14, "Lunar eclipse preset");
            yield return Frame("07-lunar");
            yield return KeyStroke(Key.M);
            Expect(view.TrackingMoon, "Earth-centred Moon");
            foreach (var sample in new[]
            {
                (8, 18, 17, 0f, "new"),
                (15, 19, 13, .5f, "quarter"),
                (23, 23, 49, 1f, "full")
            })
            {
                sky.Time.Seek(new DateTime(2024,4,sample.Item1,sample.Item2,sample.Item3,0,DateTimeKind.Utc));
                yield return null;
                yield return null;
                Expect(view.TrackingMoon && !planets.Bodies[3].Visible, "observer at Earth's centre");
                Expect(Mathf.Abs(sky.IlluminatedMoon - sample.Item4) < .006f, "phase " + sample.Item5);
                Expect(Near(planets.Bodies[14].Screen,.32f,.4f), "lunar framing");
                yield return Frame("phase-" + sample.Item5);
            }
            yield return KeyStroke(Key.M);
            Expect(!view.TrackingMoon, "free Moon observation");
            sky.Time.Seek(date);
            sky.Update();
            yield return KeyStroke(Key.H);
            yield return Frame("08-help");
            yield return KeyStroke(Key.Escape);
            yield return Click(new Vector2(Screen.width - 188 * scale, Screen.height - 60 * scale));
            yield return Frame("09-options");
            yield return Click(center + new Vector2(140,-170) * scale);
            Expect(hud.PanelOpacityPercent == 80, "less opaque background");
            yield return Frame("09-translucent");
            yield return Click(center + new Vector2(298,-170) * scale);
            Expect(hud.PanelOpacityPercent == 85, "restore opacity");
            yield return Click(center + new Vector2(219,-101) * scale);
            Expect(planets.Optics.BloomLevel == 3, "bloom menu");
            planets.Optics.SetBloom(2);
            yield return KeyStroke(Key.Escape);
            foreach (Body b in Catalog.All)
            {
                if (!all && b.Id != 6 && b.Id != 14 && b.Id != 0 && b.Id != 5 && b.Id != 32)
                {
                    continue;
                }
                hud.Select(b.Id);
                view.Update(3);
                yield return new WaitForSecondsRealtime(.25f);
                Expect(Near(planets.Bodies[b.Id].Screen, .32f, .4f), "target " + b.Id);
                yield return Frame("body-" + b.Id.ToString("00"));
            }

            sky.Time.Rate = AtlasTime.Rates.Length - 1;
            sky.Time.Paused = false;
            yield return KeyStroke(Key.T);
            foreach (char digit in "20350229")
            {
                hud.Type(digit);
            }
            yield return KeyStroke(Key.Enter);
            Expect(sky.Time.Utc.Year != 2035,"reject invalid leap day");
            for (int n = 0; n < 8; n++)
            {
                hud.Type('\b');
            }
            foreach (char digit in "20240229071508")
            {
                hud.Type(digit);
            }
            yield return KeyStroke(Key.Enter);
            Expect(sky.Time.Utc == new DateTime(2024,2,29,7,15,8,DateTimeKind.Utc), "accept leap day UTC");
            Expect(sky.Time.Paused, "Exact UTC held at maximum speed");
            sky.Time.Rate = 2;
            yield return KeyStroke(Key.Escape);
            view.Update(3);
            yield return KeyStroke(Key.R);
            view.Update(3);
            Expect(view.RealScale, "real scale");
            yield return Frame("10-real");
            yield return KeyStroke(Key.R);
            view.Update(3);
            yield return KeyStroke(Key.L);
            yield return KeyStroke(Key.O);
            yield return Frame("11-no-labels");
            yield return KeyStroke(Key.L);
            yield return KeyStroke(Key.O);
            view.Zoom(5);
            yield return new WaitForSecondsRealtime(.6f);
            yield return Frame("12-belt");
            view.Reset();
            sky.Time.Seek(date);
            yield return KeyStroke(Key.Space);
            double a = sky.Time.Day;
            yield return new WaitForSecondsRealtime(.2f);
            Expect(sky.Time.Day > a, "forward");
            yield return Click(new Vector2(Screen.width * .5f - 34 * scale, 74 * scale));
            double bday = sky.Time.Day;
            yield return new WaitForSecondsRealtime(.2f);
            Expect(sky.Time.Day < bday, "backwards");
            sky.Time.Direction = 1;
            if (benchmark)
            {
                foreach (Fidelity preset in Enum.GetValues(typeof(Fidelity)))
                {
                    planets.SetQuality(preset);
                    foreach (int id in new[] { -1, 3, 6, 0 })
                    {
                        hud.Select(id);
                        view.Update(3);
                        yield return Measure(id < 0 ? "Map" : Catalog.All[id].English);
                    }
                }
            }
            Debug.Log("END REVIEW failures=" + failures);
            Application.Quit(failures);
        }
    }
}
#endif
