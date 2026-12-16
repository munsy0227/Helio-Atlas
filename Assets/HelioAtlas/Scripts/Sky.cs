// SPDX-License-Identifier: GPL-3.0-only

using System;
using UnityEngine;

namespace HelioAtlas
{
    public sealed class AtlasTime
    {
        public static readonly DateTime Epoch = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        public static readonly DateTime Last = new DateTime(2035, 12, 31, 23, 59, 59, DateTimeKind.Utc);
        public static readonly double End = (Last - Epoch).TotalDays;
        public static readonly double[] Rates = { 1, 60, 3600, 21600, 86400, 604800, 2592000, 31557600 };
        public static readonly string[] Labels = { "실시간", "1분 / 초", "1시간 / 초", "6시간 / 초", "1일 / 초", "7일 / 초", "30일 / 초", "1년 / 초" };

        public double Day { get; private set; }
        public int Rate = 2;
        public int Direction = 1;
        public bool Paused;
        public DateTime Utc => Epoch.AddDays(Day);

        public AtlasTime()
        {
            Seek(DateTime.UtcNow);
        }

        public void Seek(DateTime utc)
        {
            Day = Math.Clamp((utc - Epoch).TotalDays, 0, End);
        }

        public void Tick(double seconds)
        {
            if (Paused)
            {
                return;
            }
            Day += Direction * Rates[Rate] * seconds / 86400;
            if (Day < 0 || Day > End)
            {
                Day = Math.Clamp(Day, 0, End);
                Paused = true;
            }
        }
    }

    // World positions stay in double precision until expressed relative to the camera.
    public sealed class Sky
    {
        public const double AU = 149597870.7;
        public readonly Ephemeris Data = new Ephemeris();
        public readonly AtlasTime Time = new AtlasTime();
        public readonly DVec[] True = new DVec[Catalog.All.Length];
        public readonly DVec[] Chart = new DVec[Catalog.All.Length];
        public readonly double[] ChartRadius = new double[Catalog.All.Length];

        public Sky()
        {
            foreach (Body body in Catalog.All)
            {
                ChartRadius[body.Id] = AU * (body.Id == 0 ? 0.52 :
                    body.Id <= 8 ? Math.Clamp(0.143 * Math.Pow(body.Radius / 6371, 0.38), 0.095, 0.36) :
                    body.Parent > 0 ? Math.Clamp(body.Radius / Catalog.All[body.Parent].Radius * 0.16, 0.018, 0.052) :
                    body.Id >= 31 ? 0.043 : 0.071);
            }
            Update();
        }

        public void Update()
        {
            foreach (Body body in Catalog.All)
            {
                int i = body.Id;
                True[i] = Data.Position(i, Time.Day);
                if (body.Parent < 1)
                {
                    Chart[i] = Compress(True[i]);
                }
                else
                {
                    DVec delta = True[i] - True[body.Parent];
                    Chart[i] = Chart[body.Parent] + delta * MoonScale(body);
                }
            }
        }

        // Fraction of the lunar disc on the sunlit hemisphere as seen from Earth's centre.
        // Earth's shadow during a lunar eclipse is evaluated separately in the surface shader.
        public float IlluminatedMoon
        {
            get
            {
                var toObserver = World(True[3] - True[14]).normalized;
                var toSun = -World(True[14]).normalized;
                return Mathf.Clamp01(.5f + .5f * Vector3.Dot(toObserver,toSun));
            }
        }

        public static DVec Compress(DVec p)
        {
            double r = p.Length;
            return r > 0 ? p * (1.94 * AU * Math.Log(1 + 4.15 * r / AU) / r) : p;
        }

        public double MoonScale(Body body)
        {
            double ratio = body.SemiMajor / Catalog.All[body.Parent].Radius;
            return ChartRadius[body.Parent] * (1.65 + .56 * Math.Log(ratio)) / body.SemiMajor;
        }

        public static Vector3 World(DVec v)
        {
            return new Vector3((float)v.x, (float)v.z, (float)v.y);
        }

        public static DVec Ecliptic(Vector3 v)
        {
            return new DVec(v.x, v.z, v.y);
        }

        public static Quaternion Pole(Body body) => Equator(body.AxisRA, body.AxisDec);

        private static Quaternion Equator(double rightAscension, double declination)
        {
            float ra = (float)rightAscension * Mathf.Deg2Rad;
            float dec = (float)declination * Mathf.Deg2Rad;
            Vector3 pole = new Vector3(Mathf.Cos(dec) * Mathf.Cos(ra), Mathf.Sin(dec), Mathf.Cos(dec) * Mathf.Sin(ra));
            Vector3 node = new Vector3(-Mathf.Sin(ra), 0, Mathf.Cos(ra));
            return Quaternion.AngleAxis(23.43929f, Vector3.right) * Quaternion.LookRotation(Vector3.Cross(node, pole), pole);
        }

        public Quaternion Rotation(Body body)
        {
            body.Orientation(Time.Day, out double ra, out double dec, out double deg);
            return Equator(ra, dec) * Quaternion.AngleAxis((float)(-deg % 360), Vector3.up);
        }
    }
}
