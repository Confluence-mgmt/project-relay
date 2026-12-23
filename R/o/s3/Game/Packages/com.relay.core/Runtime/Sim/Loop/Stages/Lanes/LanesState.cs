namespace Relay.Sim
{
    /// <summary>
    /// What the lane stage remembers besides the units themselves, for the whole match.
    /// Every field must also go into <see cref="WriteTo"/>, and an array must be copied in <see cref="Clone"/>. A test fails if one is forgotten.
    /// </summary>
    public sealed class LanesState
    {
        /// <summary>How many waves have come. In every second one the odd minion takes the other side of a gate (ruling R52).</summary>
        public int Waves { get; internal set; }

        internal LanesState Clone() => (LanesState)MemberwiseClone();

        internal void WriteTo(StateHasher hasher) => hasher.Add(Waves);
    }
}
