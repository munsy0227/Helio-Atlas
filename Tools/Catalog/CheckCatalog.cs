// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using HelioAtlas;

internal static class CheckCatalog
{
    private const double Rad = Math.PI / 180.0;

    private static void Require(bool success, string detail)
    {
        if (!success)
        {
            throw new Exception(detail);
        }
    }

    private static void CheckSpin(Body body, double day)
    {
        body.Orientation(day, out double ra, out double dec, out double w);
        Require(Math.Abs(ra) < 361 && Math.Abs(dec) <= 90 && w >= 0 && w < 360, body.Name);
        // Even a periodic prime meridian should move smoothly through longitude zero.
        double step = Math.Abs(body.Rotation) / 2400;
        body.Orientation(day + step, out _, out _, out double next);
        double arc = Math.IEEERemainder(next - w, 360);
        Require(Math.Abs(arc - 3.6 * Math.Sign(body.Rotation)) < 0.15, body.Name + " spin");
        body.Orientation(day, out double backRa, out double backDec, out double back);
        Require(ra == backRa && dec == backDec && w == back, body.Name + " rewind");
    }

    private static double FacingError(Body moon, double day, double x, double y, double z)
    {
        // Transform the observed parent direction to equatorial coordinates. The
        // nominal zero meridian of a locked satellite stays near the sub-planet point.
        double epsilon = 23.43929111 * Rad;
        double eqY = y * Math.Cos(epsilon) - z * Math.Sin(epsilon);
        double eqZ = y * Math.Sin(epsilon) + z * Math.Cos(epsilon);
        moon.Orientation(day, out double ra, out double dec, out double w);
        double a = ra * Rad;
        double d = dec * Rad;
        double node = eqY * Math.Cos(a) - x * Math.Sin(a);
        double up = eqZ * Math.Cos(d) - (x * Math.Cos(a) + eqY * Math.Sin(a)) * Math.Sin(d);
        double alongPrime = node * Math.Cos(w * Rad) + up * Math.Sin(w * Rad);
        double distance = Math.Sqrt(x * x + y * y + z * z);
        return Math.Acos(Math.Max(-1, Math.Min(1, alongPrime / distance))) / Rad;
    }

    private static void CheckLockedMoons(string file)
    {
        var positions = new Dictionary<(int, double), double[]>();
        foreach (string row in File.ReadLines(file).Skip(1))
        {
            var cells = row.Split(',').Select(c => double.Parse(c, CultureInfo.InvariantCulture)).ToArray();
            positions.Add(((int)cells[0], cells[1]), cells);
        }

        int samples = 0;
        double maximum = 0;
        var seen = new HashSet<int>();
        foreach (var pair in positions)
        {
            (int id, double day) = pair.Key;
            Body moon = Catalog.All[id];
            // The Horizons file also includes randomly sampled days unique to each ID.
            if (moon.Parent <= 0 || !positions.TryGetValue((moon.Parent, day), out double[] parent))
            {
                continue;
            }
            double[] child = pair.Value;
            double angle = FacingError(moon, day, parent[2] - child[2],
                parent[3] - child[3], parent[4] - child[4]);
            Require(angle < 12, $"{moon.Name} day {day} facing error {angle} degrees");
            seen.Add(id);
            maximum = Math.Max(maximum, angle);
            samples++;
        }
        Require(seen.Count == 17 && samples >= 17 * 264, "Incomplete set of satellites");
        Console.WriteLine($"Checked {samples} locked-moon directions. Max separation {maximum:F4} degrees.");
    }

    public static void Main(string[] args)
    {
        var bodies = Catalog.All;
        Require(bodies.Length == 33 && bodies[0].Parent == -1, "Catalog shape");
        var random = new Random(104);
        for (int i = 0; i < bodies.Length; i++)
        {
            Body body = bodies[i];
            Require(i == body.Id && body.Parent < i && body.Radius > 0 && body.Rotation != 0, body.Name);
            Require(body.Eccentricity >= 0 && body.Eccentricity < 1, body.Name);
            Require(i == 0 || body.Period > 0 && body.SemiMajor > body.Radius, body.Name);
            Require(body.Description.Length > 80 && body.Description.Length <= 170, body.Name);
            CheckSpin(body, 0);
            CheckSpin(body, 5844);
            for (int n = 0; n < 400; n++)
            {
                CheckSpin(body, random.NextDouble() * 5844);
            }
        }
        CheckLockedMoons(args[0]);
        Console.WriteLine("Checked 33 catalog entries and 13266 spin samples.");
    }
}
