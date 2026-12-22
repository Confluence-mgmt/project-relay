namespace Relay.Sim
{
    /// <summary>
    /// What everyone may ask about anything that can be hit, whatever it is. A copy of this moment:
    /// <see cref="WorldState.TryFind"/> and <see cref="WorldState.UnitAt"/> make it.
    /// </summary>
    public readonly struct UnitInfo
    {
        internal UnitInfo(int id, UnitKind kind, Team? team, Vec2 place, Vec2 startPlace, int radiusMm, bool isAlive, int hp, int maxHp, int brushRevealEndTick = 0)
        {
            Id = id;
            Kind = kind;
            Team = team;
            Place = place;
            StartPlace = startPlace;
            RadiusMm = radiusMm;
            IsAlive = isAlive;
            Hp = hp;
            MaxHp = maxHp;
            BrushRevealEndTick = brushRevealEndTick;
        }

        public int Id { get; }
        public UnitKind Kind { get; }

        /// <summary>Null for a camp, which is nobody's.</summary>
        public Team? Team { get; }

        public Vec2 Place { get; }

        /// <summary>
        /// Where it stood when the tick began. For a hero it is <see cref="Place"/>: ask <see cref="TickData.SweptFrom(in UnitInfo)"/>, which knows.
        /// </summary>
        public Vec2 StartPlace { get; }

        public int RadiusMm { get; }

        /// <summary>It can be attacked and hit now. False for the dead, and for a camp that is away or on its way home.</summary>
        public bool IsAlive { get; }

        public int Hp { get; }
        public int MaxHp { get; }

        /// <summary>As <see cref="HeroState.BrushRevealEndTick"/>. Always 0 for others: only heroes are revealed by attacking.</summary>
        public int BrushRevealEndTick { get; }

        public bool IsHero => Kind == UnitKind.Hero;
        public bool IsStructure => LaneNumbers.IsStructure(Kind);

        /// <summary>Of the other team, or nobody's. There is no friendly damage.</summary>
        public bool IsHostileTo(Team team) => Team != team;

        /// <summary>How much further than its range an attack reaches: the surface of a structure counts, not its center (SPEC section 38).</summary>
        public int MoreReachMm => IsStructure ? RadiusMm : 0;
    }
}
