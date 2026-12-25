using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// What the hits of one tick leave to be done after the last of them, or it would depend on their order who lives: heals, then what Pact and Cinders do, then
    /// stings, which never kill. Specs and items write in it, and nobody sets anything off with what is in here (<see cref="HitWay.Passive"/>). Made anew for every tick.
    /// </summary>
    internal sealed class HitLedger
    {
        private readonly int[] _heals = new int[WorldState.SeatCount];
        private readonly int[] _helpers = new int[WorldState.SeatCount]; // whose ability healed him, a hero's id
        private readonly int[,] _stings = new int[WorldState.SeatCount, WorldState.SeatCount]; // on whom, by whom. Magic, before defence
        private readonly List<(int Seat, int CastId, int SourceId, HitKind Kind, int Damage)> _later = new List<(int, int, int, HitKind, int)>();

        /// <param name="amount">With heal power and healing cut.</param>
        public void Heal(int seat, int amount) => _heals[seat] += amount;

        /// <summary>The same from an ability of this hero, for whoever counts that (<see cref="PassiveRules.Helped"/>).</summary>
        public void HealByAbility(int seat, int amount, int helperId)
        {
            Heal(seat, amount);
            if (amount > 0) _helpers[seat] = helperId;
        }

        public void Sting(int onSeat, int bySeat, int beforeDefence) => _stings[onSeat, bySeat] += beforeDefence;

        /// <param name="castId">0 for a new one.</param>
        /// <param name="damage">After defence.</param>
        public void Later(int seat, int castId, int sourceId, HitKind kind, int damage) => _later.Add((seat, castId, sourceId, kind, damage));

        public void Close(WorldState world, TickData tick, ItemHits items)
        {
            foreach (var hero in world.Heroes)
            {
                if (_heals[hero.Seat] == 0 || !hero.IsAlive) continue;
                HeroEffects.Heal(world, tick, hero, _heals[hero.Seat]);
                if (world.FindHero(_helpers[hero.Seat]) is HeroState helper) HeroEffects.Help(world, helper, hero);
            }
            foreach (var (seat, castId, sourceId, kind, damage) in _later) Hurt(world, tick, world.Heroes[seat], castId, sourceId, kind, damage);
            foreach (var hero in world.Heroes)
            {
                for (int by = 0; by < WorldState.SeatCount; by++)
                {
                    if (_stings[hero.Seat, by] == 0) continue;
                    int health = hero.Hp;
                    foreach (var shield in hero.Shields) health += shield.Amount;
                    int damage = PassiveRules.WithoutKilling(items.DamageOf(world.Heroes[by], hero, HitKind.Magic, _stings[hero.Seat, by]), health);
                    if (damage > 0) Hurt(world, tick, hero, 0, by + EntityIds.FirstHero, HitKind.Magic, damage);
                }
            }
        }

        private static void Hurt(WorldState world, TickData tick, HeroState hero, int castId, int sourceId, HitKind kind, int damage)
        {
            if (!hero.IsAlive || world.Tick < hero.ImmuneEndTick) return;
            var hit = new PendingHit(castId == 0 ? world.TakeCastId() : castId, sourceId, hero.EntityId, 0, kind: kind, canBeBlocked: false, way: HitWay.Passive);
            CombatStage.Hurt(world, tick, hit, hero, damage);
            if (!hero.IsAlive) tick.Deaths.Add(new UnitDeath(hero.EntityId, UnitKind.Hero, hero.Team, hero.Position, hit.CastId, sourceId));
        }
    }
}
