namespace Relay.Sim
{
    /// <summary>What stage 1 remembers about one player's commands. Only stage 1 writes it.</summary>
    public sealed class SeatState
    {
        internal SeatState() { }

        /// <summary>
        /// The highest sequence number read from this seat, whether it was obeyed or refused. 0 before the first.
        /// The client is told this number, so it knows which commands have been answered.
        /// </summary>
        public int LastSequence { get; set; }

        /// <summary>
        /// Commands counted against the rate limit (SPEC section 22): one up per new command, going down as ticks pass,
        /// never below 0. It is a count of commands used, not of commands left.
        /// </summary>
        public int CommandLoad { get; set; }

        internal SeatState Clone() => (SeatState)MemberwiseClone();

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(LastSequence);
            hasher.Add(CommandLoad);
        }
    }
}
