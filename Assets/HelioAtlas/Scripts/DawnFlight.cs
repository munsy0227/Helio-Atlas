// SPDX-License-Identifier: GPL-3.0-only

using System;
using UnityEngine;

namespace HelioAtlas
{
    public sealed partial class OrbitView
    {
        // A short, accelerated pass above the Korea Strait. Only this shot uses the reference UTC.
        private static readonly DateTime DawnUtc = new DateTime(2026, 7, 15, 18, 51, 0, DateTimeKind.Utc);
        private const float PullStart = 4.5f;
        private const float PullEnd = 6.7f;
        private const float Cut = 7.52f;
        public const float OpeningDuration = 8.9f;
        private DateTime returnUtc;
        private bool restored;
        public bool Opening { get; private set; }
        public float FlightTime { get; private set; }
        public float FadeToBlack => Mathf.Max(1 - Ease(Mathf.Clamp01(FlightTime / .65f)),
            1 - Ease(Mathf.Clamp01(Mathf.Abs(FlightTime - Cut) / .52f)));

        public void StartOpening()
        {
            if (Opening)
            {
                return;
            }
            EarthObserver = false;
            focalDistance = Distance;
            returnUtc = sky.Time.Utc;
            sky.Time.Seek(DawnUtc);
            sky.Update();
            restored = false;
            Target = 3;
            detailZoom = 1;
            progress = 1;
            FlightTime = 0;
            Opening = true;
            Fly(0, false);
        }

        private void RestoreClock()
        {
            if (!restored)
            {
                sky.Time.Seek(returnUtc);
                sky.Update();
                restored = true;
            }
        }

        public void Fly(float dt, bool skip)
        {
            if (!Opening)
            {
                return;
            }
            FlightTime += Mathf.Min(dt, .1f);
            if (skip || FlightTime >= OpeningDuration)
            {
                RestoreClock();
                Opening = false;
                Target = departing = -1;
                goalZoom = overviewZoom;
                camera.fieldOfView = 2 * Mathf.Atan(1 / Distance) * Mathf.Rad2Deg;
                Update(0);
                return;
            }

            float pull = Ease(Mathf.InverseLerp(PullStart, PullEnd, FlightTime));
            float lift = Ease(Mathf.InverseLerp(PullEnd, OpeningDuration, FlightTime));
            if (FlightTime >= Cut)
            {
                RestoreClock();
            }

            // Camera basis and observer position share one physical Sun vector. Banking the
            // sensor leaves the observer on the same 420 km orbit.
            Vector3 sunlight = -Sky.World(sky.True[3]).normalized;
            Vector3 north = sky.Rotation(Catalog.All[3]) * Vector3.up;
            Vector3 right = Quaternion.AngleAxis(49, sunlight) * -Vector3.ProjectOnPlane(north, sunlight).normalized;
            Vector3 up = Vector3.Cross(sunlight, right);
            Quaternion pitch = Quaternion.AngleAxis(116 * pull, right);
            Quaternion orbit = pitch * Quaternion.LookRotation(sunlight, up);
            closeRotation = orbit * Quaternion.AngleAxis(-6, Vector3.forward);
            var earth = Close(3);
            camera.fieldOfView = Mathf.Lerp(35, 2 * Mathf.Atan(1 / Distance) * Mathf.Rad2Deg, pull);
            if (FlightTime < PullEnd)
            {
                double radius = Catalog.All[3].Radius;
                double distance = radius + 420 + (earth.Half * Distance - radius - 420) * pull * pull;
                float horizon = Mathf.Asin((float)(radius / distance)) * Mathf.Rad2Deg;
                float elevation = Mathf.Lerp(-2.2f, 3.8f, Mathf.Clamp01(FlightTime / 4.95f));
                Vector3 forward = orbit * Vector3.forward;
                Vector3 toCenter = Quaternion.AngleAxis((horizon + elevation) * (1 - pull), right) * forward;
                earth.Center += Sky.Ecliptic(forward - toCenter) * distance;
                earth.Half = distance / Distance;
                current = earth;
            }
            else
            {
                current = Interpolate(earth, Overview(), lift);
            }
            ApplyProjection(Mathf.Lerp(.2f, .36f, pull) * current.Detail,
                Mathf.Lerp(-.1f, .2f, pull) * current.Detail);
        }
    }
}
