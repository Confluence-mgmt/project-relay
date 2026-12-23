namespace Relay.Sim
{
    /// <summary>A basic attack that has started and has not been released yet.</summary>
    public readonly struct AttackWindup
    {
        public AttackWindup(int castId, int targetId, int startTick)
        {
            CastId = castId;
            TargetId = targetId;
            StartTick = startTick;
        }

        /// <summary>From <see cref="WorldState.TakeCastId"/>.</summary>
        public int CastId { get; }

        public int TargetId { get; }

        /// <summary>It releases on this tick plus <see cref="BasicAttackDef.WindupTicks"/>.</summary>
        public int StartTick { get; }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(CastId);
            hasher.Add(TargetId);
            hasher.Add(StartTick);
        }
    }
}
