namespace Relay.Sim
{
    /// <summary>A command in a replay, with the tick on which the simulation read it.</summary>
    public readonly struct ReplayCommand
    {
        public ReplayCommand(int readTick, StampedCommand stamped)
        {
            ReadTick = readTick;
            Stamped = stamped;
        }

        /// <summary>The <see cref="WorldState.Tick"/> of the step it was given to. Never before its accepted tick.</summary>
        public int ReadTick { get; }

        public StampedCommand Stamped { get; }
    }
}
