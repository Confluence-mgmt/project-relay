using System;

namespace Relay.Sim
{
    /// <summary>What every ground with something solid on it answers in the same way, once it can say <see cref="ITerrain.FitsAlong"/>.</summary>
    internal static class Steps
    {
        /// <summary>Halving, down to a millimetre. It always ends on a place that the body can get to in a clear line, or where it started.</summary>
        public static Vec2 StopOf(ITerrain terrain, Vec2 from, Vec2 to, int bodyRadiusMm)
        {
            if (terrain.FitsAlong(from, to, bodyRadiusMm)) return to;
            Vec2 way = to - from;
            int low = 0, high = Math.Max(Math.Abs(way.X), Math.Abs(way.Y));
            int parts = high;
            while (high - low > 1)
            {
                int middle = low + (high - low) / 2;
                if (terrain.FitsAlong(from, At(middle), bodyRadiusMm)) low = middle;
                else high = middle;
            }
            return low == 0 ? from : At(low);

            Vec2 At(int part) => from + new Vec2((int)IntMath.DivRound((long)way.X * part, parts), (int)IntMath.DivRound((long)way.Y * part, parts));
        }

        /// <summary>
        /// As far as <see cref="StopOf"/>, and from there off to the side in each of a few directions, as far as that goes the wanted way. The walls of the map run
        /// along x and y, but around their corners a round body can need any angle. A rampart stands at any angle, so along it is one more direction.
        /// </summary>
        public static Vec2 SlideTo(ITerrain terrain, Vec2 from, Vec2 to, int bodyRadiusMm, Rampart[] ramparts)
        {
            Vec2 stop = StopOf(terrain, from, to, bodyRadiusMm);
            if (stop == to) return to;
            Vec2 rest = to - stop, best = stop;
            for (int x = -2; x <= 2; x++)
                for (int y = -2; y <= 2; y++)
                    if (Math.Max(Math.Abs(x), Math.Abs(y)) == 2) Try(new Vec2(x, y), default);
            foreach (var rampart in ramparts)
            {
                // Two millimetres off, or the rounding of a slanted way would touch it.
                Vec2 off = rampart.Aim.Offset(rampart.Seen(stop).Y < 0 ? -2 : 2);
                Direction along = rampart.Along;
                Try(new Vec2(along.X, along.Y), off);
                Try(new Vec2(-along.X, -along.Y), off);
            }
            return best;

            void Try(Vec2 side, Vec2 off)
            {
                long along = Vec2.Dot(rest, side);
                if (along <= 0) return;
                var end = stop + off + new Vec2((int)IntMath.DivRound(side.X * along, side.LengthSquared), (int)IntMath.DivRound(side.Y * along, side.LengthSquared));
                if (!IsBetter(end, best, to)) return; // then no place before it is better either
                Vec2 place = StopOf(terrain, stop, end, bodyRadiusMm);
                if (IsBetter(place, best, to)) best = place;
            }
        }

        /// <summary>
        /// Nearer to the wanted place. Of two that are equally near the northern one, then the one nearer to the middle of the map,
        /// so the answer on the other side of the map is the mirrored one.
        /// </summary>
        private static bool IsBetter(Vec2 place, Vec2 best, Vec2 wanted)
        {
            long distance = (wanted - place).LengthSquared, bestDistance = (wanted - best).LengthSquared;
            if (distance != bestDistance) return distance < bestDistance;
            return place.Y != best.Y ? place.Y > best.Y : Math.Abs(place.X) < Math.Abs(best.X);
        }
    }
}
