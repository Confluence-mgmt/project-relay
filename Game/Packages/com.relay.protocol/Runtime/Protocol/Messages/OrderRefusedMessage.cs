using System;
using Relay.Sim;

namespace Relay.Protocol
{
    /// <summary>
    /// The server did not do what an order asked. Only for the player who gave it, and only about his own hero and order.
    /// It must never carry a target, a place or anything else about an enemy, because he may not be able to see that one.
    /// An order that failed because of an enemy the player cannot see must get the same answer as one without a target.
    /// </summary>
    public sealed class OrderRefusedMessage : Message
    {
        public OrderRefusedMessage(int sequence, OrderRefusal reason)
        {
            Sequence = sequence;
            Reason = reason;
        }

        public override MessageType Type => MessageType.OrderRefused;

        /// <summary>
        /// The <see cref="CommandIntent.Sequence"/> of the order, as this connection counts. At most one refusal for each,
        /// not always in order: a cast that was kept for later can be refused after newer orders.
        /// </summary>
        public int Sequence { get; }

        public OrderRefusal Reason { get; }

        public static OrderRefusal ReasonOf(RejectReason reason) => reason switch
        {
            RejectReason.UnknownVerb => OrderRefusal.UnknownVerb,
            RejectReason.MissingTarget => OrderRefusal.NoSuchTarget,
            RejectReason.TargetIsAlly => OrderRefusal.TargetIsAlly,
            RejectReason.AimOutsideMap => OrderRefusal.OutsideMap,
            RejectReason.RateLimited => OrderRefusal.TooMany,
            RejectReason.UnknownLane => OrderRefusal.NoSuchLane,
            RejectReason.UnknownChoice => OrderRefusal.NoSuchChoice,
            _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "This reason has no number on the wire."),
        };

        public static OrderRefusal ReasonOf(CastRefusalReason reason) => reason switch
        {
            CastRefusalReason.NoAbility => OrderRefusal.NoAbility,
            CastRefusalReason.NotReady => OrderRefusal.NotReady,
            CastRefusalReason.Busy => OrderRefusal.Busy,
            CastRefusalReason.Disabled => OrderRefusal.Disabled,
            CastRefusalReason.NoRoom => OrderRefusal.NoRoom,
            CastRefusalReason.NoMark => OrderRefusal.NoMark,
            CastRefusalReason.NoTrail => OrderRefusal.NoTrail,
            _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "This reason has no number on the wire."),
        };

        /// <summary>They stand in the same order.</summary>
        public static OrderRefusal ReasonOf(ShopRefusal reason) => reason >= ShopRefusal.NotAtHome && reason <= ShopRefusal.NothingToUndo
            ? (OrderRefusal)((int)OrderRefusal.NotAtHome + (reason - ShopRefusal.NotAtHome))
            : throw new ArgumentOutOfRangeException(nameof(reason), reason, "This reason has no number on the wire.");

        /// <summary>For the shop window. <see cref="ShopRefusal.None"/> when it was about something else.</summary>
        public static ShopRefusal ShopReasonOf(OrderRefusal reason) => reason >= OrderRefusal.NotAtHome && reason <= OrderRefusal.NothingToUndo
            ? (ShopRefusal)((int)ShopRefusal.NotAtHome + (reason - OrderRefusal.NotAtHome))
            : ShopRefusal.None;

        internal override MessageRefusal Check()
        {
            if (Reason < OrderRefusal.UnknownVerb || Reason > OrderRefusal.CannotChoose) return MessageRefusal.UnknownEnum;
            return Sequence >= 1 ? MessageRefusal.None : MessageRefusal.OutOfRange;
        }

        internal override void Write(ref WireWriter writer)
        {
            writer.WriteI32(Sequence);
            writer.WriteU8((byte)Reason);
        }

        internal static MessageRefusal Read(ref WireReader reader, out Message? message)
        {
            int sequence = reader.ReadI32();
            message = new OrderRefusedMessage(sequence, (OrderRefusal)reader.ReadU8());
            return MessageRefusal.None;
        }
    }

    /// <summary>
    /// <see cref="RejectReason"/> and <see cref="CastRefusalReason"/> together, for the player it makes no difference.
    /// The numbers go over the wire. Add new ones at the end.
    /// </summary>
    public enum OrderRefusal : byte
    {
        /// <summary>The server's rules do not know this order.</summary>
        UnknownVerb = 1,

        /// <summary>An attack on nobody. Never says whether there is someone the player cannot see.</summary>
        NoSuchTarget = 2,

        TargetIsAlly = 3,

        OutsideMap = 4,

        /// <summary>Too many orders in a short time.</summary>
        TooMany = 5,

        /// <summary>The hero has nothing on this button.</summary>
        NoAbility = 6,

        /// <summary>No charge left, or too soon after the last one.</summary>
        NotReady = 7,

        /// <summary>The hero is in the middle of something else.</summary>
        Busy = 8,

        /// <summary>Stunned, or rooted for E.</summary>
        Disabled = 9,

        /// <summary>A wall cannot stand there.</summary>
        NoRoom = 10,

        /// <summary>A ping of a lane that does not exist.</summary>
        NoSuchLane = 11,

        // Of the shop, each as its ShopRefusal.
        NotAtHome = 12,
        TooLittleGold = 13,
        SlotsFull = 14,
        AlreadyOwned = 15,
        HasBoots = 16,
        NothingThere = 17,
        NothingToUndo = 18,

        /// <summary>Nobody is marked, or he is too far away or not seen. Never says which of them.</summary>
        NoMark = 19,

        /// <summary>There was no leap a moment ago that could be repeated.</summary>
        NoTrail = 20,

        /// <summary>There is no such choice.</summary>
        NoSuchChoice = 21,

        /// <summary>There is nothing to choose now, or he has chosen.</summary>
        CannotChoose = 22,
    }
}
