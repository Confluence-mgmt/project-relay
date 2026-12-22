using Relay.Sim;

namespace Relay.Protocol
{
    /// <summary>The answer to an accepted join. Once per connection, on the reliable lane, so a snapshot may overtake it.</summary>
    public sealed class SeatMessage : Message
    {
        public SeatMessage(int seat) => Seat = seat;

        public override MessageType Type => MessageType.Seat;

        /// <summary>0 to 5. The server decides, whatever the client asked for.</summary>
        public int Seat { get; }

        internal override MessageRefusal Check() =>
            Seat >= 0 && Seat < WorldState.SeatCount ? MessageRefusal.None : MessageRefusal.OutOfRange;

        internal override void Write(ref WireWriter writer) => writer.WriteU8((byte)Seat);

        internal static MessageRefusal Read(ref WireReader reader, out Message? message)
        {
            message = new SeatMessage(reader.ReadU8());
            return MessageRefusal.None;
        }
    }
}
