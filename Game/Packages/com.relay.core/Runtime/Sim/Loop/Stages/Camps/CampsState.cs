namespace Relay.Sim
{
    /// <summary>
    /// What the camp stage remembers besides the units themselves, for the whole match. Nothing: what a camp knows, the timers of both
    /// teams too, is in its <see cref="CampState"/>, and its way in its <see cref="CampPath"/>.
    /// A field that comes later must also go into <see cref="WriteTo"/>, and an array must be copied in <see cref="Clone"/>. A test fails if one is forgotten.
    /// </summary>
    public sealed class CampsState
    {
        internal CampsState Clone() => (CampsState)MemberwiseClone();

        internal void WriteTo(StateHasher hasher) { }
    }
}
