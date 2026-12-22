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

        /// <summary>The same for every event of one attack.</summary>
        public int CastId { get; }

        public int SourceId { get; }
        public int TargetId { get; }
        public SimEventKind Kind { get; }

        /// <summary>For <see cref="SimEventKind.Damage"/> the HP that was removed, never more than the target had. Otherwise 0.</summary>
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

        /// <summary>The attack released, but the target was out of reach. The attack timer still runs.</summary>
        Miss = 4,
    }

    [Flags]
    public enum SimEventFlags
    {
        None = 0,

        /// <summary>This damage took the target to 0 HP. A death has exactly one such event, and its source is the killer.</summary>
        Lethal = 1,
    }
}
