using System;

namespace Relay.Protocol
{
    /// <summary>
    /// The first message of a client: which game it runs, and what gives it a seat.
    /// The receiver compares build, rules and match with its own.
    /// </summary>
    public sealed class JoinMessage : Message
    {
        public const int MaxTokenBytes = 256;

        public JoinMessage(uint build, ulong rulesHash, ulong matchId, ReadOnlyMemory<byte> token, string playerName = "")
        {
            Build = build;
            RulesHash = rulesHash;
            MatchId = matchId;
            Token = token.ToArray();
            Name = playerName;
        }

        public override MessageType Type => MessageType.Join;

        public uint Build { get; }

        public ulong RulesHash { get; }

        public ulong MatchId { get; }

        /// <summary>
        /// Up to <see cref="MaxTokenBytes"/> bytes that only the server understands. May be empty.
        /// For now see <see cref="SeatToken"/>: it does not prove who someone is.
        /// </summary>
        public ReadOnlyMemory<byte> Token { get; }

        /// <summary>What the player wants to be called, see <see cref="PlayerName.Clean"/>. Empty: the server finds a name. It proves nothing either.</summary>
        public string Name { get; }

        internal override MessageRefusal Check() =>
            Token.Length > MaxTokenBytes ? MessageRefusal.BadLength : PlayerName.IsFine(Name) ? MessageRefusal.None : MessageRefusal.OutOfRange;

        internal override void Write(ref WireWriter writer)
        {
            writer.WriteU32(Build);
            writer.WriteU64(RulesHash);
            writer.WriteU64(MatchId);
            writer.WriteBlock(Token.Span, MaxTokenBytes);
            PlayerName.Write(ref writer, Name);
        }

        internal static MessageRefusal Read(ref WireReader reader, out Message? message)
        {
            uint build = reader.ReadU32();
            ulong rulesHash = reader.ReadU64();
            ulong matchId = reader.ReadU64();
            message = new JoinMessage(build, rulesHash, matchId, reader.ReadBlock(MaxTokenBytes).ToArray(), PlayerName.Read(ref reader));
            return MessageRefusal.None;
        }
    }
}
