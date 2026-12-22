using Relay.Sim;

namespace Relay.Protocol
{
    /// <summary>
    /// Something that happened in the fight, for pictures and sound. Same fields as <see cref="SimEvent"/>,
    /// which only the simulation can make. A client never changes HP because of it: HP comes from snapshots.
    /// </summary>
    public sealed class CombatEventMessage : Message
    {
        public CombatEventMessage(int tick, int number, int castId, int sourceId, int targetId, SimEventKind kind, int amount, SimEventFlags flags)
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

        public override MessageType Type => MessageType.CombatEvent;

        /// <summary>The tick on which it happened.</summary>
        public int Tick { get; }

        /// <summary>Counts up through the whole match from 1 and never repeats. The receiver uses it to ignore copies.</summary>
        public int Number { get; }

        /// <summary>The same for every event of one attack.</summary>
        public int CastId { get; }

        public int SourceId { get; }

        public int TargetId { get; }

        public SimEventKind Kind { get; }

        /// <summary>The HP removed for <see cref="SimEventKind.Damage"/>, otherwise 0.</summary>
        public int Amount { get; }

        public SimEventFlags Flags { get; }

        public static CombatEventMessage From(SimEvent e) =>
            new CombatEventMessage(e.Tick, e.Number, e.CastId, e.SourceId, e.TargetId, e.Kind, e.Amount, e.Flags);

        internal override MessageRefusal Check()
        {
            if (Kind < SimEventKind.AttackStarted || Kind > SimEventKind.Miss) return MessageRefusal.UnknownEnum;
            if ((Flags & ~SimEventFlags.Lethal) != 0) return MessageRefusal.UnknownEnum;
            if (Tick < 0 || Number < 1 || CastId < 1 || !WireLimits.IsEntity(SourceId) || !WireLimits.IsEntity(TargetId)) return MessageRefusal.OutOfRange;
            if (Kind == SimEventKind.Damage) return Amount >= 1 ? MessageRefusal.None : MessageRefusal.OutOfRange;
            return Amount == 0 && Flags == SimEventFlags.None ? MessageRefusal.None : MessageRefusal.Contradiction;
        }

        internal override void Write(ref WireWriter writer)
        {
            writer.WriteI32(Tick);
            writer.WriteI32(Number);
            writer.WriteI32(CastId);
            writer.WriteI32(SourceId);
            writer.WriteI32(TargetId);
            writer.WriteU8((byte)Kind);
            writer.WriteI32(Amount);
            writer.WriteU8((byte)Flags);
        }

        internal static MessageRefusal Read(ref WireReader reader, out Message? message)
        {
            int tick = reader.ReadI32();
            int number = reader.ReadI32();
            int castId = reader.ReadI32();
            int sourceId = reader.ReadI32();
            int targetId = reader.ReadI32();
            var kind = (SimEventKind)reader.ReadU8();
            int amount = reader.ReadI32();
            var flags = (SimEventFlags)reader.ReadU8();
            message = new CombatEventMessage(tick, number, castId, sourceId, targetId, kind, amount, flags);
            return MessageRefusal.None;
        }
    }
}
