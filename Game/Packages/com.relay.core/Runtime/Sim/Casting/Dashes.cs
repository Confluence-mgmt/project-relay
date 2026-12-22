namespace Relay.Sim
{
    /// <summary>
    /// One tick of every dash. The rules are at <see cref="ICastingStage.MoveDashes"/>. Everything is worked out from where all stood
    /// before, and only then do they move: otherwise the first of two who charge each other would win.
    /// </summary>
    internal static class Dashes
    {
        public static void Move(WorldState world, TickData tick)
        {
            HeroState[] heroes = world.Heroes;
            var starts = new Vec2[heroes.Length];
            var ends = new Vec2[heroes.Length]; // where terrain lets them go
            for (int i = 0; i < heroes.Length; i++)
            {
                starts[i] = ends[i] = heroes[i].Position;
                Vec2 step = CastingStage.StepOf(world, heroes[i]);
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

                if (CastingStage.DefOf(hero, cast).Dash?.Hit is DashHitDef hit && FirstMet(heroes, starts, ends, i, step, out ImpactTime time) is int met)
                {
                    isOver = true;
                    // Once more through the terrain: the nearest whole millimetre can be a hair off the line that was clear.
                    hero.Position = tick.Terrain.StopOf(starts[i], Along(starts[i], ends[i], time), hero.Def.RadiusMm);
                    tick.Hits.Add(new PendingHit(cast.CastId, hero.EntityId, heroes[met].EntityId, hit.Damage, hero.AttackerBp,
                        hero.Position - Along(starts[met], ends[met], time), time, status: hit.Status, attackerRank: hero.Rank));
                    CastingStage.AddEvent(world, tick, SimEventKind.CastReleased, hero, cast.CastId, cast.Slot);
                }
                if (isOver) hero.Cast = cast.WithoutDash();
            }
        }

        /// <summary>The first living enemy hero whom this one touches on its way and who is in front of it. The lowest id wins a tie.</summary>
        /// <remarks>
        /// Each dash takes it that every other one makes its whole step on this tick, also one that a third hero ends earlier. So when three
        /// charge at once a hit can cross up to one step of air, 444 mm for Shoulder. It is the same for both teams.
        /// </remarks>
        private static int? FirstMet(HeroState[] heroes, Vec2[] starts, Vec2[] ends, int self, Vec2 step, out ImpactTime first)
        {
            int? found = null;
            first = default;
            for (int i = 0; i < heroes.Length; i++)
            {
                HeroState other = heroes[i];
                if (!other.IsAlive || other.Team == heroes[self].Team) continue;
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
