using System;

namespace Relay.Protocol
{
    /// <summary>Somebody left, a bot took over or a player sat down. It has all six seats again, on the reliable lane, so whoever reads the last one knows it all.</summary>
    public sealed class LineUpMessage : Message
    {
        public LineUpMessage(LineUp lineUp) => LineUp = lineUp ?? throw new ArgumentNullException(nameof(lineUp));

        public override MessageType Type => MessageType.LineUp;

        public LineUp LineUp { get; }

        internal override MessageRefusal Check() => LineUp.Check();

        internal override void Write(ref WireWriter writer) => LineUp.Write(ref writer);

        internal static MessageRefusal Read(ref WireReader reader, out Message? message)
        {
            message = new LineUpMessage(LineUp.Read(ref reader));
            return MessageRefusal.None;
        }
    }
}
