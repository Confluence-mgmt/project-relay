using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// What the passives of items do to the hits of one tick, as <see cref="PassiveRules"/> says. It stands beside <see cref="SpecHits"/>, and <see cref="CombatStage"/> asks
    /// both at the same moments, the spec first: before the damage, when a guard stops a hit, and after it. What several add is added up, so the order changes nothing,
    /// but it is always the same. Whoever is near whom, and with how much health, is as it was before the first hit. Made anew for every tick.
    /// </summary>
    internal sealed class ItemHits
    {
        private readonly AuraHero[][] _teams = new AuraHero[2][];
        private readonly int[] _health;
        private readonly HitLedger _ledger;
        private readonly Dictionary<int, AnswerChoice[]> _answers = new Dictionary<int, AnswerChoice[]>(); // by hero

        public ItemHits(WorldState world, HitLedger ledger)
        {
            _ledger = ledger;
            _health = Array.ConvertAll(world.Heroes, h => h.Hp);
            foreach (var team in new[] { Team.Blue, Team.Red })
                _teams[(int)team - (int)Team.Blue] = Array.ConvertAll(Array.FindAll(world.Heroes, h => h.Team == team), h => new AuraHero(h.EntityId, h.Position, h.IsAlive, h.Owned));
        }

        /// <summary>Whether somebody burns or heals on this tick, even if nobody is hit.</summary>
        public static bool HasPulse(WorldState world)
        {
            foreach (var hero in world.Heroes)
                if (hero.IsAlive && (hero.Passives.IsBurning(world.Tick) || hero.Owned.Has(ItemPassive.SlowBlood))) return true;
            return false;
        }

        /// <summary>Before the first hit. It is done after the last.</summary>
        public void Pulse(WorldState world)
        {
            foreach (var hero in world.Heroes)
            {
                if (!hero.IsAlive || !(hero.ForItems is ItemHero me)) continue;
                var pulse = PassiveRules.Pulse(world.Tick, me);
                _ledger.Heal(hero.Seat, pulse.Heal);
                if (pulse.BurnDamage > 0) _ledger.Later(hero.Seat, 0, pulse.BurnSourceId, HitKind.Magic, DamageOf(world.FindHero(pulse.BurnSourceId)!, hero, HitKind.Magic, pulse.BurnDamage));
            }
        }

        /// <summary>What the passives of both change. The damage goes after a crit.</summary>
        public HitChange Before(WorldState world, TickData tick, in PendingHit hit, HeroState target) =>
            TryMake(world, tick, hit, target, out var made, out var attacker, out var victim) ? PassiveRules.Before(made, attacker, victim) : default;

        /// <summary>What a banner takes off for him, from whomever it comes.</summary>
        public int OathBp(HeroState target, HitKind kind) => kind == HitKind.True ? 0 : PassiveRules.OathBp(target.EntityId, TeamOf(target));

        /// <summary>His friend takes a part of it, with everything the attacker multiplies with.</summary>
        /// <returns>What is left for him, before defence.</returns>
        public (int Damage, int More) Share(WorldState world, in PendingHit hit, HeroState target, int damage, int attackerBp, int more, int moreBp)
        {
            if (hit.Wave != WaveKind.None || !(world.FindHero(hit.SourceId) is HeroState source) || source.Team == target.Team) return (damage, more);
            var one = PassiveRules.Pact(damage, hit.Way, hit.Kind, target.EntityId, TeamOf(target));
            if (one.HeroId == EntityIds.None) return (damage, more);
            var other = PassiveRules.Pact(more, hit.Way, hit.Kind, target.EntityId, TeamOf(target));
            var friend = world.FindHero(one.HeroId)!;
            _ledger.Later(friend.Seat, hit.CastId, hit.SourceId, hit.Kind, DamageOf(source, friend, hit.Kind, one.Damage, attackerBp)
                + (other.Damage == 0 ? 0 : DamageOf(source, friend, hit.Kind, other.Damage, moreBp)));
            return (damage - one.Damage, more - other.Damage);
        }

        public void Blocked(WorldState world, TickData tick, in PendingHit hit, HeroState target)
        {
            if (TryMake(world, tick, hit, target, out var made, out _, out var blocker)) PassiveRules.Blocked(made, blocker);
        }

        /// <summary>It has landed.</summary>
        public void After(WorldState world, TickData tick, in PendingHit hit, HeroState target)
        {
            if (!TryMake(world, tick, hit, target, out var made, out var attacker, out var victim)) return;
            var done = PassiveRules.After(made, attacker, victim);
            if (done.StingDamage > 0) _ledger.Sting(attacker.HeroId - EntityIds.FirstHero, target.Seat, done.StingDamage);
            if (done.SlowBp == 0 || !target.IsAlive || target.ForSpecs is SpecHero he && SpecRules.IsSteady(he, world.Tick)) return;
            HeroEffects.AddStatus(target, new Status(StatusKind.Slow, hit.SourceId, done.SlowBp, world.Tick + done.SlowTicks));
            tick.AddEvent(world, SimEventKind.StatusApplied, hit.CastId, hit.SourceId, hit.TargetId, (int)StatusKind.Slow);
        }

        /// <summary>Lifesteal, for the basics of heroes on anybody.</summary>
        /// <param name="lost">The health it really took.</param>
        public static void Steal(WorldState world, HitLedger ledger, in PendingHit hit, int lost)
        {
            if (hit.Way != HitWay.Basic || lost == 0 || !(world.FindHero(hit.SourceId)?.ForItems is ItemHero he)) return;
            // Heal power is for what abilities heal and shield. The cut counts for this too.
            ledger.Heal(he.HeroId - EntityIds.FirstHero, StatFormulas.Healing(StatFormulas.Lifesteal(lost, he.Sheet[StatKind.Lifesteal]), 0, he.Memory.IsHealingCut(world.Tick)));
        }

        /// <summary>Of a passive, after defence.</summary>
        public int DamageOf(HeroState source, HeroState target, HitKind kind, int beforeDefence, int attackerBp = DamageFormula.FullBp) =>
            StatFormulas.Damage(beforeDefence, attackerBp, DamageFormula.FullBp - OathBp(target, kind), CombatStage.ResistAgainst(source, target, kind));

        private AuraHero[] TeamOf(HeroState hero) => _teams[(int)hero.Team - (int)Team.Blue];

        /// <returns>False for what no passive cares for: the Smith's waves, and everything that is not a hero's hit on an enemy.</returns>
        private bool TryMake(WorldState world, TickData tick, in PendingHit hit, HeroState target, out HeroHit made, out ItemHero attacker, out ItemHero victim)
        {
            (made, attacker, victim) = (default, default, default);
            if (hit.Wave != WaveKind.None || !(world.FindHero(hit.SourceId) is HeroState source) || source.Team == target.Team) return false;
            if (!(source.ForItems is ItemHero his) || !(target.ForItems is ItemHero theirs)) return false;
            (attacker, victim) = (his, theirs);
            made = new HeroHit(world.Tick, hit.CastId, hit.Way, hit.Kind, MayAnswer(world, tick, hit, source, target));
            return true;
        }

        private bool MayAnswer(WorldState world, TickData tick, in PendingHit hit, HeroState source, HeroState target)
        {
            if (hit.Kind != HitKind.Physical || !source.Owned.Has(ItemPassive.Answer)) return true;
            if (!_answers.TryGetValue(source.EntityId, out var all))
            {
                var found = new List<AnswerChoice>();
                foreach (var other in tick.Hits)
                    if (other.SourceId == source.EntityId && other.Kind == HitKind.Physical && other.Wave == WaveKind.None && world.FindHero(other.TargetId) is HeroState foe
                        && _health[foe.Seat] > 0 && world.Tick >= foe.ImmuneEndTick) found.Add(Choice(other.CastId, foe));
                _answers[source.EntityId] = all = found.ToArray();
            }
            return PassiveRules.MayAnswer(Choice(hit.CastId, target), all);

            AnswerChoice Choice(int castId, HeroState foe) =>
                new AnswerChoice(castId, foe.EntityId, (PlaceOf(source) - PlaceOf(foe)).LengthSquared, _health[foe.Seat], foe.MaxHp);
        }

        // A push on this tick does not count yet.
        private Vec2 PlaceOf(HeroState hero) => Array.Find(TeamOf(hero), h => h.HeroId == hero.EntityId).Place;
    }
}
