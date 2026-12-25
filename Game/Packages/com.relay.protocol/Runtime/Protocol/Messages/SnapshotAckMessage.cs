namespace Relay.Protocol
{
    /// <summary>
    /// Which full snapshot the client holds, so that the server can send only what differs from it. It is about what arrived,
    /// not about the match: the server only looks it up among the snapshots it sent to this very connection.
    /// </summary>
    public sealed class SnapshotAckMessage : Message
    {
        /// <summary>The tick that asks for a full snapshot, because the one that a delta builds on is not here.</summary>
        public const int NeedsFull = -1;

        public SnapshotAckMessage(int tick) => Tick = tick;

        public override MessageType Type => MessageType.SnapshotAck;

        /// <summary>The <see cref="SnapshotMessage.Tick"/> of the newest full snapshot that arrived, or <see cref="NeedsFull"/>.</summary>
        public int Tick { get; private set; }

        internal SnapshotAckMessage With(int tick)
        {
            Tick = tick;
            return this;
        }

        internal override MessageRefusal Check() => Tick >= NeedsFull ? MessageRefusal.None : MessageRefusal.OutOfRange;

        internal override void Write(ref WireWriter writer) => writer.WriteI32(Tick);

        internal static MessageRefusal Read(ref WireReader reader, out Message? message)
        {
            message = new SnapshotAckMessage(reader.ReadI32());
            return MessageRefusal.None;
        }
    }
}
