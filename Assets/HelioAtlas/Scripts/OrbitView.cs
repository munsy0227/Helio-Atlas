// SPDX-License-Identifier: GPL-3.0-only

using System;
using UnityEngine;

namespace HelioAtlas
{
    public sealed partial class OrbitView
    {
        public const float Duration = 2.5f;
        private const float Distance = 4.6f;
        private const float ClipLimit = 3200;
        private readonly Sky sky;
        private readonly Camera camera;
        private Pose current;
        private Pose start;
        private Quaternion homeRotation = Quaternion.Euler(38, 64, 0);
        private Quaternion closeRotation;
        private float overviewZoom = 1;
        private float detailZoom = 1;
        private float goalZoom = 1;
        private int departing = -1;
        private Quaternion freeMoonRotation;
        private float focalDistance = Distance;
        public bool EarthObserver { get; private set; }
        public bool TrackingMoon => EarthObserver && !Moving;
        private float progress = 1;
        public int Target { get; private set; } = -1;
        public bool RealScale { get; private set; }
        public float Detail => current.Detail;
        public bool Moving => progress < 1;
        public float Phase => progress;
        public Camera Camera => camera;
        public float ChartMix => current.Mix;
        public Vector2 UnitsPerAu => new Vector2((float)((1 - current.Mix) * Sky.AU / current.Half),
            (float)(current.Mix * Sky.AU / current.ChartHalf));
        public float Magnification => 1 / overviewZoom;

        private struct Pose
        {
            public DVec Center;
            public DVec ChartCenter;
            public double Half;
            public double ChartHalf;
            public Quaternion Rotation;
            public float Mix;
            public float Detail;
        }

        public OrbitView(Sky sky, Camera camera)
        {
            this.sky = sky;
            this.camera = camera;
            camera.nearClipPlane = .008f;
            camera.farClipPlane = 5000;
            camera.fieldOfView = 2 * Mathf.Atan(1 / Distance) * Mathf.Rad2Deg;
            current = Overview();
            Update(0);
        }

        private Pose Overview()
        {
            float fit = Mathf.Max(1, 1.74f / camera.aspect);
            return new Pose
            {
                Rotation = homeRotation,
                Half = 30 * Sky.AU * overviewZoom * fit,
                ChartHalf = 6.62 * Sky.AU * overviewZoom * fit,
                Mix = RealScale ? 0 : 1
            };
        }

        private Pose Close(int id)
        {
            // Size against both screen axes, with additional space for non-spherical silhouettes.
            double span = id switch
            {
                6 => 2.69, 7 => 2.14, 5 => 1.09, 8 => 2.66, 12 => 1.55,
                15 or 16 => 1.3, 31 => 1.71, 32 => 1.66, _ => 1
            };
            double fraction = Math.Min(.75, .46 * camera.aspect);
            double scale = Math.Sqrt(1 / (fraction * fraction) + 1 / (Distance * Distance)) * span * detailZoom;
            return new Pose
            {
                Center = sky.True[id],
                ChartCenter = sky.Chart[id],
                Rotation = closeRotation,
                Half = Catalog.All[id].Radius * scale,
                ChartHalf = sky.ChartRadius[id] * scale,
                Detail = 1
            };
        }

        public void Select(int id)
        {
            if (id == Target || id < -1 || id >= Catalog.All.Length)
            {
                return;
            }
            EarthObserver = false;
            departing = Target;
            start = current;
            progress = 0;
            Target = id;
            if (id == -1)
            {
                goalZoom = overviewZoom;
                return;
            }
            detailZoom = goalZoom = 1;
            Vector3 light = id == 0 ? Vector3.back : -Sky.World(sky.True[id]).normalized;
            Vector3 view = Quaternion.AngleAxis(id == 3 ? -69f : -58f, Vector3.up) * light;
            view = (view - .22f * Vector3.up).normalized;
            if (id == 6 || id == 7 || id == 8 || id == 5)
            {
                Vector3 pole = Sky.Pole(Catalog.All[id]) * Vector3.up;
                float sin = Vector3.Dot(view, pole);
                if (Mathf.Abs(sin) < .37f)
                {
                    view = (view + pole * (.48f * Mathf.Sign(sin) - sin)).normalized;
                }
            }
            closeRotation = Quaternion.LookRotation(-view, Vector3.up);
        }

        public void ToggleMoonObserver()
        {
            if (Target != 14 || Opening)
            {
                return;
            }
            if (EarthObserver)
            {
                closeRotation = freeMoonRotation;
            }
            else
            {
                freeMoonRotation = closeRotation;
            }
            EarthObserver = !EarthObserver;
            detailZoom = goalZoom = 1;
        }

        private void AimFromEarth()
        {
            // Reproduce the Earth-centre angular diameter by changing only the lens.
            // Even at a narrow field of view we keep precise camera-relative positions.
            DVec line = sky.True[14] - sky.True[3];
            Vector3 north = sky.Rotation(Catalog.All[3]) * Vector3.up;
            closeRotation = Quaternion.LookRotation(Sky.World(line).normalized, north);
            double distance = line.Length / Catalog.All[14].Radius;
            focalDistance = (float)(Math.Sqrt(distance * distance - 1) * Math.Min(.75,.46 * camera.aspect) / detailZoom);
            current.Half = line.Length / focalDistance;
            current.Rotation = closeRotation;
        }

        public void FaceSun()
        {
            EarthObserver = false;
            sky.Update();
            closeRotation = Quaternion.LookRotation(Sky.World(sky.True[Target]).normalized, Vector3.up);
            detailZoom = goalZoom = 1;
        }

        public void ToggleScale()
        {
            RealScale = !RealScale;
            if (!RealScale && overviewZoom < .13f)
            {
                overviewZoom = .13f;
                if (Target < 0)
                {
                    goalZoom = overviewZoom;
                }
            }
            if (Target < 0)
            {
                start = current;
                departing = -1;
                progress = 0;
            }
        }

        public void Orbit(Vector2 delta)
        {
            if (Moving)
            {
                return;
            }
            EarthObserver = false;
            var q = Target < 0 ? homeRotation : closeRotation;
            float pitch = Mathf.DeltaAngle(0, q.eulerAngles.x);
            q = Quaternion.Euler(Mathf.Clamp(pitch + delta.y, -89.9f, 89.9f), q.eulerAngles.y + delta.x, 0);
            if (Target < 0)
            {
                homeRotation = q;
            }
            else
            {
                closeRotation = q;
            }
        }

        public void Zoom(float steps)
        {
            goalZoom = Mathf.Clamp(goalZoom * Mathf.Pow(.84f, steps),
                Target >= 0 ? .235f : RealScale ? .00025f : .13f, EarthObserver ? 20 : Target >= 0 ? 500 : 3.4f);
        }

        public void Reset()
        {
            overviewZoom = goalZoom = 1;
            homeRotation = Quaternion.Euler(38, 64, 0);
            if (Target >= 0)
            {
                Select(-1);
            }
        }

        private static float Ease(float x) => x * x * (3 - 2 * x);

        private static double BlendSize(double a, double b, double t)
        {
            // Ease the apparent diameter as well as camera distance across astronomical scales.
            double amount = a > b ? t : 1 - t;
            double zoom = Math.Clamp((amount - .17) / .58, 0, 1);
            double weight = zoom * zoom * (3 - 2 * zoom);
            double geometric = Math.Log(a) + t * Math.Log(b / a);
            double inverseRoot = (1 - t) / Math.Sqrt(a) + t / Math.Sqrt(b);
            return Math.Exp((1 - weight) * geometric - 2 * weight * Math.Log(inverseRoot));
        }

        private static DVec Centered(DVec from, DVec to, double a, double b, double h, double t)
        {
            if (a > b)
            {
                return to + (from - to) * ((1 - t) * h / a);
            }
            return from + (to - from) * (t * h / b);
        }

        private static Pose Interpolate(Pose a, Pose b, float t)
        {
            double h = BlendSize(a.Half, b.Half, t);
            double m = BlendSize(a.ChartHalf, b.ChartHalf, t);
            return new Pose
            {
                Half = h,
                ChartHalf = m,
                Center = Centered(a.Center, b.Center, a.Half, b.Half, h, t),
                ChartCenter = Centered(a.ChartCenter, b.ChartCenter, a.ChartHalf, b.ChartHalf, m, t),
                Mix = Mathf.Lerp(a.Mix, b.Mix, t),
                Detail = Mathf.Lerp(a.Detail, b.Detail, t),
                Rotation = Quaternion.Slerp(a.Rotation, b.Rotation, t)
            };
        }

        private Pose Transfer(Pose end)
        {
            // Frame both endpoints. A planet and its moons never leave their local system.
            double distance = (end.Center - start.Center).Length;
            double chartDistance = (end.ChartCenter - start.ChartCenter).Length;
            bool local = distance < .025 * Sky.AU;
            var rotation = Quaternion.Slerp(start.Rotation, end.Rotation, .5f);
            return new Pose
            {
                Center = (start.Center + end.Center) * .5,
                ChartCenter = (start.ChartCenter + end.ChartCenter) * .5,
                Half = .73 * distance + Math.Max(start.Half, end.Half),
                ChartHalf = .73 * chartDistance + Math.Max(start.ChartHalf, end.ChartHalf),
                Mix = local || RealScale ? 0 : 1,
                Detail = local ? .47f : .12f,
                Rotation = local ? rotation : Quaternion.Slerp(rotation, homeRotation, .62f)
            };
        }

        public void Update(float dt)
        {
            bool switchingScale = departing < 0 && Target < 0;
            progress = Mathf.Min(1, progress + dt / (switchingScale ? .7f : Duration));
            float catchUp = 1 - Mathf.Exp(-dt * 12);
            if (Target >= 0)
            {
                detailZoom = Mathf.Lerp(detailZoom, goalZoom, catchUp);
            }
            else
            {
                overviewZoom = Mathf.Lerp(overviewZoom, goalZoom, catchUp);
            }

            Pose home = Overview();
            Pose end = Target >= 0 ? Close(Target) : home;
            if (!Moving)
            {
                current = end;
            }
            else
            {
                if (departing >= 0 && start.Detail > .9999f)
                {
                    start.Center = sky.True[departing];
                    start.ChartCenter = sky.Chart[departing];
                }
                if (departing >= 0 && Target >= 0)
                {
                    Pose transfer = Transfer(end);
                    current = progress < .45f
                        ? Interpolate(start, transfer, Ease(progress / .45f))
                        : Interpolate(transfer, end, Ease((progress - .45f) / .55f));
                }
                else
                {
                    current = Interpolate(start, end, Ease(progress));
                }
            }

            focalDistance = Distance;
            if (TrackingMoon)
            {
                AimFromEarth();
            }
            camera.fieldOfView = 2 * Mathf.Atan(1 / focalDistance) * Mathf.Rad2Deg;
            ApplyProjection(.36f * current.Detail, .20f * current.Detail);
        }

        private void ApplyProjection(float horizontal, float vertical)
        {
            camera.transform.rotation = current.Rotation;
            var projection = Matrix4x4.Perspective(camera.fieldOfView, camera.aspect,
                camera.nearClipPlane, camera.farClipPlane);
            projection.m02 = horizontal;
            projection.m12 = vertical;
            camera.projectionMatrix = projection;
        }

        public Vector3 Project(DVec physical, DVec chart)
        {
            Vector3 p = Sky.World((physical - current.Center) * ((1 - current.Mix) / current.Half));
            p += Sky.World((chart - current.ChartCenter) * (current.Mix / current.ChartHalf));
            return p + camera.transform.forward * focalDistance;
        }

        public void Location(int id, out Vector3 p, out float radius)
        {
            p = Project(sky.True[id], sky.Chart[id]);
            radius = (float)(Catalog.All[id].Radius * (1 - current.Mix) / current.Half
                + sky.ChartRadius[id] * current.Mix / current.ChartHalf);
            float clip = Mathf.Max(1, p.magnitude / ClipLimit);
            p /= clip;
            radius /= clip;
        }
    }
}
