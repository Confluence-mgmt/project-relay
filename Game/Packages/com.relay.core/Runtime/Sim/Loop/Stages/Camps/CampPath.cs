namespace Relay.Sim
{
    /// <summary>
    /// What the camp stage remembers about the way of one camp, next to its place. Empty until T-052 fills it.
    /// Every field must also go into <see cref="WriteTo"/>, and an array must be copied in <see cref="Clone"/>. A test fails if one is forgotten.
    /// This is a struct, so an array in it is null until the stage sets one. Null counts as empty: write length 0 for it, and leave it null in the copy.
    /// </summary>
    public struct CampPath
    {
        internal readonly CampPath Clone() => this;

        internal readonly void WriteTo(StateHasher hasher) { }
    }
}
