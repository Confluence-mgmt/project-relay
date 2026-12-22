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

        public JoinMessage(uint build, ulong rulesHash, ulong matchId, ReadOnlyMemory<byte> token)
        {
            Build = build;
            RulesHash = rulesHash;
            MatchId = matchId;
            Token = token.ToArray();
        }

        public override MessageType Type => MessageType.Join;

        public uint Build { get; }

        public ulong RulesHash { get; }

        public ulong MatchId { get; }

        /// <summary>
        /// Up to <see cref="MaxTokenBytes"/> bytes that only the server understands. May be empty.
        /// Phase 1 does not check who someone is: this proves nothing until the seat tokens of SPEC section 22 exist.
        /// </summary>
        public ReadOnlyMemory<byte> Token { get; }

        internal override MessageRefusal Check() =>
            Token.Length > MaxTokenBytes ? MessageRefusal.BadLength : MessageRefusal.None;

        internal override void Write(ref WireWriter writer)
        {
            writer.WriteU32(Build);
            writer.WriteU64(RulesHash);
            writer.WriteU64(MatchId);
            writer.WriteBlock(Token.Span, MaxTokenBytes);
        }

        internal static MessageRefusal Read(ref WireReader reader, out Message? message)
        {
            uint build = reader.ReadU32();
            ulong rulesHash = reader.ReadU64();
            ulong matchId = reader.ReadU64();
            message = new JoinMessage(build, rulesHash, matchId, reader.ReadBlock(MaxTokenBytes).ToArray());
            return MessageRefusal.None;
        }
    }
}
