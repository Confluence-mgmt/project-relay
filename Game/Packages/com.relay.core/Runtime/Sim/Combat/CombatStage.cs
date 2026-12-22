using System;

namespace Relay.Sim
{
    /// <summary>
    /// Basic attacks up to their release, and what every hit does. When each part runs and what it may change is in Stages.cs.
    /// The rules for shields, statuses and pushes are in <see cref="HeroEffects"/>.
    /// The shot of a ranged basic then flies in <see cref="ProjectileStage"/>.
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
                // Who may walk during a cast may also follow a target (ruling R33).
                if (hero.CastWalkingBp == 0 || hero.Has(StatusKind.Stun))
                {
                    CancelWindup(world, tick, hero);
                    continue;
                }

                var target = TargetOf(world, hero);
                if (hero.Order == OrderKind.Attack && target == null)
                {
                    hero.Order = OrderKind.None;
                    hero.OrderTargetId = EntityIds.None;
                    hero.MoveGoal = null;
                }

                if (hero.Windup?.TargetId != target?.EntityId) CancelWindup(world, tick, hero);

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

                // Only a blow checks its reach again (SPEC section 11). A shot leaves, and follows.
                if (basic.ProjectileSpeedMmPerSec > 0)
                {
                    world.FireFollowingShot(hero, windup.CastId, windup.TargetId);
                    continue;
                }

                var target = world.FindHero(windup.TargetId);
                if (target != null && Ranges.InRange(hero.Position, target.Position, basic.RangeMm + ReleaseGraceMm))
                    tick.Hits.Add(new PendingHit(windup.CastId, hero.EntityId, windup.TargetId, basic.Damage,
                        hero.AttackerBp, toSource: hero.Position - target.Position));
                else
                    tick.AddEvent(world, SimEventKind.Miss, windup.CastId, hero.EntityId, windup.TargetId);
            }
        }

        public void ResolveHits(WorldState world, TickData tick)
        {
            // One cast hits a target once per tick, so no two hits compare as equal and the order is always the same.
            tick.Hits.Sort((a, b) =>
            {
                int order = a.Time.CompareTo(b.Time);
                if (order == 0) order = a.CastId.CompareTo(b.CastId);
                return order != 0 ? order : a.TargetId.CompareTo(b.TargetId);
            });

            for (int i = 0; i < tick.Hits.Count; i++)
            {
                var target = world.FindHero(tick.Hits[i].TargetId);
                if (target != null && target.IsAlive) Resolve(world, tick, tick.Hits[i], target);
            }
        }

        private static void Resolve(WorldState world, TickData tick, in PendingHit hit, HeroState target)
        {
            // Nothing lowers the damage a hero takes yet, so the second multiplier is 100%.
            int damage = DamageFormula.Compute(hit.BaseDamage, hit.AttackerBp, DamageFormula.FullBp);
            if (TryBlock(world, target, hit.ToSource, damage))
            {
                tick.AddEvent(world, SimEventKind.Blocked, hit.CastId, hit.SourceId, hit.TargetId, damage);
                return;
            }

            int shielded = HeroEffects.TakeFromShields(target, damage);
            if (shielded > 0) tick.AddEvent(world, SimEventKind.ShieldDamaged, hit.CastId, hit.SourceId, hit.TargetId, shielded);

            int removed = Math.Min(damage - shielded, target.Hp);
            if (removed > 0)
            {
                target.Hp -= removed;
                tick.AddEvent(world, SimEventKind.Damage, hit.CastId, hit.SourceId, hit.TargetId, removed,
                    target.IsAlive ? SimEventFlags.None : SimEventFlags.Lethal);

                if (target.IsAlive && (long)target.Hp * DamageFormula.FullBp < (long)target.Def.MaxHp * hit.ExecuteBelowBp)
                {
                    int left = target.Hp;
                    target.Hp = 0;
                    tick.AddEvent(world, SimEventKind.Executed, hit.CastId, hit.SourceId, hit.TargetId, left, SimEventFlags.Lethal);
                }
            }
            if (!target.IsAlive) return;

            if (hit.Status is HitStatus status)
            {
                HeroEffects.AddStatus(target, new Status(status.Kind, hit.SourceId, status.AmountBp, world.Tick + status.Ticks));
                tick.AddEvent(world, SimEventKind.StatusApplied, hit.CastId, hit.SourceId, hit.TargetId, (int)status.Kind);
            }
            if (hit.Push is HitPush push) HeroEffects.Push(target, push, tick.Terrain, world.Tick);
        }

        /// <summary>
        /// Uses up an open guard if the hit comes from its front, and turns the damage into a bonus. The new bonus always
        /// takes the place of the old one, so a block too small for a step leaves none.
        /// </summary>
        private static bool TryBlock(WorldState world, HeroState target, Vec2 toSource, int damage)
        {
            if (!(target.Guard is GuardWindow open) || !(target.Def.W?.Guard is GuardDef guard)) return false;
            if (!Angles.WithinHalfAngle(open.Facing, toSource, guard.HalfAngleDegrees)) return false;

            target.Guard = null;
            long bonusBp = Math.Min(guard.MaxBonusBp, (long)(damage / guard.DamagePerStep) * guard.BonusBpPerStep);
            target.DamageBuff = bonusBp > 0 ? new DamageBuff((int)bonusBp, world.Tick + guard.BuffTicks) : (DamageBuff?)null;
            return true;
        }

        /// <summary>No hit and no timer. Does nothing without a windup.</summary>
        private static void CancelWindup(WorldState world, TickData tick, HeroState hero)
        {
            if (!(hero.Windup is AttackWindup windup)) return;
            hero.Windup = null;
            tick.AddEvent(world, SimEventKind.AttackCancelled, windup.CastId, hero.EntityId, windup.TargetId);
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
            // A cast that waits comes first. A basic started now would only make it impossible (ruling R20).
            if (hero.Windup.HasValue || hero.Cast.HasValue || hero.BufferedCast.HasValue || !inRange || world.Tick < hero.AttackReadyTick) return;

            int castId = world.TakeCastId();
            hero.Windup = new AttackWindup(castId, target.EntityId, world.Tick);
            // On the very same spot there is nowhere to turn to.
            if (Direction.TryFrom(target.Position - hero.Position, out Direction facing)) hero.Facing = facing;
            tick.AddEvent(world, SimEventKind.AttackStarted, castId, hero.EntityId, target.EntityId);
        }
    }
}
