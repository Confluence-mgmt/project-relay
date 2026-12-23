namespace Relay.Protocol
{
    /// <summary>
    /// There is no seat for this connection, and the server closes it. The only message it ever gets.
    /// It may come before the client has asked, when the server is too busy or the match just ended.
    /// </summary>
    public sealed class JoinRefusedMessage : Message
    {
        public JoinRefusedMessage(JoinRefusal reason) => Reason = reason;

        public override MessageType Type => MessageType.JoinRefused;

        public JoinRefusal Reason { get; }

        internal override MessageRefusal Check() =>
            Reason >= JoinRefusal.WrongVersion && Reason <= JoinRefusal.ServerBusy ? MessageRefusal.None : MessageRefusal.UnknownEnum;

        internal override void Write(ref WireWriter writer) => writer.WriteU8((byte)Reason);

        internal static MessageRefusal Read(ref WireReader reader, out Message? message)
        {
            message = new JoinRefusedMessage((JoinRefusal)reader.ReadU8());
            return MessageRefusal.None;
        }
    }

    /// <summary>The numbers go over the wire. Add new ones at the end.</summary>
    public enum JoinRefusal : byte
    {
        /// <summary>
        /// Another build or another protocol. With another protocol neither side can read the other's messages:
        /// a client finds out by the first byte of the answer.
        /// </summary>
        WrongVersion = 1,

        /// <summary>The same build with other rules or numbers.</summary>
        WrongRules = 2,

        /// <summary>The server plays another match.</summary>
        WrongMatch = 3,

        /// <summary>The token does not name a seat.</summary>
        BadToken = 4,

        /// <summary>Someone else holds this seat now. It may come free.</summary>
        SeatTaken = 5,

        /// <summary>Someone holds every seat.</summary>
        MatchFull = 6,

        MatchOver = 7,

        /// <summary>Too many others are asking right now. Trying again later may work.</summary>
        ServerBusy = 8,
    }
}
