using System;

namespace Relay.Sim
{
    /// <summary>
    /// Something that happened, for screens, sounds and logs (SPEC section 21, CombatEvent).
    /// Reading events never changes state. Make them with <see cref="TickData.AddEvent"/>.
    /// </summary>
    public readonly struct SimEvent
    {
        internal SimEvent(int tick, int number, int castId, int sourceId, int targetId, SimEventKind kind, int amount, SimEventFlags flags)
        {
            Tick = tick;
            Number = number;
            CastId = castId;
            SourceId = sourceId;
            TargetId = targetId;
            Kind = kind;
            Amount = amount;
            Flags = flags;
        }

        public int Tick { get; }

        /// <summary>Counts up through the whole match from 1, never repeats. A receiver uses it to ignore copies.</summary>
        public int Number { get; }

        /// <summary>The same for every event of one attack or cast. For what a hit does to its target, the cast id of that hit.</summary>
        public int CastId { get; }

        public int SourceId { get; }
        public int TargetId { get; }
        public SimEventKind Kind { get; }

        /// <summary>
        /// For <see cref="SimEventKind.Damage"/> the HP that was removed, never more than the target had.
        /// The ability kinds say below what it is for them. Otherwise 0.
        /// </summary>
        public int Amount { get; }

        public SimEventFlags Flags { get; }
    }

    /// <summary>The numbers go over the wire. Add new ones at the end.</summary>
    public enum SimEventKind
    {
        /// <summary>A windup began.</summary>
        AttackStarted = 1,

        /// <summary>A windup ended before its release. No hit and no attack timer.</summary>
        AttackCancelled = 2,

        /// <summary>The target lost HP.</summary>
        Damage = 3,

        /// <summary>The attack released, but the target was out of reach, or its shot gave up on the way. The attack timer still runs.</summary>
        Miss = 4,

        // For the three cast kinds the amount is the AbilitySlot as a number, and there is no target.

        /// <summary>A cast was accepted. Instant ones have only this event.</summary>
        CastStarted = 5,

        /// <summary>A strike landed its blow, on anyone or no one, or a shot was fired. Once for each.</summary>
        CastReleased = 6,

        /// <summary>
        /// The cast ended before everything was out: by a stun, or a block that is held by its own hero (<see cref="GuardDef.IsHeld"/>). The cooldown
        /// stays spent.
        /// </summary>
        CastCancelled = 7,

        /// <summary>The target's guard took the hit. The amount is the damage it would have done.</summary>
        Blocked = 8,

        /// <summary>The target got a shield of this amount, after the limit.</summary>
        ShieldGained = 9,

        /// <summary>The target's shields took this much of a hit. A Damage event follows if HP was lost too.</summary>
        ShieldDamaged = 10,

        /// <summary>The target got a status. The amount is the <see cref="StatusKind"/> as a number.</summary>
        StatusApplied = 11,

        /// <summary>The target survived the damage but was low enough to be finished off. The amount is the HP it had left. Always lethal.</summary>
        Executed = 12,

        /// <summary>The source has marked the target (<see cref="HeroMark"/>), and nobody else any more. The amount is for how many ticks.</summary>
        Marked = 13,

        /// <summary>The target got this much health back from an ability, never more than it had lost. The source can be the target.</summary>
        HealthGained = 14,
    }

    [Flags]
    public enum SimEventFlags
    {
        None = 0,

        /// <summary>This took the target to 0 HP. A death has exactly one such event, and its source is the killer.</summary>
        Lethal = 1,

        /// <summary>For Damage and ShieldDamaged: this hit was a crit. Nobody learns of it before (ruling R123).</summary>
        Crit = 2,

        /// <summary>For Damage and ShieldDamaged: a passive did it, of an item or a spec, and no hit. Nobody's minions and gates come to help for it.</summary>
        Passive = 4,
    }
}
