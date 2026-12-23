using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// How a camp walks. Around walls like a hero, but nobody stands in its way: it walks through heroes, minions and other camps, or
    /// one who stands on its home could keep it out for ever, and nothing hurts it on the way there.
    /// </summary>
    internal static class CampMarch
    {
        /// <summary>Walking counts in thirtieths of a millimetre, so a speed in mm per second is a whole number per tick.</summary>
        private const int StepsPerMm = Simulation.TicksPerSecond;

        /// <summary>From one search to the next. Whoever it follows moves on every tick, and in between it goes on along the old way.</summary>
        private const int TicksBetweenSearches = 5;

        /// <param name="turns">Working memory.</param>
        public static void Walk(ref Camp camp, CampWalk walk, ITerrain terrain, int now, List<Vec2> turns)
        {
            camp.Path = FindWay(camp, walk.Goal, terrain, now, turns);
            if (camp.Path.Route is Vec2[] route) camp.Path = Follow(ref camp, route, walk.MmPerSec, terrain);
        }

        /// <summary>Its path, now with a way to this goal from where it is. Without one when there is none, or while it may not search yet.</summary>
        private static CampPath FindWay(in Camp camp, Vec2 goal, ITerrain terrain, int now, List<Vec2> turns)
        {
            var path = camp.Path;
            if (terrain.FitsAlong(camp.Place, goal, Camp.RadiusMm))
            {
                // One leg, and not a new array for it on every tick.
                if (path.Route?.Length == 1) path.Route[0] = goal;
                else path.Route = new[] { goal };
                path.RouteGoal = goal;
                return path;
            }
            bool isClear = path.Route != null && terrain.FitsAlong(camp.Place, path.Route[0], Camp.RadiusMm);
            if (isClear && path.RouteGoal == goal || now < path.NextSearchTick) return path;

            // The half its home is on settles what is equal, so that both halves are mirrored.
            var side = camp.State.Home.X < 0 ? MapSide.West : MapSide.East;
            path.Route = terrain.FindRoute(side, camp.Place, goal, Camp.RadiusMm, turns) ? turns.ToArray() : null;
            path.RouteGoal = goal;
            path.NextSearchTick = now + TicksBetweenSearches;
            return path;
        }

        /// <summary>One tick along the route, at full speed also around its turns.</summary>
        private static CampPath Follow(ref Camp camp, Vec2[] route, int mmPerSec, ITerrain terrain)
        {
            Vec2 from = camp.Place;
            var exact = new Vec2(from.X * StepsPerMm + camp.MoveRemainder.X, from.Y * StepsPerMm + camp.MoveRemainder.Y);
            long left = mmPerSec;
            int turn = 0;
            while (true)
            {
                Vec2 way = new Vec2(route[turn].X * StepsPerMm, route[turn].Y * StepsPerMm) - exact;
                if (Direction.TryFrom(way, out Direction direction))
                {
                    camp.Facing = direction;
                    if (way.LengthSquared > left * left)
                    {
                        exact += direction.Offset((int)left);
                        break;
                    }
                    exact += way;
                    left -= way.Length;
                }
                if (turn == route.Length - 1) break;
                turn++;
            }

            var place = new Vec2((int)IntMath.DivRound(exact.X, StepsPerMm), (int)IntMath.DivRound(exact.Y, StepsPerMm));
            camp.MoveRemainder = new Vec2(exact.X - place.X * StepsPerMm, exact.Y - place.Y * StepsPerMm);
            if (!terrain.FitsAlong(place, place, Camp.RadiusMm))
            {
                // Too near to a wall by a hair, or not in a clear line to the next turn and too soon for another search.
                place = terrain.SlideTo(from, place, Camp.RadiusMm);
                camp.MoveRemainder = default;
            }
            camp.Place = place;

            var path = camp.Path;
            if (turn > 0) path.Route = route[turn..];
            return path;
        }
    }
}
