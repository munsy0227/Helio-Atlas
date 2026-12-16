// SPDX-License-Identifier: GPL-3.0-only

using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace HelioAtlas
{
    [DefaultExecutionOrder(100)]
    public sealed class AtlasApp : MonoBehaviour
    {
        private Sky sky;
        private OrbitView view;
        private Orrery planets;
        private OrbitLines orbits;
        private Hud hud;
        private Keyboard keyboard;
        private bool scripted = false;

#if UNITY_EDITOR
        // Give a freshly created URP project the same Play entry point while SampleScene is open.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void PlayFromTemplate()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/SampleScene.unity" || FindAnyObjectByType<AtlasApp>())
            {
                return;
            }
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.TryGetComponent<UnityEngine.Rendering.Volume>(out var volume))
                {
                    volume.enabled = false;
                }
            }
            new GameObject("Helio Atlas").AddComponent<AtlasApp>();
        }
#endif

        private void Start()
        {
            try
            {
                Camera camera = Camera.main;
                if (!camera)
                {
                    camera = new GameObject("Observatory", typeof(Camera)).GetComponent<Camera>();
                    camera.tag = "MainCamera";
                }
                camera.transform.position = Vector3.zero;
                sky = new Sky();
                view = new OrbitView(sky, camera);
                planets = new Orrery(sky, view, transform);
                orbits = new OrbitLines(sky, view);
                hud = new Hud(transform, sky, view, planets, orbits);
                keyboard = Keyboard.current;
                if (keyboard != null)
                {
                    keyboard.onTextInput += hud.Type;
                }
                Application.runInBackground = true;
                Debug.Log($"Helio Atlas | Ready | {SystemInfo.graphicsDeviceName} | {planets.Quality} | {Screen.width}x{Screen.height}");
#if ATLAS_REVIEW
                gameObject.AddComponent<AtlasReview>().Begin(sky, view, planets, hud);
#elif !UNITY_EDITOR
                scripted = Array.IndexOf(Environment.GetCommandLineArgs(), "--benchmark") >= 0;
                if (scripted)
                {
                    StartCoroutine(PerformanceTour.Run(sky, view, planets, hud));
                }
#endif
#if !ATLAS_REVIEW
                if (!scripted)
                {
                    view.StartOpening();
                }
#endif
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                enabled = false;
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
#if ATLAS_REVIEW
            if (Time.captureFramerate > 0)
            {
                dt = 1f / Time.captureFramerate;
            }
            scripted = Time.captureFramerate > 0;
#endif
            if (!scripted && !view.Opening)
            {
                hud.Input();
            }
            if (view.Opening)
            {
                var mouse = Mouse.current;
                bool skip = !scripted && ((mouse != null && (mouse.leftButton.wasPressedThisFrame
                    || mouse.rightButton.wasPressedThisFrame)) || (keyboard != null
                    && (keyboard.spaceKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)));
                view.Fly(dt, skip);
                planets.Update();
                hud.Draw(dt);
                if (!view.Opening)
                {
                    orbits.Draw(hud.Highlight, planets.Quality, hud.Hidden);
                }
                return;
            }
            sky.Time.Tick(dt);
            sky.Update();
            view.Update(dt);
            planets.Update();
            hud.Draw(dt);
            orbits.Draw(hud.Highlight, planets.Quality, hud.Hidden);
        }

        private void OnDestroy()
        {
            if (keyboard != null && hud != null)
            {
                keyboard.onTextInput -= hud.Type;
            }
        }
    }
}
