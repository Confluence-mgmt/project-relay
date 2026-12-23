using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// Orders and walking (SPEC sections 04, 05 and 38, ruling R9). Pushing apart is in <see cref="Separation"/>.
    /// <para>A hero keeps its way in <see cref="HeroState.Route"/>. A search for one is slow, so it is made only when the goal is
    /// new or something moved the hero off its way, and never on two ticks in a row.</para>
    /// </summary>
    public sealed class MovementStage : IMovementStage
    {
        /// <summary>
        /// Walking counts in thirtieths of a millimetre, so a speed in mm per second is a whole number per tick.
        /// </summary>
        private const int StepsPerMm = 30;

        /// <summary>Ticks from one search to the next. A new click may wait two ticks, but only right after another search.</summary>
        private const int TicksBetweenSearches = 3;

        /// <summary>So many more while chasing along a way that is still clear, because there the goal moves all the time.</summary>
        private const int MoreTicksForAChase = 7;

        /// <summary>A move order is given up after this many ticks without progress.</summary>
        private const int PatienceTicks = 30;

        /// <summary>This much less to walk is progress. Even at half speed a hero does it in two ticks.</summary>
        private const int ProgressMm = 100;

        /// <summary>This much more to walk, after a push for example, and the count starts again.</summary>
        private const int KnockedBackMm = 1_000;

        /// <summary>Heroes with no more than this between them stand against each other.</summary>
        private const int TouchingMm = 20;

        // Only working memory, so that a tick makes nothing new: nothing in it matters to the next one.
        private readonly List<HeroState> _workLiving = new List<HeroState>(WorldState.SeatCount), _workBodies = new List<HeroState>(WorldState.SeatCount), _workCharging = new List<HeroState>(WorldState.SeatCount);
        private readonly int[] _workBefore = new int[WorldState.SeatCount];
        private readonly bool[] _workStands = new bool[WorldState.SeatCount];
        private readonly List<int> _workChain = new List<int>(WorldState.SeatCount);
        private readonly List<Vec2> _workTurns = new List<Vec2>();
        private readonly Separation _workSeparation = new Separation();
        private readonly Landings _workLandings = new Landings();
        private readonly KeptArrays<Vec2> _workRoutes = new KeptArrays<Vec2>();

        public void ApplyOrders(WorldState world, TickData tick)
        {
            foreach (var stamped in tick.Commands)
            {
                Command command = stamped.Command;
                HeroState hero = world.Heroes[command.Seat];
                if (!hero.IsAlive) continue;
                // StartCasts and the recall take these, and if nothing comes of them the hero goes on with its order.
                if (AbilitySlots.Of(command.Verb).HasValue || command.Verb == Verb.Recall) continue;

                // MoveRemainder stays. Dropping it would slow down a player who clicks every tick.
                hero.OrderTargetId = EntityIds.None;
                hero.MoveGoal = null;
                switch (command.Verb)
                {
                    case Verb.Move:
                        hero.Order = OrderKind.Move;
                        hero.MoveGoal = new Vec2(command.AimXMm, command.AimYMm);
                        break;
                    case Verb.AttackTarget:
                        hero.Order = OrderKind.Attack;
                        hero.OrderTargetId = command.TargetId;
                        break;
                    case Verb.Stop:
                        hero.Order = OrderKind.None;
                        break;
                    case Verb.Hold:
                        hero.Order = OrderKind.Hold;
                        break;
                    default:
                        throw new ArgumentException($"Stage 1 let the unknown verb {command.Verb} through.", nameof(tick));
                }
            }
        }

        public void Move(WorldState world, TickData tick)
        {
            ITerrain terrain = tick.Terrain;
            // A way leads through ramparts as if they were not there, and whoever comes to one walks around it.
            var ramparts = terrain as RampartTerrain;
            ITerrain ground = ramparts?.Ground ?? terrain;
            // The dead neither walk nor stand in the way. Who is in the middle of a dash is no obstacle either (ruling R69).
            var living = _workLiving;
            living.Clear();
            foreach (var hero in world.Heroes)
            {
                if (hero.IsAlive) living.Add(hero);
            }

            // First they come down among those who stand there, and only then does anyone walk. Whoever walks into them on this tick pushes them like
            // everyone else, and does not take their place away: that threw a charge back by up to 1.8 m.
            var bodies = _workBodies;
            bodies.Clear();
            _workCharging.Clear();
            foreach (var hero in living)
            {
                if (!Dashes.IsInTheAir(hero, world.Tick)) bodies.Add(hero);
                if (Dashes.IsCharging(hero, world.Tick)) _workCharging.Add(hero);
            }
            _workLandings.Resolve(tick.Landing, bodies, _workCharging, terrain);

            int[] before = _workBefore; // what was left of the way
            Array.Clear(before, 0, before.Length);
            for (int i = 0; i < living.Count; i++)
            {
                HeroState hero = living[i];
                if (!(hero.MoveGoal is Vec2 goal))
                {
                    hero.ForgetRoute();
                }
                else if (!hero.CanWalk)
                {
                    RestartPatience(hero, world.Tick);
                }
                else
                {
                    FindWay(hero, Crossroads.OntoMap(goal), ground, world.Tick);
                    before[i] = WayLeft(hero);
                    if (hero.Route.Length == 0) continue;
                    if (ramparts?.WayAround(hero.Team, hero.Position, hero.Route, hero.Def.RadiusMm, out int resume) is List<Vec2> around)
                    {
                        WalkAround(hero, terrain, ground, around, resume);
                        RestartPatience(hero, world.Tick); // it will fall soon
                    }
                    else Walk(hero, terrain);
                }
            }

            var places = _workSeparation.Resolve(bodies, terrain);
            for (int i = 0; i < bodies.Count; i++)
            {
                if (places[i] == bodies[i].Position) continue;
                bodies[i].Position = places[i];
                // A pushed hero stands on a whole millimetre. A leftover would make two who block each other tremble.
                bodies[i].MoveRemainder = default;
            }

            // First who got nowhere, for all, and then whose walk is over. Otherwise it would matter who comes first.
            bool[] stands = _workStands;
            for (int i = 0; i < living.Count; i++)
                stands[i] = !IsDashing(living[i], world.Tick) && (!living[i].CanWalk || !living[i].MoveGoal.HasValue || WayLeft(living[i]) >= before[i]);
            for (int i = 0; i < living.Count; i++)
            {
                HeroState hero = living[i];
                if (!hero.CanWalk || !(hero.MoveGoal is Vec2 goal) || !IsOver(living, stands, i, Crossroads.OntoMap(goal), ground, world.Tick)) continue;
                hero.MoveGoal = null;
                hero.ForgetRoute();
                if (hero.Order == OrderKind.Move) hero.Order = OrderKind.None;
            }
        }

        /// <summary>Makes sure that the route leads to this goal from where the hero is, or as near as the last search came.</summary>
        private void FindWay(HeroState hero, Vec2 goal, ITerrain terrain, int now)
        {
            Vec2 place = hero.Position;
            int radius = hero.Def.RadiusMm;
            bool sameGoal = hero.RouteGoal == goal;
            if (sameGoal && place == hero.RoutePlace) return;
            if (!sameGoal) RestartPatience(hero, now);

            if (terrain.FitsAlong(place, goal, radius))
            {
                hero.Route = StraightTo(hero, goal);
            }
            else if (sameGoal && hero.Route.Length > 0 && terrain.FitsAlong(place, hero.Route[0], radius))
            {
                // Pushed a little, and the first turn is still in sight. Perhaps the next one is too.
                if (hero.Route.Length > 1 && terrain.FitsAlong(place, hero.Route[1], radius)) hero.Route = Rest(hero, 1);
            }
            else
            {
                // Until then it goes on along the old way.
                bool isAtItsEnd = hero.Route.Length == 1 && place == hero.Route[0];
                bool canGoOn = hero.Route.Length > 0 && !isAtItsEnd && place == hero.RoutePlace;
                if (now < hero.NextSearchTick + (hero.Order == OrderKind.Attack && canGoOn ? MoreTicksForAChase : 0)) return;
                var turns = _workTurns;
                turns.Clear();
                terrain.FindRoute(MapSides.Of(hero.Team), place, goal, radius, turns);
                hero.Route = _workRoutes.For(hero, turns.Count);
                turns.CopyTo(hero.Route);
                hero.NextSearchTick = now + TicksBetweenSearches;
            }
            hero.RouteGoal = goal;
            hero.RoutePlace = place;
        }

        /// <summary>One tick on the way around a rampart. After it the hero has the route that he had again, from where it goes on behind that.</summary>
        private void WalkAround(HeroState hero, ITerrain terrain, ITerrain ground, List<Vec2> around, int resume)
        {
            var route = (Vec2[])hero.Route.Clone(); // what he has now is written over on the way
            if (around.Count > 0)
            {
                around.AddRange(Rest(route, resume));
                hero.Route = around.ToArray();
            }
            Walk(hero, terrain);
            // What is left of the way around is not kept: from the next place it may be another one. But he keeps it where the map hides from him how it goes on.
            if (around.Count > 0 && hero.Route.Length > route.Length - resume && ground.FitsAlong(hero.Position, route[resume], hero.Def.RadiusMm))
                hero.Route = Rest(route, resume);
        }

        /// <summary>One tick along the route, at full speed also around its turns.</summary>
        private void Walk(HeroState hero, ITerrain terrain)
        {
            Vec2 from = hero.Position;
            var exact = new Vec2(from.X * StepsPerMm + hero.MoveRemainder.X, from.Y * StepsPerMm + hero.MoveRemainder.Y);
            bool onItsWay = from == hero.RoutePlace;
            long left = HeroEffects.WalkingSpeed(hero);
            int turn = 0;
            while (true)
            {
                Vec2 to = hero.Route[turn];
                Vec2 way = new Vec2(to.X * StepsPerMm, to.Y * StepsPerMm) - exact;
                if (Direction.TryFrom(way, out Direction direction))
                {
                    // A leftover of under a millimetre is nothing to turn for. In a cast it goes on looking along its aim.
                    if (from != to && !hero.Cast.HasValue) hero.Facing = direction;
                    if (way.LengthSquared > left * left)
                    {
                        exact += direction.Offset((int)left);
                        break;
                    }
                    exact += way;
                    long length = way.Length;
                    left -= length * length < way.LengthSquared ? length + 1 : length;
                }
                if (turn == hero.Route.Length - 1) break;
                turn++;
            }
            if (turn > 0) hero.Route = Rest(hero, turn);

            if (TryStand(exact, terrain, hero.Def.RadiusMm, out Vec2 place))
            {
                hero.Position = place;
                hero.MoveRemainder = new Vec2(exact.X - place.X * StepsPerMm, exact.Y - place.Y * StepsPerMm);
                if (onItsWay) hero.RoutePlace = place;
                return;
            }
            // Not in a clear line to the next turn, and too soon for another search.
            var wanted = new Vec2((int)IntMath.DivRound(exact.X, StepsPerMm), (int)IntMath.DivRound(exact.Y, StepsPerMm));
            hero.Position = terrain.SlideTo(from, wanted, hero.Def.RadiusMm);
            hero.MoveRemainder = default;
        }

        /// <summary>
        /// The whole millimetre nearest to an exact place, ties away from zero (SPEC section 32). Right against a wall that one can be
        /// too close by a hair. Then it is the nearest one around it where the body fits.
        /// </summary>
        private static bool TryStand(Vec2 exact, ITerrain terrain, int radius, out Vec2 place)
        {
            place = new Vec2((int)IntMath.DivRound(exact.X, StepsPerMm), (int)IntMath.DivRound(exact.Y, StepsPerMm));
            if (terrain.FitsAlong(place, place, radius)) return true;

            Vec2 nearest = place;
            long best = long.MaxValue;
            // On the west side it looks west first and on the east side east, so that equal ones are mirrored.
            int west = exact.X < 0 ? -1 : 1;
            for (int y = -1; y <= 1; y++)
            {
                for (int x = -1; x <= 1; x++)
                {
                    var candidate = nearest + new Vec2(x * west, y);
                    long distance = (new Vec2(candidate.X * StepsPerMm, candidate.Y * StepsPerMm) - exact).LengthSquared;
                    if (distance >= best || !terrain.FitsAlong(candidate, candidate, radius)) continue;
                    best = distance;
                    place = candidate;
                }
            }
            return best < long.MaxValue;
        }

        /// <summary>
        /// Arrived, or as good as: it got no nearer, and heroes who stand against each other fill the way up to its end. Or it has
        /// made no progress for a while. A chase only ends on arrival, because combat decides about it.
        /// </summary>
        private bool IsOver(List<HeroState> living, bool[] stands, int self, Vec2 goal, ITerrain terrain, int now)
        {
            HeroState hero = living[self];
            if (hero.RouteGoal != goal) return false; // still on an old way
            if (hero.Route.Length == 1 && hero.Position == hero.Route[0] && hero.MoveRemainder == default)
            {
                // A route may end on the middle of a square next to the goal, although the goal itself has room.
                if (hero.Position == goal || !terrain.FitsAlong(hero.Position, goal, hero.Def.RadiusMm)) return true;
                hero.Route = StraightTo(hero, goal);
                return false;
            }
            if (hero.Order == OrderKind.Attack) return false;

            int left = WayLeft(hero);
            if (left <= (long)hero.WayLeftMm - ProgressMm || left > (long)hero.WayLeftMm + KnockedBackMm)
            {
                hero.WayLeftMm = left;
                hero.ProgressTick = now;
            }
            if (now - hero.ProgressTick >= PatienceTicks) return true;
            return stands[self] && hero.Route.Length > 0 && IsHeldUp(living, stands, self, hero.Route[hero.Route.Length - 1]);
        }

        /// <summary>True when a chain of heroes who get nowhere leads from this one to someone who covers the end of its way.</summary>
        private bool IsHeldUp(List<HeroState> living, bool[] stands, int self, Vec2 end)
        {
            var chain = _workChain;
            chain.Clear();
            chain.Add(self);
            for (int link = 0; link < chain.Count; link++)
            {
                HeroState last = living[chain[link]];
                for (int i = 0; i < living.Count; i++)
                {
                    HeroState next = living[i];
                    if (!stands[i] || chain.Contains(i) || !Ranges.InRange(last.Position, next.Position, last.Def.RadiusMm + next.Def.RadiusMm + TouchingMm)) continue;
                    if (Separation.Overlap(next.Position, end, next.Def.RadiusMm + living[self].Def.RadiusMm)) return true;
                    chain.Add(i);
                }
            }
            return false;
        }

        /// <summary>True when its cast moves the hero on this tick. It will be out of the way soon.</summary>
        private static bool IsDashing(HeroState hero, int now) =>
            hero.Cast is ActiveCast cast && !cast.DashStopped && hero.Def.Ability(cast.Slot)?.Dash?.MovesOn(now - cast.StartTick) == true;

        private static void RestartPatience(HeroState hero, int now)
        {
            hero.WayLeftMm = int.MaxValue;
            hero.ProgressTick = now;
        }

        /// <summary>From where the hero is along its route to the end. 0 without a route.</summary>
        private static int WayLeft(HeroState hero)
        {
            long left = 0;
            Vec2 from = hero.Position;
            foreach (Vec2 turn in hero.Route)
            {
                left += (turn - from).Length;
                from = turn;
            }
            return (int)left;
        }

        private Vec2[] StraightTo(HeroState hero, Vec2 goal)
        {
            var route = _workRoutes.For(hero, 1);
            route[0] = goal;
            return route;
        }

        /// <summary>His route without its first turns.</summary>
        private Vec2[] Rest(HeroState hero, int from)
        {
            var rest = _workRoutes.For(hero, hero.Route.Length - from);
            Array.Copy(hero.Route, from, rest, 0, rest.Length);
            return rest;
        }

        private static Vec2[] Rest(Vec2[] route, int from)
        {
            var rest = new Vec2[route.Length - from];
            Array.Copy(route, from, rest, 0, rest.Length);
            return rest;
        }
    }
}
