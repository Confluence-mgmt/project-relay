namespace Relay.Sim
{
    /// <summary>
    /// What the ending stage remembers besides the units themselves, for the whole match. Empty until T-054 fills it.
    /// Every field must also go into <see cref="WriteTo"/>, and an array must be copied in <see cref="Clone"/>. A test fails if one is forgotten.
    /// </summary>
    public sealed class EndingState
    {
        internal EndingState Clone() => (EndingState)MemberwiseClone();

        internal void WriteTo(StateHasher hasher) { }
    }
}
