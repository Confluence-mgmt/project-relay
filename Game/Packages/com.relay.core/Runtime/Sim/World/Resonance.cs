using System;

namespace Relay.Sim
{
    /// <summary>A round field on the ground that beats a few times: each beat hurts every enemy in it and heals every friend. No guard stops it.</summary>
    public readonly struct ResonanceDef
    {
        public ResonanceDef(int startTick, int everyTicks, int pulses, int radiusMm, int rangeMm, int damage, int heal, AmountId amount = default, AmountId healAmount = default)
        {
            if (startTick < 1) throw new ArgumentOutOfRangeException(nameof(startTick));
            if (everyTicks < 1) throw new ArgumentOutOfRangeException(nameof(everyTicks));
            if (pulses < 1) throw new ArgumentOutOfRangeException(nameof(pulses));
            if (radiusMm < 1 || radiusMm > MostRadiusMm) throw new ArgumentOutOfRangeException(nameof(radiusMm));
            if (rangeMm < 1) throw new ArgumentOutOfRangeException(nameof(rangeMm));
            if (damage < 1) throw new ArgumentOutOfRangeException(nameof(damage));
            if (heal < 1) throw new ArgumentOutOfRangeException(nameof(heal));
            StartTick = startTick;
            EveryTicks = everyTicks;
            Pulses = pulses;
            RadiusMm = radiusMm;
            RangeMm = rangeMm;
            Damage = damage;
            Heal = heal;
            Amount = amount;
            HealAmount = healAmount;
        }

        public const int MostRadiusMm = 20_000;

        /// <summary>The field is there from this tick of the cast on. Until then it is only announced, and a stun takes it away.</summary>
        public int StartTick { get; }

        /// <summary>From the start to the first beat, and from each beat to the next.</summary>
        public int EveryTicks { get; }

        public int Pulses { get; }
        public int RadiusMm { get; }

        /// <summary>From the hero to its middle, at most.</summary>
        public int RangeMm { get; }

        /// <summary>Of each beat, to every enemy hero, minion and camp in it.</summary>
        public int Damage { get; }

        /// <summary>Of each beat, for every hero of the own team in it, its owner too.</summary>
        public int Heal { get; }

        /// <summary>As <see cref="StrikeDef.Amount"/>.</summary>
        public AmountId Amount { get; }

        public AmountId HealAmount { get; }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(StartTick);
            hasher.Add(EveryTicks);
            hasher.Add(Pulses);
            hasher.Add(RadiusMm);
            hasher.Add(RangeMm);
            hasher.Add(Damage);
            hasher.Add(Heal);
            hasher.Add((int)Amount);
            hasher.Add((int)HealAmount);
        }
    }

    /// <summary>
    /// A field on the map (<see cref="ResonanceDef"/>). It stays where it is, and what it does was fixed when it was cast. It is gone after its last beat, or at once when its owner
    /// dies (SPEC section 11: death clears owned zones).
    /// </summary>
    public readonly struct Resonance
    {
        internal Resonance(Team team, int ownerId, int castId, Vec2 place, int startTick, int everyTicks, int pulses, int radiusMm, int attackerBp, (int Damage, HitKind Kind) hit, int heal)
        {
            Team = team;
            OwnerId = ownerId;
            CastId = castId;
            Place = place;
            StartTick = startTick;
            EveryTicks = everyTicks;
            Pulses = pulses;
            RadiusMm = radiusMm;
            AttackerBp = attackerBp;
            Hit = hit;
            Heal = heal;
        }

        public Team Team { get; }
        public int OwnerId { get; }
        public int CastId { get; }

        /// <summary>Its middle.</summary>
        public Vec2 Place { get; }

        public int StartTick { get; }
        public int EveryTicks { get; }
        public int Pulses { get; }
        public int RadiusMm { get; }
        public int AttackerBp { get; }

        /// <summary>Of each beat, before any defence.</summary>
        public (int Damage, HitKind Kind) Hit { get; }

        public int Heal { get; }

        /// <summary>The first tick without it. It is still there for its last beat.</summary>
        public int EndTick => StartTick + EveryTicks * Pulses + 1;

        public bool BeatsOn(int tick) => tick > StartTick && tick < EndTick && (tick - StartTick) % EveryTicks == 0;

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add((int)Team);
            hasher.Add(OwnerId);
            hasher.Add(CastId);
            hasher.Add(Place.X);
            hasher.Add(Place.Y);
            hasher.Add(StartTick);
            hasher.Add(EveryTicks);
            hasher.Add(Pulses);
            hasher.Add(RadiusMm);
            hasher.Add(AttackerBp);
            hasher.Add(Hit.Damage);
            hasher.Add((int)Hit.Kind);
            hasher.Add(Heal);
        }
    }
}
