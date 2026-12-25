using Relay.Sim;

namespace Relay.Protocol
{
    /// <summary>
    /// Something that happened in the fight, for pictures and sound. Same fields as <see cref="SimEvent"/>,
    /// which only the simulation can make. A player is told only of what he may know: the server leaves out or blanks the ids
    /// of those he does not see, and gives events and casts numbers of their own, because a gap in the numbers of the match
    /// would tell him that somebody he does not see did something. A client never changes HP because of it: HP comes from snapshots.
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

        /// <summary>Counts up from 1 without a gap through all that this team was told, and never repeats. The receiver uses it to ignore copies.</summary>
        public int Number { get; }

        /// <summary>The same for every event of one attack or cast. When the source is not seen it is a new one, that belongs to no cast seen before.</summary>
        public int CastId { get; }

        /// <summary><see cref="EntityIds.None"/> when something is done to the target by someone the player does not see.</summary>
        public int SourceId { get; }

        /// <summary><see cref="EntityIds.None"/> for the three cast kinds, which are about the source alone, and for an attack on someone the player does not see.</summary>
        public int TargetId { get; }

        public SimEventKind Kind { get; }

        /// <summary>What it means depends on the kind, see <see cref="SimEventKind"/>. 0 where it says nothing.</summary>
        public int Amount { get; }

        public SimEventFlags Flags { get; }

        /// <summary>The whole truth, for the server's own books. Not for a player.</summary>
        public static CombatEventMessage From(SimEvent e) =>
            new CombatEventMessage(e.Tick, e.Number, e.CastId, e.SourceId, e.TargetId, e.Kind, e.Amount, e.Flags);

        internal override MessageRefusal Check()
        {
            if (Kind < SimEventKind.AttackStarted || Kind > SimEventKind.HealthGained) return MessageRefusal.UnknownEnum;
            if ((Flags & ~(SimEventFlags.Lethal | SimEventFlags.Crit | SimEventFlags.Passive)) != 0) return MessageRefusal.UnknownEnum;
            if (Tick < 0 || Number < 1 || CastId < 1 || !WireLimits.IsEntityOrNone(SourceId) || !WireLimits.IsEntityOrNone(TargetId)) return MessageRefusal.OutOfRange;

            bool isCast = Kind == SimEventKind.CastStarted || Kind == SimEventKind.CastReleased || Kind == SimEventKind.CastCancelled;
            if (isCast && TargetId != EntityIds.None) return MessageRefusal.Contradiction;
            // What somebody does always has a source, and what is done to somebody always has a target.
            bool isAttack = Kind == SimEventKind.AttackStarted || Kind == SimEventKind.AttackCancelled;
            if (!isCast && !isAttack && TargetId == EntityIds.None) return MessageRefusal.OutOfRange;
            if ((isCast || isAttack || Kind == SimEventKind.Miss) && SourceId == EntityIds.None) return MessageRefusal.OutOfRange;

            // Damage may be lethal, an execute always is, and nothing else can kill.
            bool isLethal = (Flags & SimEventFlags.Lethal) != 0;
            // How it was done is told of damage only, and no passive is a crit.
            var how = Flags & ~SimEventFlags.Lethal;
            if (how != 0 && Kind != SimEventKind.Damage && Kind != SimEventKind.ShieldDamaged || how == (SimEventFlags.Crit | SimEventFlags.Passive)) return MessageRefusal.Contradiction;
            if (Kind == SimEventKind.Executed ? !isLethal : isLethal && Kind != SimEventKind.Damage) return MessageRefusal.Contradiction;
            return CheckAmount();
        }

        private MessageRefusal CheckAmount()
        {
            switch (Kind)
            {
                case SimEventKind.CastStarted:
                case SimEventKind.CastReleased:
                case SimEventKind.CastCancelled:
                    return Amount >= (int)AbilitySlot.Q && Amount <= (int)AbilitySlot.R ? MessageRefusal.None : MessageRefusal.UnknownEnum;
                case SimEventKind.StatusApplied:
                    return Amount >= (int)StatusKind.Slow && Amount <= (int)StatusKind.Taunt ? MessageRefusal.None : MessageRefusal.UnknownEnum;
                case SimEventKind.Blocked:
                    // A hit too weak to do anything can be blocked too.
                    return Amount >= 0 ? MessageRefusal.None : MessageRefusal.OutOfRange;
                case SimEventKind.Damage:
                case SimEventKind.ShieldGained:
                case SimEventKind.ShieldDamaged:
                case SimEventKind.Executed:
                case SimEventKind.Marked:
                case SimEventKind.HealthGained:
                    return Amount >= 1 ? MessageRefusal.None : MessageRefusal.OutOfRange;
                default:
                    return Amount == 0 ? MessageRefusal.None : MessageRefusal.Contradiction;
            }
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
