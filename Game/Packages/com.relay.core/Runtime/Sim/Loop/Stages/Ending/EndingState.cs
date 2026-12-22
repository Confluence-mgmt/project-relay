namespace Relay.Sim
{
    /// <summary>
    /// What the ending stage remembers besides the units themselves, for the whole match. Who won is in <see cref="WorldState.Status"/>.
    /// Every field must also go into <see cref="WriteTo"/>, and an array must be copied in <see cref="Clone"/>. A test fails if one is forgotten.
    /// </summary>
    public sealed class EndingState
    {
        /// <summary>
        /// Of overtime, the tick that was just played included. Its team has won at <see cref="RingProgress.CaptureTicks"/>. Nobody
        /// before overtime. After the end it stays as it was.
        /// </summary>
        public RingProgress Ring { get; internal set; }

        internal EndingState Clone() => (EndingState)MemberwiseClone();

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(Ring.Holder.HasValue);
            if (Ring.Holder.HasValue) hasher.Add((int)Ring.Holder.Value);
            hasher.Add(Ring.Ticks);
        }
    }
}
