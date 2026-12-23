using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// How minions walk (SPEC sections 05, 07 and 32). Nobody searches for a route: a minion aims a little ahead of itself on the middle of
    /// its road, or at its target. Standing gates and cores it passes in a circle. When someone stands in its way it turns off by the
    /// smallest angle that is free, and whoever still overlaps is pushed apart. As in League of Legends: shared points along the lane, and
    /// minions who touch look for another way.
    /// <para>Everyone decides from the same places, and pushes are worked out for all before anyone moves. So neither the order of the ids nor
    /// the side of the map matters. Heroes are never moved: minions yield to them.</para>
    /// <para>This is working memory of <see cref="LaneStage"/>. <see cref="Begin"/> empties it.</para>
    /// </summary>
    internal sealed class LaneMarch
    {
        /// <summary>As in <see cref="MovementStage"/>: a speed in mm per second is a whole number of these per tick.</summary>
        private const int StepsPerMm = Simulation.TicksPerSecond;

        /// <summary>How far ahead on the road it aims. Shorter means sharper turns back to the middle.</summary>
        private const int AheadMm = 3_000;

        /// <summary>Between a gate or core and the middle of who walks around it, on top of the radius: 2.75 m for a gate (SPEC section 32).</summary>
        private const int AroundMm = 750;

        /// <summary>It looks this far for someone in the way. A step is 133 mm.</summary>
        private const int FeelMm = 300;

        /// <summary>The most that others push it in one tick. A hero walks 183 mm, so he gets through, and after a dash into a crowd nobody jumps.</summary>
        private const int MostPushMm = 300;

        private const int PushRounds = 4;

        private static readonly int MinionRadiusMm = LaneNumbers.Of(UnitKind.MeleeMinion).RadiusMm; // all three are as big

        /// <summary>It stays on one side of a crowd until its way has been free for this long.</summary>
        private const int DetourTicks = 30;

        /// <summary>Whoever finds no room next to its friends waits this long before it tries the other side.</summary>
        private const int WaitTicks = 20;

        /// <summary>
        /// Whoever wants to walk and gets no further than <see cref="StallMm"/> in this time counts as standing. Otherwise two who walk into each other
        /// push each other back for ever, because nobody looks for a way around someone who will have moved on (T-079).
        /// </summary>
        private const int StallTicks = 15;

        /// <summary>Two steps of 133 mm are more.</summary>
        private const int StallMm = 200;

        // The angles it tries: 0, 22.5, 45, 67.5 and 90 degrees, in millionths.
        private static readonly int[] Cos = { 1_000_000, 923_880, 707_107, 382_683, 0 };
        private static readonly int[] Sin = { 0, 382_683, 707_107, 923_880, 1_000_000 };

        private readonly List<Body> _bodies = new List<Body>(); // living heroes, then the minions in their order
        private readonly List<Vec2> _pushed = new List<Vec2>(); // by the same index
        private int _heroes;

        private struct Body
        {
            public Vec2 From;    // where everyone decided
            public Vec2 Stepped; // after its own step
            public Vec2 Place;   // with the pushes so far
            public int RadiusMm;
            public Team Team;
            public bool Walks;
        }

        /// <summary>Everyone who takes up room. Call it before anyone walks.</summary>
        /// <param name="turns">What each minion wants, in the order of <see cref="WorldState.Minions"/>.</param>
        public void Begin(WorldState world, List<MinionTurn> turns)
        {
            _bodies.Clear();
            foreach (var hero in world.Heroes)
                if (hero.IsAlive) Add(hero.Position, hero.Def.RadiusMm, hero.Team, false);
            _heroes = _bodies.Count;
            for (int i = 0; i < world.Minions.Length; i++)
            {
                ref Minion minion = ref world.Minions[i];
                bool walks = turns[i].Walk != MinionWalk.Stay && world.Tick >= minion.Path.WaitEndTick && minion.Path.StalledTicks < StallTicks;
                Add(minion.Place, LaneNumbers.Of(minion.Kind).RadiusMm, minion.Team, walks);
            }

            void Add(Vec2 place, int radius, Team team, bool walks) =>
                _bodies.Add(new Body { From = place, Stepped = place, Place = place, RadiusMm = radius, Team = team, Walks = walks });
        }

        /// <summary>All walks of one tick, and then the pushes.</summary>
        public void Walk(WorldState world, TickData tick, List<MinionTurn> turns)
        {
            for (int i = 0; i < turns.Count; i++)
                if (turns[i].Walk != MinionWalk.Stay) Step(world, tick, ref world.Minions[i], turns[i], _heroes + i);
            PushApart();
            for (int i = 0; i < turns.Count; i++)
            {
                Settle(tick, ref world.Minions[i], _heroes + i);
                NoteWay(ref world.Minions[i], turns[i].Walk != MinionWalk.Stay);
            }
        }

        private static void NoteWay(ref Minion me, bool wantsToWalk)
        {
            var path = me.Path;
            bool isStalled = wantsToWalk && Ranges.InRange(path.Anchor, me.Place, StallMm);
            path.StalledTicks = isStalled ? path.StalledTicks + 1 : 0;
            if (!isStalled) path.Anchor = me.Place;
            me.Path = path;
        }

        private void Step(WorldState world, TickData tick, ref Minion me, MinionTurn turn, int self)
        {
            MatchField field = tick.Field!;
            var road = field.Road(me.Team, me.Lane);
            Vec2 goal;
            if (turn.Walk == MinionWalk.ToTarget)
            {
                world.TryFind(turn.TargetId, out UnitInfo target);
                goal = target.Place;
            }
            else
            {
                Vec2 nearest = LaneRoad.Nearest(road, me.Place, out int along);
                goal = turn.Walk == MinionWalk.BackToRoad ? nearest : LaneRoad.At(road, along + AheadMm);
            }
            goal = AroundStructures(world, road, ref me, goal, turn.TargetId);
            if (tick.Terrain is RampartTerrain ramparts && ramparts.WayAround(me.Team, me.Place, new[] { goal }, MinionRadiusMm, out _,
                    p => LaneGround.Allows(field, road, p)) is List<Vec2> around && around.Count > 0)
                goal = around[0] == me.Place && around.Count > 1 ? around[1] : around[0];
            if (!Direction.TryFrom(goal - me.Place, out Direction ahead)) return;
            if (!TryFindFree(world.Tick, tick, road, ref me, self, ahead, out Direction way)) return;

            me.Facing = way;
            int left = LaneNumbers.MarchMmPerSec;
            if (way == ahead) left = (int)Math.Min(left, (goal - me.Place).Length * StepsPerMm); // not past it
            var exact = new Vec2(me.Place.X * StepsPerMm + me.MoveRemainder.X, me.Place.Y * StepsPerMm + me.MoveRemainder.Y) + way.Offset(left);
            var place = new Vec2((int)IntMath.DivRound(exact.X, StepsPerMm), (int)IntMath.DivRound(exact.Y, StepsPerMm));
            var body = _bodies[self];
            body.Stepped = body.Place = place;
            _bodies[self] = body;
            me.MoveRemainder = new Vec2(exact.X - place.X * StepsPerMm, exact.Y - place.Y * StepsPerMm);
        }

        /// <summary>
        /// The goal itself, or the place to walk to first because a standing gate or core is in between. A gap that a hero stands in is
        /// too narrow, so the minion takes the other side then. It does not go back when he leaves, only when that side is blocked too.
        /// </summary>
        private Vec2 AroundStructures(WorldState world, IReadOnlyList<Vec2> road, ref Minion me, Vec2 goal, int targetId)
        {
            for (int i = 0; i < world.Structures.Length; i++)
            {
                ref Structure structure = ref world.Structures[i];
                if (!structure.IsAlive || structure.Id == targetId) continue;
                int radius = CircleOf(structure);
                Vec2 toMiddle = structure.Place - me.Place, way = goal - me.Place;
                long along = Vec2.Dot(toMiddle, way);
                if (along <= 0) continue; // it leads away from it
                long wayLength = way.LengthSquared;
                Vec2 closest = me.Place + LaneRoad.Share(way, Math.Min(along, wayLength), wayLength);
                if (!Ranges.InRange(closest, structure.Place, radius - 1)) continue;

                // Left of the way is 1. On the road its own side, after a target the shorter one.
                int hand = HandOf(me.Team, me.Path.Side);
                if (targetId == EntityIds.None)
                {
                    Vec2 behind = Behind(road, structure);
                    if (IsPlugged(structure, me.Place, behind, hand) && !IsPlugged(structure, me.Place, behind, -hand))
                    {
                        TurnSide(ref me);
                        hand = -hand;
                    }
                }
                else
                {
                    long side = Cross(toMiddle, way);
                    if (side != 0) hand = side > 0 ? 1 : -1;
                    if (IsPlugged(structure, me.Place, goal, hand) && !IsPlugged(structure, me.Place, goal, -hand)) hand = -hand;
                }

                long distanceSquared = Math.Max(toMiddle.LengthSquared, 1), aroundSquared = (long)radius * radius;
                var left = new Vec2(-toMiddle.Y * hand, toMiddle.X * hand);
                if (distanceSquared <= aroundSquared)
                {
                    // Too near already: along the circle, and a little outward.
                    long distance = Math.Max(IntMath.Sqrt(distanceSquared), 1);
                    return me.Place + LaneRoad.Share(left, 1_000, distance) - LaneRoad.Share(toMiddle, radius - distance, distance);
                }
                // Where a line from here touches the circle.
                return structure.Place - LaneRoad.Share(toMiddle, aroundSquared, distanceSquared)
                    + LaneRoad.Share(left, radius * IntMath.Sqrt(distanceSquared - aroundSquared), distanceSquared);
            }
            return goal;
        }

        private static int CircleOf(in Structure structure) => LaneNumbers.Of(structure.Kind).RadiusMm + AroundMm;

        /// <summary>Where the road goes on when it is past this gate.</summary>
        private static Vec2 Behind(IReadOnlyList<Vec2> road, in Structure structure)
        {
            LaneRoad.Nearest(road, structure.Place, out int along);
            return LaneRoad.At(road, along + 2 * CircleOf(structure));
        }

        /// <summary>
        /// True when a hero stands on the part of the circle that leads this way around from one place to the other. Beside a gate there is
        /// 2 m of ground, and he needs half of that. One who stands further out, or behind the minion, is in nobody's way. Several minions
        /// who stand side by side can still hold a wave up. That is accepted: it takes three, and they are always on their way somewhere.
        /// </summary>
        /// <param name="hand">1 passes it on the left, which is clockwise.</param>
        private bool IsPlugged(in Structure structure, Vec2 from, Vec2 to, int hand)
        {
            Vec2 start = from - structure.Place, end = to - structure.Place;
            if (hand > 0) (start, end) = (end, start);
            for (int i = 0; i < _heroes; i++)
            {
                Vec2 hero = _bodies[i].From - structure.Place;
                if (!Ranges.InRange(default, hero, CircleOf(structure) + _bodies[i].RadiusMm + MinionRadiusMm - 1)) continue;
                // From the start counter-clockwise to the end.
                bool isBetween = Cross(start, end) >= 0
                    ? Cross(start, hero) >= 0 && Cross(hero, end) >= 0
                    : !(Cross(end, hero) > 0 && Cross(hero, start) > 0);
                if (isBetween) return true;
            }
            return false;
        }

        private static void TurnSide(ref Minion me)
        {
            var path = me.Path;
            path.Side = path.Side < 0 ? 1 : -1;
            me.Path = path;
        }

        /// <summary>Above zero when the second points further left than the first.</summary>
        private static long Cross(Vec2 a, Vec2 b) => (long)a.X * b.Y - (long)a.Y * b.X;

        /// <summary>
        /// The direction nearest to the wanted one in which nobody stands and no wall is. False when there is no room, and then it waits:
        /// a crowd around one target should stand behind each other and not circle around it.
        /// Whoever has to wait passes the next gate on its other side.
        /// </summary>
        private bool TryFindFree(int now, TickData tick, IReadOnlyList<Vec2> road, ref Minion me, int self, Direction ahead, out Direction way)
        {
            way = ahead;
            var path = me.Path;
            if (IsFree(tick, me.Place, ahead, self))
            {
                path.WaitEndTick = 0;
                me.Path = path;
                return true;
            }
            if (now < path.WaitEndTick) return false;

            bool isOnDetour = path.Detour != 0 && now < path.DetourEndTick;
            int side = isOnDetour ? path.Detour : path.Side < 0 ? -1 : 1;
            if (!TryTurn(tick, road, me, self, ahead, side, ref way))
            {
                side = -side;
                if (isOnDetour || !TryTurn(tick, road, me, self, ahead, side, ref way))
                {
                    // Several who wedge each other beside a gate would wait for ever if each came back the same way (T-067). On the new
                    // side it is on no detour, so it tries both turns before it changes again. If the two always changed together, half
                    // of the ways would never be tried.
                    path.WaitEndTick = now + WaitTicks;
                    path.Side = path.Side < 0 ? 1 : -1;
                    side = 0;
                }
            }
            path.Detour = side;
            path.DetourEndTick = Math.Max(now, path.WaitEndTick) + DetourTicks;
            me.Path = path;
            return path.WaitEndTick <= now;
        }

        /// <summary>The smallest turn to this side that is free.</summary>
        private bool TryTurn(TickData tick, IReadOnlyList<Vec2> road, in Minion me, int self, Direction ahead, int side, ref Direction way)
        {
            bool isAllowed = LaneGround.Allows(tick.Field!, road, me.Place);
            for (int angle = 1; angle < Cos.Length; angle++)
            {
                long cos = Cos[angle], sin = Sin[angle] * HandOf(me.Team, side);
                way = Direction.From(new Vec2((int)IntMath.DivRound(ahead.X * cos - ahead.Y * sin, Direction.Scale),
                    (int)IntMath.DivRound(ahead.X * sin + ahead.Y * cos, Direction.Scale)));
                if (isAllowed && !LaneGround.Allows(tick.Field!, road, me.Place + way.Offset(FeelMm))) continue;
                if (IsFree(tick, me.Place, way, self)) return true;
            }
            return false;
        }

        /// <summary>Only who stands counts, and only if this leads nearer. Those who walk will have moved on, or are pushed apart later.</summary>
        private bool IsFree(TickData tick, Vec2 place, Direction way, int self)
        {
            Vec2 there = place + way.Offset(FeelMm);
            for (int i = 0; i < _bodies.Count; i++)
            {
                if (i == self) continue;
                Body other = _bodies[i];
                if (other.Walks) continue;
                long gap = (other.From - there).LengthSquared;
                int reach = _bodies[self].RadiusMm + other.RadiusMm;
                if (gap < (long)reach * reach && gap < (other.From - place).LengthSquared) return false;
            }
            return tick.Terrain.FitsAlong(place, there, _bodies[self].RadiusMm);
        }

        /// <summary>
        /// Two who walk or two who stand share a push. Who walks makes way for who stands, and every minion for a hero. A few rounds, and the
        /// next tick goes on from there.
        /// </summary>
        private void PushApart()
        {
            for (int round = 0; round < PushRounds; round++)
            {
                _pushed.Clear();
                bool isDone = true;
                for (int i = 0; i < _bodies.Count; i++)
                {
                    Vec2 push = i < _heroes ? default : PushOn(i);
                    if (push != default) isDone = false;
                    _pushed.Add(_bodies[i].Place + push);
                }
                if (isDone) return;
                for (int i = _heroes; i < _bodies.Count; i++)
                {
                    Body body = _bodies[i];
                    body.Place = _pushed[i];
                    _bodies[i] = body;
                }
            }
        }

        private Vec2 PushOn(int self)
        {
            Body me = _bodies[self];
            int x = 0, y = 0, pushes = 0;
            for (int i = 0; i < _bodies.Count; i++)
            {
                Body other = _bodies[i];
                int reach = me.RadiusMm + other.RadiusMm;
                Vec2 away = me.Place - other.Place;
                if (away.X >= reach || away.X <= -reach || away.Y >= reach || away.Y <= -reach || i == self || !Separation.Overlap(me.Place, other.Place, reach)) continue;
                bool isHero = i < _heroes;
                if (!isHero && !me.Walks && other.Walks) continue;
                int missing = reach - (int)away.Length;
                if (!isHero && me.Walks == other.Walks) missing = (missing + 1) / 2;
                if (!Direction.TryFrom(away, out Direction way)) way = Direction.From(AwayOnSameSpot(me.Team, other.Team, self < i));
                Vec2 push = way.Offset(missing);
                x += push.X;
                y += push.Y;
                pushes++;
            }
            return pushes == 0 ? default : new Vec2((int)IntMath.DivRound(x, pushes), (int)IntMath.DivRound(y, pushes));
        }

        /// <summary>Blue goes west and red east. In a team the lower id goes north.</summary>
        private static Vec2 AwayOnSameSpot(Team me, Team other, bool isFirst) =>
            me != other ? new Vec2(me == Team.Blue ? -1 : 1, 0) : new Vec2(0, isFirst ? 1 : -1);

        /// <summary>Puts it where it ends up, and never into a wall or into the jungle.</summary>
        private void Settle(TickData tick, ref Minion me, int self)
        {
            Body body = _bodies[self];
            Vec2 place = body.Place;
            if (place == me.Place) return;
            Vec2 push = place - body.Stepped;
            if (push.LengthSquared > (long)MostPushMm * MostPushMm) place = body.Stepped + Direction.From(push).Offset(MostPushMm);

            MatchField field = tick.Field!;
            var road = field.Road(me.Team, me.Lane);
            if (LaneGround.Allows(field, road, me.Place)) place = LaneGround.Keep(field, road, place);
            if (!tick.Terrain.FitsAlong(me.Place, place, body.RadiusMm))
            {
                Vec2 slid = tick.Terrain.SlideTo(me.Place, place, body.RadiusMm);
                // If it slid off the road along a wall, it would wait instead. On this map no slide does: 220,000 tried ones stayed on it.
                place = !LaneGround.Allows(field, road, me.Place) || LaneGround.Allows(field, road, slid) ? slid : me.Place;
            }
            if (place != body.Stepped) me.MoveRemainder = default; // as for a hero: a leftover would make those who push each other tremble
            me.Place = place;
        }

        /// <summary>From a side of the map, north or south, to a side of the way: 1 is left. Red walks west, so its left is south.</summary>
        private static int HandOf(Team team, int side) => (side < 0 ? -1 : 1) * (team == Team.Blue ? 1 : -1);
    }
}
