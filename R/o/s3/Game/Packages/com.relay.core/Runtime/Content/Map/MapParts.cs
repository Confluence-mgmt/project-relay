using System;
using System.Collections.Generic;
using Relay.Sim;

namespace Relay.Content
{
    /// <summary>One of the two roads. 0 is neither, so a forgotten value throws.</summary>
    public enum Lane
    {
        Upper = 1,
        Lower = 2,
    }

    /// <summary>Which gates have fallen. Add them together: <c>FallenGates.BlueUpper | FallenGates.RedUpper</c>.</summary>
    [Flags]
    public enum FallenGates
    {
        None = 0,
        BlueUpper = 1,
        BlueLower = 2,
        RedUpper = 4,
        RedLower = 8,
        All = BlueUpper | BlueLower | RedUpper | RedLower,
    }

    /// <summary>A round area. Its edge belongs to it.</summary>
    public readonly struct MapDisc
    {
        public readonly Vec2 Center;
        public readonly int RadiusMm;

        public MapDisc(Vec2 center, int radiusMm)
        {
            Center = center;
            RadiusMm = radiusMm;
        }

        public bool Contains(Vec2 point) => (point - Center).LengthSquared <= (long)RadiusMm * RadiusMm;
    }

    /// <summary>A strip of ground along a centre line, with round corners and round ends.</summary>
    public sealed class MapPath
    {
        internal MapPath(int widthMm, params Vec2[] points)
        {
            WidthMm = widthMm;
            Points = Array.AsReadOnly(points);
        }

        public int WidthMm { get; }

        /// <summary>The centre line.</summary>
        public IReadOnlyList<Vec2> Points { get; }

        /// <summary>True on the strip, edge included. Exact.</summary>
        public bool Contains(Vec2 point)
        {
            for (int i = 1; i < Points.Count; i++)
                if (IsNear(point, Points[i - 1], Points[i], WidthMm / 2)) return true;
            return false;
        }

        private static bool IsNear(Vec2 point, Vec2 a, Vec2 b, int distance)
        {
            Vec2 line = b - a, offset = point - a;
            long along = Vec2.Dot(offset, line), squared = (long)distance * distance;
            if (along <= 0) return offset.LengthSquared <= squared;
            if (along >= line.LengthSquared) return (point - b).LengthSquared <= squared;
            // |cross| <= root of n, for whole numbers, is |cross| <= the root rounded down. Squaring cross could overflow.
            long cross = (long)line.X * offset.Y - (long)line.Y * offset.X;
            return Math.Abs(cross) <= IntMath.Sqrt(squared * line.LengthSquared);
        }
    }

    public sealed class MapGate
    {
        internal MapGate(Team team, Lane lane, FallenGates flag, MapDisc footprint)
        {
            Team = team;
            Lane = lane;
            Flag = flag;
            Footprint = footprint;
        }

        public Team Team { get; }
        public Lane Lane { get; }

        /// <summary>This gate in a <see cref="FallenGates"/> set.</summary>
        public FallenGates Flag { get; }

        public MapDisc Footprint { get; }
    }

    public sealed class MapCamp
    {
        public const int ClearingRadiusMm = 5_000, LeashRadiusMm = 7_000;

        internal MapCamp(Team half, int number, Vec2 home)
        {
            Half = half;
            Number = number;
            Home = home;
        }

        /// <summary>Whose half of the map it is on. Either team may take it.</summary>
        public Team Half { get; }

        /// <summary>1 Fang (north), 2 Shell (middle), 3 Ember (south).</summary>
        public int Number { get; }

        public Vec2 Home { get; }
    }
}
