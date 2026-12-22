using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// What walking, dashes, pushes and shots ask the map. It never changes and holds no match state. The loop puts it into
    /// <see cref="TickData.Terrain"/>. Mirrored questions must get mirrored answers.
    /// </summary>
    public interface ITerrain
    {
        /// <summary>
        /// How far a body gets on the straight way between two points before terrain stops it: <paramref name="to"/> when
        /// nothing is in the way. The answer is always a place where the body may stand, if <paramref name="from"/> is one.
        /// It does not slide along walls.
        /// </summary>
        Vec2 StopOf(Vec2 from, Vec2 to, int bodyRadiusMm);

        /// <summary>
        /// Like <see cref="StopOf"/>, but where terrain is in the way the body slides along it as far as that still brings it
        /// nearer. For heroes who push each other apart.
        /// </summary>
        Vec2 SlideTo(Vec2 from, Vec2 to, int bodyRadiusMm);

        /// <summary>True when a body can go straight from one point to the other. With the same point twice: when it may stand there.</summary>
        bool FitsAlong(Vec2 from, Vec2 to, int bodyRadiusMm);

        /// <summary>
        /// The shortest walk, as <see cref="PathFinder.Find"/> gives it. This is slow, so do not ask for every hero on every tick.
        /// </summary>
        /// <param name="waypoints">Emptied first. The last one is where the walk ends: the goal, or the nearest place to it.</param>
        /// <returns>False when there is no way.</returns>
        bool FindRoute(MapSide side, Vec2 from, Vec2 to, int bodyRadiusMm, List<Vec2> waypoints);

        /// <summary>
        /// True when something ends a shot on its way between two points. <paramref name="time"/> is how far along the way,
        /// on the same scale as <see cref="Sweep.TryHit"/>. Only the center line of the shot counts, not its width.
        /// </summary>
        bool StopsShot(Vec2 from, Vec2 to, out ImpactTime time);
    }

    /// <summary>A map without walls: only its outer edge stops things. What a match gets when nobody gives it a <see cref="MatchMap"/>.</summary>
    public sealed class OpenTerrain : ITerrain
    {
        public static readonly OpenTerrain Instance = new OpenTerrain();

        private OpenTerrain() { }

        public Vec2 StopOf(Vec2 from, Vec2 to, int bodyRadiusMm) =>
            Crossroads.Contains(to) ? to : At(from, to, LastStepInside(from, to));

        public Vec2 SlideTo(Vec2 from, Vec2 to, int bodyRadiusMm) => Crossroads.OntoMap(to);

        public bool FitsAlong(Vec2 from, Vec2 to, int bodyRadiusMm) => Crossroads.Contains(from) && Crossroads.Contains(to);

        public bool FindRoute(MapSide side, Vec2 from, Vec2 to, int bodyRadiusMm, List<Vec2> waypoints)
        {
            waypoints.Clear();
            waypoints.Add(Crossroads.OntoMap(to));
            return true;
        }

        public bool StopsShot(Vec2 from, Vec2 to, out ImpactTime time)
        {
            time = default;
            if (Crossroads.Contains(to)) return false;
            time = new ImpactTime(LastStepInside(from, to));
            return true;
        }

        // The map is a rectangle: once the way has left it, it stays outside. So halving finds the last step inside.
        private static int LastStepInside(Vec2 from, Vec2 to)
        {
            int low = 0, high = ImpactTime.Denominator;
            while (high - low > 1)
            {
                int middle = (low + high) / 2;
                if (Crossroads.Contains(At(from, to, middle))) low = middle;
                else high = middle;
            }
            return low;
        }

        private static Vec2 At(Vec2 from, Vec2 to, int step) => from + new Vec2(
            (int)IntMath.DivRound(((long)to.X - from.X) * step, ImpactTime.Denominator),
            (int)IntMath.DivRound(((long)to.Y - from.Y) * step, ImpactTime.Denominator));
    }
}
