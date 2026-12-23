using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// What the specs of Vex and Mira set off beside a hit: the third bolt and a jump that burst, bleeding, and a mark that goes on to the next one. All of it is a hit
    /// with <see cref="HitWay.Passive"/>, so it goes the same way as every other hit, no guard stops it, and it sets off nothing itself.
    /// </summary>
    internal sealed class SpecBursts
    {
        private readonly List<(HeroState Source, HeroState Target, int CastId)> _bolts = new List<(HeroState, HeroState, int)>();

        /// <summary>This bolt bursts at one of those it hits on this tick.</summary>
        public void Note(HeroState source, HeroState target, int castId) => _bolts.Add((source, target, castId));

        /// <summary>For each mage at the one of them who is nearest to her, or the one with the lowest id.</summary>
        /// <returns>Whether there are new hits.</returns>
        public bool Release(WorldState world, TickData tick)
        {
            int before = tick.Hits.Count;
            foreach (var hero in world.Heroes)
            {
                (HeroState Source, HeroState Target, int CastId)? first = null;
                foreach (var bolt in _bolts)
                    if (bolt.Source == hero && (first == null || (Away(bolt.Target), bolt.Target.EntityId).CompareTo((Away(first.Value.Target), first.Value.Target.EntityId)) < 0)) first = bolt;
                if (!(first is (HeroState source, HeroState target, int castId))) continue;
                Burst(world, tick, source, target.Position, castId, SpecTable.ChargeBurst);
                Hasten(source, SpecTable.ChargeSpeedBp, world.Tick + SpecTable.ChargeSpeedTicks);

                long Away(HeroState other) => (other.Position - hero.Position).LengthSquared;
            }
            _bolts.Clear();
            return tick.Hits.Count > before;
        }

        /// <summary>He has just jumped to his beacon, or back to where his leap began.</summary>
        public static void AfterJump(WorldState world, TickData tick, HeroState hero, Vec2 from, int castId)
        {
            if (!(hero.ForSpecs is SpecHero me)) return;
            if (hero.Spec.Spec == SpecId.Battlemage)
            {
                Burst(world, tick, hero, from, castId, SpecTable.SwapBurst);
                SpecRules.Swapped(me, world.Tick);
            }
            if (hero.Spec.Spec != SpecId.HitAndRun) return;
            Hasten(hero, SpecTable.GhostStepSpeedBp, world.Tick + SpecTable.GhostStepTicks);
            if (hero.Spec.Upgrade == UpgradeId.Slip) HeroEffects.FreeFromSlows(hero);
        }

        /// <summary>The wounds that bleed on this tick, before anybody is hit.</summary>
        public static void Bleed(WorldState world, TickData tick)
        {
            foreach (var hero in world.Heroes)
            {
                if (!hero.IsAlive) continue;
                var (damage, source) = SpecRules.Pulse(hero.Memory, world.Tick);
                if (damage > 0) tick.Hits.Add(new PendingHit(world.TakeCastId(), source, hero.EntityId, damage, canBeBlocked: false, way: HitWay.Passive));
            }
        }

        /// <summary>The nearest other enemy near the one he hit is marked, as if a cut had met him. Only one whom he sees, or the mark would tell of him.</summary>
        public static void Arc(WorldState world, TickData tick, HeroState hero, HeroState hit, int castId)
        {
            int ticks = hero.Def.Q?.Strikes?.MarkTicks ?? 0;
            if (ticks == 0) return;
            foreach (var other in world.Heroes)
                if (other != hit && other.Team == hit.Team && other.IsAlive && Ranges.InRange(hit.Position, other.Position, SpecTable.ArcMm) && Leaps.IsSeen(world, tick, hero, other))
                    tick.Marking.Add(new PendingHit(castId, hero.EntityId, other.EntityId, 0, toSource: hit.Position - other.Position, way: HitWay.Passive, markTicks: ticks));
        }

        private static void Burst(WorldState world, TickData tick, HeroState mage, Vec2 place, int castId, AbilityAmount amount)
        {
            int damage = mage.Sheet!.AmountOf(amount);
            HitStatus? slow = mage.Spec.Upgrade == UpgradeId.Backdraft ? new HitStatus(StatusKind.Slow, SpecTable.BackdraftSlowBp, SpecTable.BackdraftTicks) : (HitStatus?)null;
            for (int i = 0; i < world.UnitCount; i++)
            {
                UnitInfo unit = world.UnitAt(i);
                if (!unit.IsAlive || unit.IsStructure || !unit.IsHostileTo(mage.Team) || !Ranges.InRange(place, unit.Place, SpecTable.ChargeBurstMm)) continue;
                tick.Hits.Add(new PendingHit(castId, mage.EntityId, unit.Id, damage, toSource: place - unit.Place, status: slow, kind: amount.Hit!.Value, canBeBlocked: false, way: HitWay.Passive));
            }
        }

        /// <summary>The strongest counts.</summary>
        private static void Hasten(HeroState hero, int bonusBp, int endTick)
        {
            if (bonusBp >= (hero.SpeedBuff?.BonusBp ?? 0)) hero.SpeedBuff = new SpeedBuff(bonusBp, endTick);
        }
    }
}
