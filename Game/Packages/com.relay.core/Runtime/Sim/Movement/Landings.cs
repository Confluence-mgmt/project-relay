using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// Where a dash comes down when someone stands at its end (ruling R69). The one who dashed makes room, and the others stay: otherwise a dash
    /// could push a foe under a gate or out of the ring. The place is on the line of the dash, so it is one that he could have dashed to: never
    /// behind a wall, and the same on both sides of the map. This happens once, on the tick on which the dash ends: afterwards he is a body like
    /// any other.
    /// </summary>
    internal sealed class Landings
    {
        /// <summary>More than rounding to whole millimetres can take away.</summary>
        private const int SpareMm = 2;

        /// <summary>A step to the side is taken even if it is this much longer than one along the line. A step back looks like a mistake.</summary>
        private const int RatherAsideMm = 100;

        // Only working memory: nothing in it matters to the next call.
        private readonly List<HeroState> _standing = new List<HeroState>(WorldState.SeatCount), _inTheWay = new List<HeroState>(WorldState.SeatCount), _friends = new List<HeroState>(WorldState.SeatCount);

        /// <param name="landing">Who comes down now, along which line.</param>
        /// <param name="bodies">Who may stand in the way. Also those who land, but two who land do not see each other, so it does not matter
        /// who is first. Only a charge counts for the others: it has caught them (ruling R71), so they make room and not the one who charged.</param>
        /// <param name="charging">Who is in the middle of a charge. He is no body for his friends, but no foe comes down in him: the charge would
        /// stop there on the next tick with both of them in one place.</param>
        public void Resolve(List<(HeroState Hero, Direction Aim, DashDef Dash)> landing, List<HeroState> bodies, List<HeroState> charging, ITerrain terrain)
        {
            if (landing.Count == 0) return;
            var standing = _standing;
            standing.Clear();
            foreach (var body in bodies)
                if (!IsAmong(landing, body)) standing.Add(body);
            Land(landing, true, standing, null, terrain);
            foreach (var (hero, _, dash) in landing)
                if (dash.Hit.HasValue) standing.Add(hero);
            Land(landing, false, standing, charging, terrain);
        }

        private static bool IsAmong(List<(HeroState Hero, Direction Aim, DashDef Dash)> landing, HeroState hero)
        {
            foreach (var one in landing)
                if (one.Hero == hero) return true;
            return false;
        }

        /// <param name="isCharge">Only those who charged, or only the others.</param>
        private void Land(List<(HeroState Hero, Direction Aim, DashDef Dash)> landing, bool isCharge, List<HeroState> standing, List<HeroState>? charging, ITerrain terrain)
        {
            foreach (var (hero, aim, dash) in landing)
            {
                if (dash.Hit.HasValue != isCharge) continue;
                var inTheWay = _inTheWay;
                inTheWay.Clear();
                if (charging != null)
                    foreach (var other in charging)
                        if (other.Team != hero.Team) inTheWay.Add(other);
                inTheWay.AddRange(standing);
                Vec2 place = PlaceFor(hero, aim, dash, inTheWay, terrain);
                if (place == hero.Position) continue;
                hero.Position = place;
                hero.MoveRemainder = default;
            }
        }

        private Vec2 PlaceFor(HeroState hero, Direction aim, DashDef dash, List<HeroState> standing, ITerrain terrain)
        {
            Vec2 end = hero.Position;
            // A charge stops at the first foe in front of it, so it only ever carries him into friends. A foe who is in him has come into him
            // himself, and those two are separated as always: he was thrown back by up to 1.8 m here.
            _friends.Clear();
            foreach (var other in standing)
                if (other.Team == hero.Team) _friends.Add(other);
            if (IsFree(end, hero, dash.Hit.HasValue ? _friends : standing)) return end;

            Vec2 place = Nearest(aim, out int way);
            if (place != end && !dash.Hit.HasValue) return place;
            // Up against a wall, with the way back taken as well: then the nearest one to a side, so that he still does not push the others. A charge
            // stops at a foe and often in a friend who fights him, so it always looks to the sides too. Else he would come down behind that friend.
            // Along a slanted wall only straight across the map leads on. Ahead is up, or else where the foes start: the same for both teams.
            way += RatherAsideMm;
            var foes = new Vec2(hero.Team == Team.Blue ? 1 : -1, 0);
            var across = new Vec2(-aim.Y, aim.X);
            if (across.Y < 0 || (across.Y == 0 && across.X * foes.X < 0)) across = new Vec2(aim.Y, -aim.X);
            for (int i = 0; i < 3; i++)
            {
                Vec2 side = i == 0 ? across : i == 1 ? foes : new Vec2(0, 1);
                Vec2 beside = Nearest(Direction.From(side), out int aside);
                if (beside == end || (place != end && aside >= way)) continue;
                place = beside;
                way = aside;
            }
            return place;

            // On the line through his end in this direction, ahead if both ways are equally far. The end itself if there is none.
            Vec2 Nearest(Direction line, out int shortest)
            {
                int best = 0;
                foreach (var other in standing)
                {
                    // The two points of the line where he just does not touch this one any more.
                    Vec2 toOther = other.Position - end;
                    long along = IntMath.DivRound((long)toOther.X * line.X + (long)toOther.Y * line.Y, Direction.Scale);
                    long aside = (long)toOther.X * line.Y - (long)toOther.Y * line.X;
                    aside = IntMath.DivRound(aside, Direction.Scale);
                    long reach = hero.Def.RadiusMm + other.Def.RadiusMm, half = reach * reach - aside * aside;
                    if (half < 0) continue;
                    half = IntMath.Sqrt(half) + SpareMm;
                    Consider(along + half);
                    Consider(along - half);
                }
                shortest = System.Math.Abs(best);
                return end + line.Offset(best);

                void Consider(long way)
                {
                    long distance = System.Math.Abs(way), nearest = System.Math.Abs(best);
                    if (distance > dash.DistanceMm || (best != 0 && (distance > nearest || (distance == nearest && way < best)))) return;
                    Vec2 at = end + line.Offset((int)way);
                    if (IsFree(at, hero, standing) && terrain.FitsAlong(end, at, hero.Def.RadiusMm)) best = (int)way;
                }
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
