namespace Relay.Sim
{
    /// <summary>
    /// What dashes, pushes and shots ask the map. It never changes and holds no match state. The loop puts it into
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
        /// True when something ends a shot on its way between two points. <paramref name="time"/> is how far along the way,
        /// on the same scale as <see cref="Sweep.TryHit"/>. Only the center line of the shot counts, not its width.
        /// </summary>
        bool StopsShot(Vec2 from, Vec2 to, out ImpactTime time);
    }

    /// <summary>A map without walls: only its outer edge stops things. Used until heroes walk the real map (T-028).</summary>
    public sealed class OpenTerrain : ITerrain
    {
        public static readonly OpenTerrain Instance = new OpenTerrain();

        private OpenTerrain() { }

        public Vec2 StopOf(Vec2 from, Vec2 to, int bodyRadiusMm) =>
            Crossroads.Contains(to) ? to : At(from, to, LastStepInside(from, to));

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
