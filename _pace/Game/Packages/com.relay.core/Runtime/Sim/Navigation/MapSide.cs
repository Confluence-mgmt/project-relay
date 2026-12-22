using System;

namespace Relay.Sim
{
    /// <summary>
    /// The side of the map a walker belongs to. It settles what is otherwise equal, so that both sides walk exactly mirrored
    /// routes (ruling R15): west goes north first, then clockwise, and east goes north first, then counter-clockwise.
    /// 0 is no side, so a forgotten value throws.
    /// </summary>
    public enum MapSide
    {
        West = 1,
        East = 2,
    }

    public static class MapSides
    {
        /// <summary>Blue is west, red is east.</summary>
        public static MapSide Of(Team team) => team switch
        {
            Team.Blue => MapSide.West,
            Team.Red => MapSide.East,
            _ => throw new ArgumentOutOfRangeException(nameof(team)),
        };

        internal static bool IsEast(MapSide side) => side switch
        {
            MapSide.West => false,
            MapSide.East => true,
            _ => throw new ArgumentOutOfRangeException(nameof(side)),
        };
    }
}
