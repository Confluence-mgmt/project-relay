using System;
using Relay.Sim;

namespace Relay.Protocol
{
    /// <summary>
    /// The answer to an accepted join: the seat, and who is who in all six. Once per connection, on the reliable lane, so a snapshot may overtake it.
    /// What changes later comes as a <see cref="LineUpMessage"/>.
    /// </summary>
    public sealed class SeatMessage : Message
    {
        public SeatMessage(int seat, LineUp lineUp)
        {
            Seat = seat;
            LineUp = lineUp ?? throw new ArgumentNullException(nameof(lineUp));
        }

        /// <summary>From a server that does not say who is who. A game that goes by the line-up refuses it.</summary>
        public SeatMessage(int seat) : this(seat, LineUp.Unknown) { }

        public override MessageType Type => MessageType.Seat;

        /// <summary>0 to 5. The server decides, whatever the client asked for.</summary>
        public int Seat { get; }

        public LineUp LineUp { get; }

        internal override MessageRefusal Check() =>
            Seat >= 0 && Seat < WorldState.SeatCount ? LineUp.Check() : MessageRefusal.OutOfRange;

        internal override void Write(ref WireWriter writer)
        {
            writer.WriteU8((byte)Seat);
            LineUp.Write(ref writer);
        }

        internal static MessageRefusal Read(ref WireReader reader, out Message? message)
        {
            message = new SeatMessage(reader.ReadU8(), LineUp.Read(ref reader));
            return MessageRefusal.None;
        }
    }
}
