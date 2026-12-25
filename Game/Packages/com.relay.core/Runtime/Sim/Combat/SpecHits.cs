using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// All hits of heroes on heroes on one tick, as <see cref="SpecRules"/> wants to know them. What is left to do after the last of them goes into the
    /// <see cref="HitLedger"/>: stings and what a Sweep gives back. Made anew for every tick.
    /// </summary>
    internal sealed class SpecHits
    {
        private readonly int[] _health; // before the first hit, by seat
        private readonly HitLedger _ledger;

        public SpecHits(WorldState world, HitLedger ledger) => (_health, _ledger) = (Array.ConvertAll(world.Heroes, h => h.Hp), ledger);

        /// <param name="counts">False for a hit that no spec cares for.</param>
        public SpecChange Before(WorldState world, in PendingHit hit, HeroState target, out bool counts)
        {
            counts = TryMake(world, hit, target, 0, out var made, out var attacker, out var victim);
            return counts ? SpecRules.Before(made, attacker, victim) : default;
        }

        public void Blocked(WorldState world, in PendingHit hit, HeroState target)
        {
            if (TryMake(world, hit, target, 0, out var made, out var attacker, out var victim)) SpecRules.Blocked(made, attacker, victim);
        }

        /// <param name="before">All of the damage before armor.</param>
        /// <param name="lost">The health it took.</param>
        public void After(WorldState world, TickData tick, in PendingHit hit, HeroState target, int before, int lost)
        {
            if (!TryMake(world, hit, target, before, out var made, out var attacker, out var victim)) return;
            var source = world.FindHero(hit.SourceId)!;
            var done = SpecRules.After(made, attacker, victim);
            _ledger.Sting(source.Seat, target.Seat, done.StingDamage);
            if (done.LeapSoonerTicks > 0) source.Hasten(AbilitySlot.E, done.LeapSoonerTicks, world.Tick);
            if (done.HealsWarrior) _ledger.HealByAbility(source.Seat, SpecRules.SweepHeal(lost, attacker.Sheet, source.Passives.IsHealingCut(world.Tick)), source.EntityId);
            if (done.SlowBp > 0 && target.IsAlive && !SpecRules.IsSteady(victim, world.Tick))
            {
                HeroEffects.AddStatus(target, new Status(StatusKind.Slow, hit.SourceId, done.SlowBp, world.Tick + done.SlowTicks));
                tick.AddEvent(world, SimEventKind.StatusApplied, hit.CastId, hit.SourceId, hit.TargetId, (int)StatusKind.Slow);
            }
        }

        private bool TryMake(WorldState world, in PendingHit hit, HeroState target, int before, out SpecHit made, out SpecHero attacker, out SpecHero victim)
        {
            (made, attacker, victim) = (default, default, default);
            if (hit.Wave != WaveKind.None || hit.Way == HitWay.Ability && hit.Amount == default) return false;
            if (!(world.FindHero(hit.SourceId) is HeroState source) || source.Team == target.Team) return false;
            if (!(source.ForSpecs is SpecHero his) || !(target.ForSpecs is SpecHero theirs)) return false;
            (attacker, victim) = (his, theirs);
            made = new SpecHit(new HeroHit(world.Tick, hit.CastId, hit.Way, hit.Kind), hit.Amount, hit.DistanceSquared, _health[target.Seat], before, hit.IsSecond);
            return true;
        }
    }
}
