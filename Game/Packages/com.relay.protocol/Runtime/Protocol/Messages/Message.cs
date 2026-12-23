namespace Relay.Protocol
{
    /// <summary>
    /// One message between a game and the server (SPEC section 21). A plain value that never changes.
    /// Making one checks nothing. <see cref="MessageCodec"/> checks every field, both when sending and when receiving,
    /// so a message that came out of <see cref="MessageCodec.Decode"/> is always well formed.
    /// </summary>
    public abstract class Message
    {
        private protected Message() { }

        public abstract MessageType Type { get; }

        /// <summary>The one place for the rules about this message's values.</summary>
        internal abstract MessageRefusal Check();

        /// <summary>Only called after <see cref="Check"/> passed.</summary>
        internal abstract void Write(ref WireWriter writer);
    }

    /// <summary>The numbers go over the wire. Add new ones at the end.</summary>
    public enum MessageType : byte
    {
        Join = 1,
        Command = 2,
        Snapshot = 3,
        CombatEvent = 4,
        Finish = 5,
        Seat = 6,
        JoinRefused = 7,
        OrderRefused = 8,
        SnapshotAck = 9,
        Announcement = 10,
        LineUp = 11,
        Scores = 12,
        SmithEvent = 13,
    }

    /// <summary>Which side a message came from. The receiver knows this from the connection.</summary>
    public enum MessageSender
    {
        Client = 0,
        Server = 1,
    }

    /// <summary>Why a message was refused.</summary>
    public enum MessageRefusal
    {
        /// <summary>It was not refused.</summary>
        None = 0,

        /// <summary>The other side speaks another protocol version. Nothing after the version was looked at.</summary>
        WrongVersion,

        UnknownType,

        /// <summary>A known message, but this side of the connection may not send it.</summary>
        WrongSender,

        /// <summary>Cut short, too long, or a length inside that does not fit.</summary>
        BadLength,

        /// <summary>A value that is not in its list, such as a verb nobody defined.</summary>
        UnknownEnum,

        /// <summary>Too many or too few commands or heroes.</summary>
        BadCount,

        /// <summary>A number that can never be right: an id, a tick, a place or an amount.</summary>
        OutOfRange,

        /// <summary>Command sequences or entity ids that do not follow one after the other.</summary>
        BadOrder,

        /// <summary>Fields that cannot be true together, such as a void match with a normal ending.</summary>
        Contradiction,

        /// <summary>Only when sending: the caller's buffer is too small.</summary>
        BufferTooSmall,
    }
}
