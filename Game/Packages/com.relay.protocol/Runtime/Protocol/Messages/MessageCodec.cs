using System;

namespace Relay.Protocol
{
    /// <summary>
    /// Turns messages into bytes and back (SPEC section 39, "Wire defaults").
    /// Layout: version u8, type u8, payload length u16, payload. The version stays the first byte in every version.
    /// Neither direction throws on bad content: the answer is a named reason.
    /// </summary>
    public static class MessageCodec
    {
        /// <summary>Raise it for every change to any message's bytes or their meaning.</summary>
        public const byte ProtocolVersion = 12;

        /// <summary>No message is longer, so each one fits either lane of a channel.</summary>
        public const int MaxMessageBytes = ChannelLimits.MaxUnreliableBytes;

        private const int HeaderBytes = 4;

        /// <summary>Writes the message to the start of the buffer. After a refusal the length is 0 and nothing may be sent.</summary>
        public static MessageRefusal Encode(Message message, Span<byte> buffer, out int length)
        {
            if (message == null) throw new ArgumentNullException(nameof(message));
            length = 0;
            var refusal = message.Check();
            if (refusal != MessageRefusal.None) return refusal;

            if (buffer.Length < HeaderBytes) return MessageRefusal.BufferTooSmall;
            int room = Math.Min(buffer.Length, MaxMessageBytes) - HeaderBytes;
            var payload = new WireWriter(buffer.Slice(HeaderBytes, room));
            message.Write(ref payload);
            if (payload.Failed) return MessageRefusal.BufferTooSmall;

            var header = new WireWriter(buffer.Slice(0, HeaderBytes));
            header.WriteU8(ProtocolVersion);
            header.WriteU8((byte)message.Type);
            header.WriteU16((ushort)payload.Written.Length);
            length = HeaderBytes + payload.Written.Length;
            return MessageRefusal.None;
        }

        /// <summary>False when it is too long for one message. Any other fault is for <see cref="Encode"/> to name.</summary>
        public static bool Fits(Message message) => Encode(message, stackalloc byte[MaxMessageBytes], out _) != MessageRefusal.BufferTooSmall;

        /// <summary>
        /// Reads one whole message from untrusted bytes. The message is null exactly when there is a refusal.
        /// It keeps no reference to the bytes.
        /// </summary>
        /// <param name="bytes">One message, no more and no less.</param>
        /// <param name="sender">The other side. A client can never pass off a snapshot or a result as its own.</param>
        /// <param name="message">Fully read and checked.</param>
        public static MessageRefusal Decode(ReadOnlySpan<byte> bytes, MessageSender sender, out Message? message) => Decode(bytes, sender, null, out message);

        /// <summary>The same, but a snapshot is one of the pool. Give it back when nobody needs it any more.</summary>
        public static MessageRefusal Decode(ReadOnlySpan<byte> bytes, MessageSender sender, SnapshotPool? pool, out Message? message)
        {
            message = null;
            var reader = new WireReader(bytes);
            byte version = reader.ReadU8();
            if (reader.Failed) return MessageRefusal.BadLength;
            if (version != ProtocolVersion) return MessageRefusal.WrongVersion;

            var type = (MessageType)reader.ReadU8();
            if (reader.Failed) return MessageRefusal.BadLength;
            if (type < MessageType.Join || type > MessageType.SmithEvent) return MessageRefusal.UnknownType;
            bool isFromClient = type == MessageType.Join || type == MessageType.Command || type == MessageType.SnapshotAck;
            if (isFromClient != (sender == MessageSender.Client)) return MessageRefusal.WrongSender;

            int length = reader.ReadU16();
            if (reader.Failed || length != reader.Remaining || bytes.Length > MaxMessageBytes) return MessageRefusal.BadLength;

            Message? read;
            MessageRefusal refusal;
            switch (type)
            {
                case MessageType.Join: refusal = JoinMessage.Read(ref reader, out read); break;
                case MessageType.Command: refusal = CommandMessage.Read(ref reader, out read); break;
                case MessageType.Snapshot: refusal = SnapshotMessage.Read(ref reader, pool, out read); break;
                case MessageType.CombatEvent: refusal = CombatEventMessage.Read(ref reader, out read); break;
                case MessageType.Finish: refusal = FinishMessage.Read(ref reader, out read); break;
                case MessageType.Seat: refusal = SeatMessage.Read(ref reader, out read); break;
                case MessageType.SnapshotAck: refusal = SnapshotAckMessage.Read(ref reader, out read); break;
                case MessageType.Announcement: refusal = AnnouncementMessage.Read(ref reader, out read); break;
                case MessageType.LineUp: refusal = LineUpMessage.Read(ref reader, out read); break;
                case MessageType.Scores: refusal = ScoresMessage.Read(ref reader, out read); break;
                case MessageType.SmithEvent: refusal = SmithEventMessage.Read(ref reader, out read); break;
                case MessageType.JoinRefused: refusal = JoinRefusedMessage.Read(ref reader, out read); break;
                default: refusal = OrderRefusedMessage.Read(ref reader, out read); break;
            }
            if (refusal == MessageRefusal.None) refusal = read == null || !reader.IsComplete ? MessageRefusal.BadLength : read.Check();
            if (refusal == MessageRefusal.None) message = read;
            else if (read is SnapshotMessage bad) pool?.GiveBack(bad);
            return refusal;
        }
    }
}
