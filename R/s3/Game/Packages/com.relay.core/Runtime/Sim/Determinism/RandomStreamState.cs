namespace Relay.Sim
{
    /// <summary>Everything needed to continue a <see cref="RandomStream"/> from where it was.</summary>
    public readonly struct RandomStreamState
    {
        public RandomStreamState(ulong position, ulong increment)
        {
            Position = position;
            Increment = increment;
        }

        /// <summary>Changes with every draw.</summary>
        public ulong Position { get; }

        /// <summary>Fixed for the life of a stream. Always odd.</summary>
        public ulong Increment { get; }
    }
}
