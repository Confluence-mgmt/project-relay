namespace Relay.Sim
{
    /// <summary>A basic attack that has started and has not been released yet.</summary>
    public readonly struct AttackWindup
    {
        public AttackWindup(int castId, int targetId, int startTick, int ticks)
        {
            CastId = castId;
            TargetId = targetId;
            StartTick = startTick;
            Ticks = ticks;
        }

        /// <summary>From <see cref="WorldState.TakeCastId"/>.</summary>
        public int CastId { get; }

        public int TargetId { get; }

        public int StartTick { get; }

        /// <summary>How long it takes. Fixed at the start: attack speed that comes or goes meanwhile counts for the next one.</summary>
        public int Ticks { get; }

        public int ReleaseTick => StartTick + Ticks;

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(CastId);
            hasher.Add(TargetId);
            hasher.Add(StartTick);
            hasher.Add(Ticks);
        }
    }
}
