// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using HelioAtlas;

// Standalone test runner, compiled alongside the actual player implementation.
internal static class Verify
{
    private static void Require(bool passed, string message)
    {
        if (!passed)
        {
            throw new InvalidDataException(message);
        }
    }

    private static DVec ReadVector(BinaryReader reader)
    {
        return new DVec(reader.ReadDouble(), reader.ReadDouble(), reader.ReadDouble());
    }

    private static void CheckKnots(Ephemeris ephemeris, string binary)
    {
        int positions = 0;
        int velocities = 0;
        using var reader = new BinaryReader(File.OpenRead(binary));
        reader.BaseStream.Position = 16;
        for (int index = 1; index < Ephemeris.BodyCount; index++)
        {
            int id = reader.ReadInt32();
            int parent = reader.ReadInt32();
            int hours = reader.ReadInt32();
            int count = reader.ReadInt32();
            for (int n = 0; n < count; n++)
            {
                DVec position = ReadVector(reader);
                DVec velocity = ReadVector(reader);
                if (n < 2 || n > count - 3)
                {
                    continue;
                }

                DVec Relative(double time) =>
                    ephemeris.Position(id, time) - ephemeris.Position(parent, time);

                double day = (n - 2) * hours / 24.0;
                double distance = (Relative(day) - position).Length;
                if (!(distance < 1e-4))
                {
                    throw new InvalidDataException($"Body {id}, knot {n}: {distance} km");
                }
                positions++;
                if (n % 127 == 0 && n < count - 3)
                {
                    const double halfSecond = 0.5 / 86400;
                    DVec difference = Relative(day + halfSecond) - Relative(day - halfSecond);
                    double error = (difference - velocity).Length;
                    Require(error < 1e-4, $"Body {id}, knot {n}: {error} km/s");
                    velocities++;
                }
            }
        }
        Console.WriteLine($"Passed {positions} positions, {velocities} velocity checks.");
    }

    private static void CheckOracle(Ephemeris ephemeris, string csv)
    {
        int count = 0;
        double totalSquared = 0;
        var max = new double[Ephemeris.BodyCount];
        var samples = new int[Ephemeris.BodyCount];
        using var file = File.OpenText(csv);
        file.ReadLine();
        while (!file.EndOfStream)
        {
            string[] fields = file.ReadLine().Split(',');
            int id = int.Parse(fields[0]);
            double day = double.Parse(fields[1]);
            var expected = new DVec(double.Parse(fields[2]), double.Parse(fields[3]),
                double.Parse(fields[4]));
            double error = (ephemeris.Position(id, day) - expected).Length;
            max[id] = Math.Max(error, max[id]);
            samples[id]++;
            totalSquared += error * error;
            count++;
        }
        Console.WriteLine($"{count} Horizons reference vectors, RMS {Math.Sqrt(totalSquared / count):F6} km");
        for (int id = 1; id < max.Length; id++)
        {
            Console.WriteLine($"Body {id,2} max {max[id],10:F6} km");
        }
        for (int id = 1; id < max.Length; id++)
        {
            Require(samples[id] == 281, $"Missing reference vectors for {id}");
            Require(max[id] < 0.025, $"Interpolation tolerance exceeded for {id}");
        }
    }

    private static void CheckTime(Ephemeris ephemeris)
    {
        var random = new Random(136108);
        for (int id = 0; id < Ephemeris.BodyCount; id++)
        {
            DVec start = ephemeris.Position(id, 0);
            DVec end = ephemeris.Position(id, Ephemeris.DayCount);
            Require((start - ephemeris.Position(id, -1)).Length == 0, "Early time");
            Require((end - ephemeris.Position(id, 1e6)).Length == 0, "Late time");
            var days = new double[100];
            var expected = new DVec[days.Length];
            for (int i = 0; i < days.Length; i++)
            {
                days[i] = random.NextDouble() * Ephemeris.DayCount;
            }
            Array.Sort(days);
            for (int i = 0; i < days.Length; i++)
            {
                expected[i] = ephemeris.Position(id, days[i]);
            }
            for (int i = days.Length - 1; i >= 0; i--)
            {
                Require((ephemeris.Position(id, days[i]) - expected[i]).Length == 0,
                    "Reverse playback is not deterministic");
            }
        }
        Console.WriteLine("Passed 3300 reverse playback samples and 66 bounds checks.");
    }

    private static void Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        var timer = Stopwatch.StartNew();
        var ephemeris = new Ephemeris(args[0]);
        Console.WriteLine($"Loaded in {timer.ElapsedMilliseconds} ms");
        CheckTime(ephemeris);
        CheckKnots(ephemeris, args[0]);
        CheckOracle(ephemeris, args[1]);
    }
}
