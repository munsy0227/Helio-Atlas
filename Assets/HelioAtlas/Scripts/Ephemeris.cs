// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace HelioAtlas
{
    public readonly struct DVec
    {
        public readonly double x;
        public readonly double y;
        public readonly double z;

        public DVec(double x, double y, double z)
        {
            this.x = x;
            this.y = y;
            this.z = z;
        }

        public double Length => Math.Sqrt(x * x + y * y + z * z);

        public static DVec operator +(DVec a, DVec b) =>
            new DVec(a.x + b.x, a.y + b.y, a.z + b.z);

        public static DVec operator -(DVec a, DVec b) =>
            new DVec(a.x - b.x, a.y - b.y, a.z - b.z);

        public static DVec operator *(DVec a, double scale) =>
            new DVec(a.x * scale, a.y * scale, a.z * scale);

        public static DVec operator *(double scale, DVec a) => a * scale;
    }

    /// <summary>Geometric heliocentric J2000 ecliptic positions in kilometres.</summary>
    public sealed class Ephemeris
    {
        public const int DayCount = 5844;
        public const int BodyCount = 33;

        private readonly Track[] tracks = new Track[BodyCount];

        public Ephemeris() : this(Path.Combine(Application.streamingAssetsPath,
            "Ephemeris", "horizons.bin"))
        {
        }

        internal Ephemeris(string path)
        {
            using var file = new FileStream(path, FileMode.Open, FileAccess.Read,
                FileShare.Read, 65536, FileOptions.SequentialScan);
            using var reader = new BinaryReader(file);
            if (Encoding.ASCII.GetString(reader.ReadBytes(8)) != "HELIOV01"
                || reader.ReadInt32() != DayCount || reader.ReadInt32() != BodyCount - 1)
            {
                throw new InvalidDataException("Unsupported Helio Atlas ephemeris.");
            }

            for (int id = 1; id < BodyCount; id++)
            {
                tracks[id] = new Track(reader, id);
            }
            if (file.Position != file.Length)
            {
                throw new InvalidDataException("Unexpected ephemeris data.");
            }
        }

        /// <param name="id">Atlas catalogue index. The Sun is index zero.</param>
        /// <param name="day">UTC days since 2020-01-01, clamped at the data limits.</param>
        public DVec Position(int id, double day)
        {
            if ((uint)id >= BodyCount)
            {
                throw new ArgumentOutOfRangeException(nameof(id));
            }
            if (double.IsNaN(day) || double.IsInfinity(day))
            {
                throw new ArgumentOutOfRangeException(nameof(day));
            }

            day = Math.Clamp(day, 0.0, DayCount);
            DVec result = default;
            while (id != 0)
            {
                Track track = tracks[id];
                result += track.Sample(day);
                id = track.Parent;
            }
            return result;
        }

        private readonly struct State
        {
            public readonly DVec Position;
            public readonly DVec Velocity;

            public State(BinaryReader reader)
            {
                Position = new DVec(reader.ReadDouble(), reader.ReadDouble(), reader.ReadDouble());
                Velocity = new DVec(reader.ReadDouble(), reader.ReadDouble(), reader.ReadDouble());
            }
        }

        private sealed class Track
        {
            private static readonly double[] Denominators = { -120, 24, -12, 12, -24, 120 };
            private static readonly double[] Slopes =
            {
                -137.0 / 60, -13.0 / 12, -1.0 / 3, 1.0 / 3, 13.0 / 12, 137.0 / 60
            };

            public readonly int Parent;
            private readonly int hours;
            private readonly State[] states;

            public Track(BinaryReader reader, int id)
            {
                int index = reader.ReadInt32();
                Parent = reader.ReadInt32();
                hours = reader.ReadInt32();
                int count = reader.ReadInt32();
                if (index != id || Parent < 0 || Parent >= id || hours < 1 || hours > 48
                    || DayCount * 24 % hours != 0 || count != DayCount * 24 / hours + 5)
                {
                    throw new InvalidDataException($"Invalid ephemeris track {id}.");
                }
                states = new State[count];
                for (int i = 0; i < count; i++)
                {
                    states[i] = new State(reader);
                }
            }

            public DVec Sample(double day)
            {
                // Two extra states at each end keep the active interval between nodes 2 and 3.
                double step = day * 24 / hours;
                int start = Math.Min((int)step, states.Length - 6);
                double t = step - start + 2;
                if (t == 2 || t == 3)
                {
                    return states[start + (int)t].Position;
                }

                // Six-node Hermite interpolation using measured positions AND velocities.
                // Each Lagrange basis is squared, so the two endpoint tangents agree.
                double product = t * (t - 1) * (t - 2) * (t - 3) * (t - 4) * (t - 5);
                double seconds = hours * 3600.0;
                DVec result = default;
                for (int i = 0; i < 6; i++)
                {
                    double offset = t - i;
                    double basis = product / (offset * Denominators[i]);
                    double weight = basis * basis;
                    ref readonly State node = ref states[start + i];
                    result += node.Position * (weight * (1 - 2 * offset * Slopes[i]))
                        + node.Velocity * (weight * offset * seconds);
                }
                return result;
            }
        }
    }
}
