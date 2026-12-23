namespace Relay.Sim
{
    /// <summary>
    /// What the lane stage remembers about the way of one minion, next to its place. Its way itself is worked out anew on every tick from
    /// where it stands, so a push or a chase can never leave it with an old one.
    /// Every field must also go into <see cref="WriteTo"/>, and an array must be copied in <see cref="Clone"/>. A test fails if one is forgotten.
    /// </summary>
    public struct MinionPath
    {
        /// <summary>
        /// The side on which it goes around gates and, when nothing else decides, around everyone who stands in its way: 1 is north on a
        /// road from west to east, -1 is south, for both teams. 0 counts as 1.
        /// It changes when a hero blocks that side of a gate, and whenever the minion finds no room and has to wait. It can change back the same way.
        /// </summary>
        public int Side { get; set; }

        /// <summary>The side on which it went around someone last. It counts until <see cref="DetourEndTick"/>, or it could go back and forth.</summary>
        public int Detour { get; set; }

        public int DetourEndTick { get; set; }

        /// <summary>That side is full too. Until then it stands and waits for its straight way to open, and after that it tries the other side.</summary>
        public int WaitEndTick { get; set; }

        /// <summary>Where it was when it last made way, or did not want to walk. A push to and fro is no way.</summary>
        public Vec2 Anchor { get; set; }

        /// <summary>For how many ticks it has tried to walk away from <see cref="Anchor"/> and got nowhere. After a while it counts as standing.</summary>
        public int StalledTicks { get; set; }

        internal readonly MinionPath Clone() => this;

        internal readonly void WriteTo(StateHasher hasher)
        {
            hasher.Add(Side);
            hasher.Add(Detour);
            hasher.Add(DetourEndTick);
            hasher.Add(WaitEndTick);
            hasher.Add(Anchor.X);
            hasher.Add(Anchor.Y);
            hasher.Add(StalledTicks);
        }
    }
}
