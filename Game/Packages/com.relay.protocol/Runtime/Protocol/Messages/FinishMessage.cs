namespace Relay.Protocol
{
    /// <summary>The end of a match. There is exactly one per match, and only the server makes it.</summary>
    public sealed class FinishMessage : Message
    {
        public FinishMessage(ulong matchId, MatchOutcome outcome, FinishReason reason, int tick, int resultsVersion)
        {
            MatchId = matchId;
            Outcome = outcome;
            Reason = reason;
            Tick = tick;
            ResultsVersion = resultsVersion;
        }

        public override MessageType Type => MessageType.Finish;

        /// <summary>The receiver uses it to ignore copies.</summary>
        public ulong MatchId { get; }

        public MatchOutcome Outcome { get; }

        public FinishReason Reason { get; }

        public int Tick { get; }

        /// <summary>Which layout the match results have. From 1.</summary>
        public int ResultsVersion { get; }

        internal override MessageRefusal Check()
        {
            if (Outcome < MatchOutcome.BlueWins || Outcome > MatchOutcome.Void) return MessageRefusal.UnknownEnum;
            if (Reason < FinishReason.HeroDefeated || Reason > FinishReason.OvertimeDraw) return MessageRefusal.UnknownEnum;
            if (Tick < 0 || ResultsVersion < 1) return MessageRefusal.OutOfRange;
            bool voids = Reason == FinishReason.Abandoned || Reason == FinishReason.ServerFault;
            return voids == (Outcome == MatchOutcome.Void) ? MessageRefusal.None : MessageRefusal.Contradiction;
        }

        internal override void Write(ref WireWriter writer)
        {
            writer.WriteU64(MatchId);
            writer.WriteU8((byte)Outcome);
            writer.WriteU8((byte)Reason);
            writer.WriteI32(Tick);
            writer.WriteI32(ResultsVersion);
        }

        internal static MessageRefusal Read(ref WireReader reader, out Message? message)
        {
            ulong matchId = reader.ReadU64();
            var outcome = (MatchOutcome)reader.ReadU8();
            var reason = (FinishReason)reader.ReadU8();
            int tick = reader.ReadI32();
            int resultsVersion = reader.ReadI32();
            message = new FinishMessage(matchId, outcome, reason, tick, resultsVersion);
            return MessageRefusal.None;
        }
    }

    /// <summary>The numbers go over the wire. Add new ones at the end.</summary>
    public enum MatchOutcome : byte
    {
        BlueWins = 1,
        RedWins = 2,
        Draw = 3,

        /// <summary>The match does not count for anyone.</summary>
        Void = 4,
    }

    /// <summary>The numbers go over the wire. Add new ones at the end.</summary>
    public enum FinishReason : byte
    {
        /// <summary>The test duel of Phase 1: one side has no hero left.</summary>
        HeroDefeated = 1,

        /// <summary>The limit of the server for this match. The rules of a whole match end it before that.</summary>
        TimeLimit = 2,

        /// <summary>Everyone left. The match is void.</summary>
        Abandoned = 3,

        /// <summary>The server could not go on. The match is void.</summary>
        ServerFault = 4,

        /// <summary>A core fell. If both did on the same tick it is a draw.</summary>
        CoreDestroyed = 5,

        /// <summary>15:00, and one side had more HP left on its core, or on its gates when the cores were equal.</summary>
        TimeScore = 6,

        /// <summary>Overtime, and one side held the ring for long enough.</summary>
        RingCaptured = 7,

        /// <summary>16:00, and nobody held the ring for long enough.</summary>
        OvertimeDraw = 8,
    }
}
