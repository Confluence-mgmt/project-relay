namespace Relay.Sim
{
    /// <summary>
    /// One tick of every dash. The rules are at <see cref="ICastingStage.MoveDashes"/>. Everything is worked out from where all stood
    /// before, and only then do they move: otherwise the first of two who charge each other would win. Who dashes goes through everyone else and
    /// pushes nobody (ruling R69), so <see cref="MovementStage"/> asks here who is in the air and who comes down.
    /// </summary>
    internal sealed class Dashes
    {
        // Only working memory, all of it written before it is read: nothing in it matters to the next tick. By seat.
        private readonly Vec2[] _starts = new Vec2[WorldState.SeatCount];
        private readonly Vec2[] _ends = new Vec2[WorldState.SeatCount]; // where terrain lets them go
        private readonly bool[] _isPhantom = new bool[WorldState.SeatCount]; // goes through everyone on this tick
        private readonly bool[] _isPassing = new bool[WorldState.SeatCount]; // and does not end on it
        private readonly bool[] _isInTheAir = new bool[WorldState.SeatCount]; // the same for charges
        private readonly ImpactTime?[] _caughtAt = new ImpactTime?[WorldState.SeatCount]; // by a charge

        public void Move(WorldState world, TickData tick)
        {
            HeroState[] heroes = world.Heroes;
            var (starts, ends, isPhantom, isPassing, isInTheAir, caughtAt) = (_starts, _ends, _isPhantom, _isPassing, _isInTheAir, _caughtAt);
            for (int i = 0; i < heroes.Length; i++)
            {
                caughtAt[i] = null;
                starts[i] = ends[i] = heroes[i].Position;
                Vec2 step = CastingStage.StepOf(world, heroes[i]);
                isPhantom[i] = step != default && CastingStage.DefOf(heroes[i], heroes[i].Cast!.Value).Dash is DashDef d && !d.Hit.HasValue && !d.StopsAtBodies;
                isInTheAir[i] = IsInTheAir(heroes[i], world.Tick);
                isPassing[i] = isPhantom[i] && isInTheAir[i];
                if (step != default) ends[i] = tick.Terrain.StopOf(starts[i], starts[i] + step, heroes[i].Def.RadiusMm);
            }

            for (int i = 0; i < heroes.Length; i++)
            {
                HeroState hero = heroes[i];
                Vec2 step = CastingStage.StepOf(world, hero);
                if (step == default)
                {
                    // A leap that has reached its target before its last tick comes down where it is.
                    if (hero.Cast is ActiveCast over && !over.DashStopped && DashOfLeap(hero, over)?.LastTick == world.Tick - over.StartTick)
                        Land(tick, hero, over.Aim, DashOfLeap(hero, over)!.Value);
                    continue;
                }
                ActiveCast cast = hero.Cast!.Value;
                hero.Position = ends[i];
                bool isOver = ends[i] != starts[i] + step; // even if someone pushes the hero clear again

                DashDef dash = CastingStage.DefOf(hero, cast).Dash!.Value;
                bool isFirstStep = world.Tick - cast.StartTick == dash.FirstTick;
                bool endsAtSomeone = dash.Hit.HasValue || dash.StopsAtBodies;
                if (endsAtSomeone && FirstMet(heroes, starts, ends, isPassing, i, step, isCharge: dash.Hit.HasValue, out ImpactTime time) is int met)
                {
                    isOver = true;
                    // Once more through the terrain: the nearest whole millimetre can be a hair off the line that was clear.
                    hero.Position = tick.Terrain.StopOf(starts[i], Along(starts[i], ends[i], time), hero.Def.RadiusMm);
                    if (!(dash.Hit is DashHitDef hit))
                    {
                        hero.Cast = cast.WithoutDash();
                        continue;
                    }
                    cast = cast.AtDashEnd(world.Tick, dash); // his recovery counts from here (ruling R71)
                    if (isPhantom[met] && !(caughtAt[met] <= time)) caughtAt[met] = time;
                    var (damage, kind) = hero.DamageOf(hit.Amount, hit.Damage);
                    tick.Hits.Add(new PendingHit(cast.CastId, hero.EntityId, heroes[met].EntityId, damage, hero.AttackerBp,
                        hero.Position - Along(starts[met], ends[met], time), time, status: hit.Status, kind: kind));
                    CastingStage.AddEvent(world, tick, SimEventKind.CastReleased, hero, cast.CastId, cast.Slot);
                }
                if (isOver) hero.Cast = cast.WithoutDash();
                // Who stood against a wall or a foe from the start has never left the ground, and does not come down.
                bool hasLeft = !isFirstStep || hero.Position != starts[i];
                if ((isOver || !isInTheAir[i]) && hasLeft) Land(tick, hero, cast.Aim, dash);
            }

            // A dash goes through people, but a charge does not let it: whom it runs into in the air stops there. Otherwise he would fly on
            // into the one who has just stunned him.
            for (int i = 0; i < heroes.Length; i++)
            {
                if (!(caughtAt[i] is ImpactTime time)) continue;
                heroes[i].Position = tick.Terrain.StopOf(starts[i], Along(starts[i], ends[i], time), heroes[i].Def.RadiusMm);
                ActiveCast cast = heroes[i].Cast!.Value;
                if (!cast.DashStopped && isInTheAir[i]) Land(tick, heroes[i], cast.Aim, CastingStage.DefOf(heroes[i], cast).Dash!.Value);
                heroes[i].Cast = cast.WithoutDash();
            }
        }

        /// <summary>
        /// In the middle of a dash through everyone: this hero has no body for the others on this tick. A slide always has one, and so has
        /// everybody on the last step.
        /// </summary>
        public static bool IsInTheAir(HeroState hero, int now) =>
            hero.Cast is ActiveCast cast && CastingStage.DefOf(hero, cast).Dash is DashDef dash && !dash.StopsAtBodies && !cast.DashStopped
            && dash.MovesOn(now - cast.StartTick) && now - cast.StartTick < dash.LastTick;

        /// <summary>In the middle of a dash that stops at the first foe.</summary>
        public static bool IsCharging(HeroState hero, int now) =>
            IsInTheAir(hero, now) && CastingStage.DefOf(hero, hero.Cast!.Value).Dash!.Value.Hit.HasValue;

        /// <summary>
        /// A stun or a root stops this dash on this tick, before its step. If he has left the ground already he comes down where he is.
        /// </summary>
        public static void StopInTheAir(TickData tick, HeroState hero, ActiveCast cast, AbilityDef ability, int castTick)
        {
            if (ability.Dash is DashDef dash && !cast.DashStopped && castTick > dash.FirstTick) Land(tick, hero, cast.Aim, dash);
        }

        private static DashDef? DashOfLeap(HeroState hero, ActiveCast cast) =>
            hero.IsAlive && CastingStage.DefOf(hero, cast) is AbilityDef ability && ability.Leap.HasValue ? ability.Dash : null;

        /// <summary>He comes down on this tick, and only on this one: <see cref="Landings"/> then finds him a free place.</summary>
        private static void Land(TickData tick, HeroState hero, Direction aim, DashDef dash)
        {
            if (!dash.StopsAtBodies) tick.Landing.Add((hero, aim, dash));
        }

        /// <summary>
        /// The first living hero whom this one touches on its way and who is in front of it. The lowest id wins a tie. A charge looks for
        /// enemies only, also for one who is dashing himself. A slide stops at everyone who is not just dashing through.
        /// </summary>
        /// <remarks>
        /// Each dash takes it that every other one makes its whole step on this tick, also one that a third hero ends earlier. So when three
        /// charge at once a hit can cross up to one step of air, 444 mm for Shoulder. It is the same for both teams.
        /// </remarks>
        private static int? FirstMet(HeroState[] heroes, Vec2[] starts, Vec2[] ends, bool[] isPassing, int self, Vec2 step, bool isCharge, out ImpactTime first)
        {
            int? found = null;
            first = default;
            for (int i = 0; i < heroes.Length; i++)
            {
                HeroState other = heroes[i];
                if (i == self || !other.IsAlive || (isCharge ? other.Team == heroes[self].Team : isPassing[i])) continue;
                // As seen from the other one, who then stands still.
                Vec2 move = ends[i] - starts[i];
                if (!Sweep.TryHit(starts[self], ends[self] - move, starts[i], heroes[self].Def.RadiusMm + other.Def.RadiusMm, out ImpactTime time)) continue;
                // Who stands against its back or side already touches, and does not stop it.
                if (Vec2.Dot(step, Along(starts[i], ends[i], time) - Along(starts[self], ends[self], time)) <= 0) continue;
                if (found.HasValue && time >= first) continue;
                found = i;
                first = time;
            }
            return found;
        }

        private static Vec2 Along(Vec2 from, Vec2 to, ImpactTime time) => from + new Vec2(
            (int)IntMath.DivRound(((long)to.X - from.X) * time.Numerator, ImpactTime.Denominator),
            (int)IntMath.DivRound(((long)to.Y - from.Y) * time.Numerator, ImpactTime.Denominator));
    }
}
