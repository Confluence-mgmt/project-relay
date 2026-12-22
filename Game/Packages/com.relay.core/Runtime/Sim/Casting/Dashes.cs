namespace Relay.Sim
{
    /// <summary>
    /// One tick of every dash. The rules are at <see cref="ICastingStage.MoveDashes"/>. Everything is worked out from where all stood
    /// before, and only then do they move: otherwise the first of two who charge each other would win. Who dashes goes through everyone else and
    /// pushes nobody (ruling R69), so <see cref="MovementStage"/> asks here who is in the air and who comes down.
    /// </summary>
    internal static class Dashes
    {
        public static void Move(WorldState world, TickData tick)
        {
            HeroState[] heroes = world.Heroes;
            var starts = new Vec2[heroes.Length];
            var ends = new Vec2[heroes.Length]; // where terrain lets them go
            var isPhantom = new bool[heroes.Length]; // goes through everyone on this tick
            var isPassing = new bool[heroes.Length]; // and does not end on it
            var caughtAt = new ImpactTime?[heroes.Length]; // by a charge
            for (int i = 0; i < heroes.Length; i++)
            {
                starts[i] = ends[i] = heroes[i].Position;
                Vec2 step = CastingStage.StepOf(world, heroes[i]);
                isPhantom[i] = step != default && CastingStage.DefOf(heroes[i], heroes[i].Cast!.Value).Dash is DashDef d && !d.Hit.HasValue && !d.StopsAtBodies;
                isPassing[i] = isPhantom[i] && IsInTheAir(heroes[i], world.Tick);
                if (step != default) ends[i] = tick.Terrain.StopOf(starts[i], starts[i] + step, heroes[i].Def.RadiusMm);
            }

            for (int i = 0; i < heroes.Length; i++)
            {
                HeroState hero = heroes[i];
                Vec2 step = CastingStage.StepOf(world, hero);
                if (step == default) continue;
                ActiveCast cast = hero.Cast!.Value;
                hero.Position = ends[i];
                bool isOver = ends[i] != starts[i] + step; // even if someone pushes the hero clear again

                DashDef dash = CastingStage.DefOf(hero, cast).Dash!.Value;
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
                    tick.Hits.Add(new PendingHit(cast.CastId, hero.EntityId, heroes[met].EntityId, hit.Damage, hero.AttackerBp,
                        hero.Position - Along(starts[met], ends[met], time), time, status: hit.Status, attackerRank: hero.Rank));
                    CastingStage.AddEvent(world, tick, SimEventKind.CastReleased, hero, cast.CastId, cast.Slot);
                }
                if (isOver) hero.Cast = cast.WithoutDash();
            }

            // A dash goes through people, but a charge does not let it: whom it runs into in the air stops there. Otherwise he would fly on
            // into the one who has just stunned him.
            for (int i = 0; i < heroes.Length; i++)
            {
                if (!(caughtAt[i] is ImpactTime time)) continue;
                heroes[i].Position = tick.Terrain.StopOf(starts[i], Along(starts[i], ends[i], time), heroes[i].Def.RadiusMm);
                heroes[i].Cast = heroes[i].Cast!.Value.WithoutDash();
            }
        }

        /// <summary>
        /// In the middle of a dash through everyone: this hero has no body for the others on this tick. A slide always has one, and so has
        /// everybody on the last step.
        /// </summary>
        public static bool IsInTheAir(HeroState hero, int now) =>
            hero.Cast is ActiveCast cast && CastingStage.DefOf(hero, cast).Dash is DashDef dash && !dash.StopsAtBodies && !cast.DashStopped
            && dash.MovesOn(now - cast.StartTick) && now - cast.StartTick < dash.LastTick;

        /// <summary>
        /// Such a dash ends on this tick, or was stopped before its time. The hero then finds a free place itself, and those who stand there
        /// stay. Null when it does not.
        /// </summary>
        public static DashDef? Landing(HeroState hero, int now) =>
            hero.Cast is ActiveCast cast && CastingStage.DefOf(hero, cast).Dash is DashDef dash && !dash.StopsAtBodies
            && dash.MovesOn(now - cast.StartTick) && (cast.DashStopped || now - cast.StartTick == dash.LastTick)
                ? dash : (DashDef?)null;

        /// <summary>
        /// The first living hero whom this one touches on its way and who is in front of it. The lowest id wins a tie. A charge looks for
        /// enemies only, also for one who is dashing himself. A slide stops at everyone who is not just dashing through.
        /// </summary>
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
