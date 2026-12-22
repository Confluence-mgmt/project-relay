using System;

namespace Relay.Sim
{
    /// <summary>The map numbers Phase 1 needs (SPEC section 06): the outer edge and the starting spots.</summary>
    public static class Crossroads
    {
        /// <summary>The map runs from minus this to plus this along x.</summary>
        public const int HalfWidthMm = 72_000;

        /// <summary>The map runs from minus this to plus this along y.</summary>
        public const int HalfHeightMm = 40_000;

        /// <summary>
        /// True inside the map, edge included. Hero centers are tested, not their outlines,
        /// so every point a player may click is a point a hero can stand on.
        /// </summary>
        public static bool Contains(Vec2 point) =>
            point.X >= -HalfWidthMm && point.X <= HalfWidthMm && point.Y >= -HalfHeightMm && point.Y <= HalfHeightMm;

        /// <summary>The nearest point inside the map.</summary>
        internal static Vec2 OntoMap(Vec2 point) => new Vec2(
            Math.Clamp(point.X, -HalfWidthMm, HalfWidthMm), Math.Clamp(point.Y, -HalfHeightMm, HalfHeightMm));

        /// <summary>Solo, jungle, carry from north to south. Red mirrors x.</summary>
        internal static Vec2 SpawnOf(int seat)
        {
            int lane = seat % (WorldState.SeatCount / 2);
            return new Vec2(TeamOf(seat) == Team.Blue ? -68_000 : 68_000, 2_000 - 2_000 * lane);
        }

        internal static Team TeamOf(int seat)
        {
            if (seat < 0 || seat >= WorldState.SeatCount) throw new ArgumentOutOfRangeException(nameof(seat));
            return seat < WorldState.SeatCount / 2 ? Team.Blue : Team.Red;
        }

        /// <summary>Toward the middle of the map.</summary>
        internal static Direction StartFacingOf(int seat) => Direction.From(new Vec2(TeamOf(seat) == Team.Blue ? 1 : -1, 0));
    }
}
