namespace Relay.Sim
{
    /// <summary>
    /// Basic attacks that land on contact. When each part runs and what it may change is in Stages.cs.
    /// <see cref="BasicAttackDef.ProjectileSpeedMmPerSec"/> is not used yet: projectiles come in Phase 2.
    /// </summary>
    public sealed class CombatStage : ICombatStage
    {
        /// <summary>How far past its range an attack still lands at release (SPEC section 11).</summary>
        public const int ReleaseGraceMm = 250;

        public void UpdateAttacks(WorldState world, TickData tick)
        {
            foreach (var hero in world.Heroes)
            {
                if (!hero.IsAlive) continue;

                var target = TargetOf(world, hero);
                if (hero.Order == OrderKind.Attack && target == null)
                {
                    hero.Order = OrderKind.None;
                    hero.OrderTargetId = EntityIds.None;
                    hero.MoveGoal = null;
                }

                if (hero.Windup is AttackWindup windup && windup.TargetId != target?.EntityId)
                {
                    hero.Windup = null;
                    tick.AddEvent(world, SimEventKind.AttackCancelled, windup.CastId, hero.EntityId, windup.TargetId);
                }

                if (target != null) Pursue(world, tick, hero, target);
            }
        }

        public void ReleaseAttacks(WorldState world, TickData tick)
        {
            foreach (var hero in world.Heroes)
            {
                if (!hero.IsAlive || !(hero.Windup is AttackWindup windup)) continue;

                var basic = hero.Def.Basic;
                if (world.Tick < windup.StartTick + basic.WindupTicks) continue;

                // Hit or miss, the attack is spent.
                hero.Windup = null;
                hero.AttackReadyTick = windup.StartTick + basic.PeriodTicks;

                var target = world.FindHero(windup.TargetId);
                if (target != null && Ranges.InRange(hero.Position, target.Position, basic.RangeMm + ReleaseGraceMm))
                    tick.Hits.Add(new PendingHit(windup.CastId, hero.EntityId, windup.TargetId, basic.Damage));
                else
                    tick.AddEvent(world, SimEventKind.Miss, windup.CastId, hero.EntityId, windup.TargetId);
            }
        }

        public void ResolveHits(WorldState world, TickData tick)
        {
            // One cast hits a target once, so no two hits compare as equal and the order is always the same.
            tick.Hits.Sort((a, b) => a.CastId != b.CastId ? a.CastId.CompareTo(b.CastId) : a.TargetId.CompareTo(b.TargetId));

            for (int i = 0; i < tick.Hits.Count; i++)
            {
                var hit = tick.Hits[i];
                var target = world.FindHero(hit.TargetId);
                if (target == null || !target.IsAlive) continue;

                // Nothing changes damage in Phase 1, so both multipliers are 100%.
                int damage = DamageFormula.Compute(hit.BaseDamage, DamageFormula.FullBp, DamageFormula.FullBp);
                int removed = damage < target.Hp ? damage : target.Hp;
                target.Hp -= removed;
                tick.AddEvent(world, SimEventKind.Damage, hit.CastId, hit.SourceId, hit.TargetId, removed,
                    target.IsAlive ? SimEventFlags.None : SimEventFlags.Lethal);
            }
        }

        /// <summary>The living enemy this hero is ordered to attack, null when there is none.</summary>
        private static HeroState? TargetOf(WorldState world, HeroState hero)
        {
            if (hero.Order != OrderKind.Attack) return null;
            var target = world.FindHero(hero.OrderTargetId);
            return target != null && target.IsAlive && target.Team != hero.Team ? target : null;
        }

        private static void Pursue(WorldState world, TickData tick, HeroState hero, HeroState target)
        {
            bool inRange = Ranges.InRange(hero.Position, target.Position, hero.Def.Basic.RangeMm);
            bool standStill = hero.Windup.HasValue || inRange;
            hero.MoveGoal = standStill ? (Vec2?)null : target.Position;
            if (hero.Windup.HasValue || !inRange || world.Tick < hero.AttackReadyTick) return;

            int castId = world.TakeCastId();
            hero.Windup = new AttackWindup(castId, target.EntityId, world.Tick);
            // On the very same spot there is nowhere to turn to.
            if (Direction.TryFrom(target.Position - hero.Position, out Direction facing)) hero.Facing = facing;
            tick.AddEvent(world, SimEventKind.AttackStarted, castId, hero.EntityId, target.EntityId);
        }
    }
}
