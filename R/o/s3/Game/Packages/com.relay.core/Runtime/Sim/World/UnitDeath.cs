namespace Relay.Sim
{
    /// <summary>
    /// A hero, minion, structure or camp that a hit brought to 0 HP on this tick. Only hits do that, so what is taken off the map at
    /// 15:00 is not among them. Rewards are paid from these and nothing else, so everyone agrees on who did it.
    /// </summary>
    public readonly struct UnitDeath
    {
        internal UnitDeath(int victimId, UnitKind kind, Team? team, Vec2 place, int castId, int killerId, int rivalId = EntityIds.None)
        {
            VictimId = victimId;
            Kind = kind;
            Team = team;
            Place = place;
            CastId = castId;
            KillerId = killerId;
            RivalId = rivalId;
        }

        public int VictimId { get; }
        public UnitKind Kind { get; }

        /// <summary>Whose it was. Null for a camp.</summary>
        public Team? Team { get; }

        /// <summary>Where it died.</summary>
        public Vec2 Place { get; }

        /// <summary>Of the hit that killed it.</summary>
        public int CastId { get; }

        /// <summary>The entity whose hit it was. That can be a minion, a structure or a camp: <see cref="EntityIds.IsHero"/>.</summary>
        public int KillerId { get; }

        /// <summary>
        /// Only for a camp: a hero of the other team whose hit landed at the very same moment. Then both killed it, whoever comes
        /// first here, and they share alike. <see cref="EntityIds.None"/> almost always.
        /// </summary>
        public int RivalId { get; }
    }
}
