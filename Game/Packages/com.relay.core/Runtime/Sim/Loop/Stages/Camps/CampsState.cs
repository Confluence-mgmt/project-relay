namespace Relay.Sim
{
    /// <summary>
    /// What the camp stage remembers besides the units themselves, for the whole match. Empty until T-052 fills it.
    /// Every field must also go into <see cref="WriteTo"/>, and an array must be copied in <see cref="Clone"/>. A test fails if one is forgotten.
    /// </summary>
    public sealed class CampsState
    {
        internal CampsState Clone() => (CampsState)MemberwiseClone();

        internal void WriteTo(StateHasher hasher) { }
    }
}
