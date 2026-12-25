using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// All hits of heroes on heroes on one tick, as <see cref="SpecRules"/> wants to know them, and what is left to do after the last of them: stings and
    /// what a Sweep gives back. Made anew for every tick.
    /// </summary>
    internal sealed class SpecHits
    {
        private readonly int[] _health; // before the first hit, by seat
        private readonly int[] _heals = new int[WorldState.SeatCount];
        private readonly int[,] _stings = new int[WorldState.SeatCount, WorldState.SeatCount]; // on whom, by whom. Before defence

        /// <summary>What the hits of this tick set off on the ground.</summary>
        public SpecBursts Bursts { get; } = new SpecBursts();

        public SpecHits(WorldState world) => _health = Array.ConvertAll(world.Heroes, h => h.Hp);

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
            _stings[source.Seat, target.Seat] += done.StingDamage;
            if (done.OthersSoonerTicks > 0)
            {
                var hitBy = attacker.Sheet.Hero.Ability(hit.Amount).Slot;
                for (int i = 0; i < AbilitySlots.Count; i++) if ((AbilitySlot)i != hitBy) source.Hasten((AbilitySlot)i, done.OthersSoonerTicks, world.Tick);
            }
            if (done.LeapSoonerTicks > 0) source.Hasten(AbilitySlot.E, done.LeapSoonerTicks, world.Tick);
            if (done.IsBurst) Bursts.Note(source, target, hit.CastId);
            if (hit.Amount == AmountId.VexLeap && attacker.Has(UpgradeId.Arc)) SpecBursts.Arc(world, tick, source, target, hit.CastId);
            if (done.HealsWarrior) _heals[source.Seat] += SpecRules.SweepHeal(lost, attacker.Sheet, isCut: false);
            if (done.SlowBp > 0 && target.IsAlive && !SpecRules.IsSteady(victim, world.Tick))
            {
                HeroEffects.AddStatus(target, new Status(StatusKind.Slow, hit.SourceId, done.SlowBp, world.Tick + done.SlowTicks));
                tick.AddEvent(world, SimEventKind.StatusApplied, hit.CastId, hit.SourceId, hit.TargetId, (int)StatusKind.Slow);
            }
        }

        /// <summary>After all hits, or it would depend on their order who lives.</summary>
        public void Close(WorldState world, TickData tick)
        {
            foreach (var hero in world.Heroes)
            {
                if (hero.IsAlive && _heals[hero.Seat] > 0) hero.Hp = Math.Min(hero.MaxHp, hero.Hp + _heals[hero.Seat]);
            }
            foreach (var hero in world.Heroes)
            {
                for (int by = 0; by < WorldState.SeatCount; by++)
                {
                    if (_stings[hero.Seat, by] == 0 || !hero.IsAlive || world.Tick < hero.ImmuneEndTick) continue;
                    int health = hero.Hp;
                    foreach (var shield in hero.Shields) health += shield.Amount;
                    int damage = PassiveRules.WithoutKilling(StatFormulas.Damage(_stings[hero.Seat, by], DamageFormula.FullBp, DamageFormula.FullBp, hero.ResistTo(HitKind.Magic)), health);
                    if (damage == 0) continue;
                    int castId = world.TakeCastId(), source = by + EntityIds.FirstHero;
                    int shielded = HeroEffects.TakeFromShields(hero, damage);
                    if (shielded > 0) tick.AddEvent(world, SimEventKind.ShieldDamaged, castId, source, hero.EntityId, shielded);
                    if (damage == shielded) continue;
                    hero.Hp -= damage - shielded;
                    tick.AddEvent(world, SimEventKind.Damage, castId, source, hero.EntityId, damage - shielded);
                }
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
