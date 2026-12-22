using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// Where a dash comes down when someone stands at its end (ruling R69). The one who dashed makes room, and the others stay: otherwise a dash
    /// could push a foe under a gate or out of the ring. The place is on the line of the dash, so it is one that he could have dashed to: never
    /// behind a wall, and the same on both sides of the map.
    /// </summary>
    internal static class Landings
    {
        /// <summary>More than rounding to whole millimetres can take away.</summary>
        private const int SpareMm = 2;

        /// <param name="bodies">Everyone alive who is not in the middle of a dash. Those who land are moved.</param>
        public static void Resolve(List<HeroState> bodies, ITerrain terrain, int now)
        {
            var standing = bodies.FindAll(h => !Dashes.Landing(h, now).HasValue);
            if (standing.Count == bodies.Count) return;
            // Two who land do not see each other, so it does not matter who is first.
            foreach (var hero in bodies)
            {
                if (!(Dashes.Landing(hero, now) is DashDef dash)) continue;
                Vec2 place = PlaceFor(hero, dash, standing, terrain);
                if (place == hero.Position) continue;
                hero.Position = place;
                hero.MoveRemainder = default;
            }
        }

        private static Vec2 PlaceFor(HeroState hero, DashDef dash, List<HeroState> standing, ITerrain terrain)
        {
            Vec2 end = hero.Position;
            if (IsFree(end, hero, standing)) return end;

            Direction aim = hero.Cast!.Value.Aim;
            int best = 0;
            foreach (var other in standing)
            {
                // The two points of the line where he just does not touch this one any more.
                Vec2 toOther = other.Position - end;
                long along = IntMath.DivRound((long)toOther.X * aim.X + (long)toOther.Y * aim.Y, Direction.Scale);
                long aside = (long)toOther.X * aim.Y - (long)toOther.Y * aim.X;
                aside = IntMath.DivRound(aside, Direction.Scale);
                long reach = hero.Def.RadiusMm + other.Def.RadiusMm, half = reach * reach - aside * aside;
                if (half < 0) continue;
                half = IntMath.Sqrt(half) + SpareMm;
                Consider(along + half);
                Consider(along - half);
            }
            return end + aim.Offset(best);

            void Consider(long way)
            {
                long distance = System.Math.Abs(way), shortest = System.Math.Abs(best);
                if (distance > dash.DistanceMm || (best != 0 && (distance > shortest || (distance == shortest && way < best)))) return;
                Vec2 place = end + aim.Offset((int)way);
                if (IsFree(place, hero, standing) && terrain.FitsAlong(end, place, hero.Def.RadiusMm)) best = (int)way;
            }
        }

        private static bool IsFree(Vec2 place, HeroState hero, List<HeroState> standing)
        {
            foreach (var other in standing)
                if (Separation.Overlap(place, other.Position, hero.Def.RadiusMm + other.Def.RadiusMm)) return false;
            return true;
        }
    }
}
