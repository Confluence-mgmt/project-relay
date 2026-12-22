namespace Relay.Sim
{
    /// <summary>
    /// One hero during a match. Who may write which field is in Stages.cs.
    /// Every field must also go into <see cref="WriteTo"/>. A test fails if one is forgotten.
    /// </summary>
    public sealed class HeroState
    {
        internal HeroState(int seat, HeroDef def)
        {
            EntityId = seat + 1;
            Seat = seat;
            Team = Crossroads.TeamOf(seat);
            Def = def;
            Hp = def.MaxHp;
            Position = Crossroads.SpawnOf(seat);
            Facing = Crossroads.StartFacingOf(seat);
        }

        public int EntityId { get; }
        public int Seat { get; }
        public Team Team { get; }
        public HeroDef Def { get; }

        /// <summary>From 0 to <see cref="HeroDef.MaxHp"/>. 0 means dead.</summary>
        public int Hp { get; set; }

        /// <summary>
        /// False from the moment HP reaches 0, also for the rest of that tick (SPEC section 38):
        /// a dead hero takes no more hits, obeys no orders, does not move and starts nothing. Hits already released still land.
        /// </summary>
        public bool IsAlive => Hp > 0;

        /// <summary>Center, in whole millimetres.</summary>
        public Vec2 Position { get; set; }

        /// <summary>
        /// The part of the way walked that is not a whole millimetre yet, in thirtieths of a millimetre per axis
        /// (ruling R9). Always between -29 and 29. The exact place is Position * 30 + MoveRemainder.
        /// </summary>
        public Vec2 MoveRemainder { get; set; }

        /// <summary>Never the empty direction. With nothing new to look at, it keeps its last value.</summary>
        public Direction Facing { get; set; }

        public OrderKind Order { get; set; }

        /// <summary>The target of an <see cref="OrderKind.Attack"/>, otherwise <see cref="EntityIds.None"/>.</summary>
        public int OrderTargetId { get; set; }

        /// <summary>
        /// Where to walk this tick, null to stand still. This is the only thing movement follows: a move order sets it once,
        /// an attack order sets it every tick while the target is out of range.
        /// </summary>
        public Vec2? MoveGoal { get; set; }

        /// <summary>The basic attack that is winding up, null when there is none.</summary>
        public AttackWindup? Windup { get; set; }

        /// <summary>The first tick on which a new basic attack may start. Only a release moves it, to start plus period.</summary>
        public int AttackReadyTick { get; set; }

        // Copies every field. That is a full copy because all of them are values, or a definition that never changes.
        internal HeroState Clone() => (HeroState)MemberwiseClone();

        /// <summary>Field order is fixed. An optional field is a bool, then the value if there is one.</summary>
        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(EntityId);
            hasher.Add(Seat);
            hasher.Add((int)Team);
            Def.WriteTo(hasher);
            hasher.Add(Hp);
            Add(hasher, Position);
            Add(hasher, MoveRemainder);
            hasher.Add(Facing.X);
            hasher.Add(Facing.Y);
            hasher.Add((int)Order);
            hasher.Add(OrderTargetId);
            hasher.Add(MoveGoal.HasValue);
            if (MoveGoal.HasValue) Add(hasher, MoveGoal.Value);
            hasher.Add(Windup.HasValue);
            if (Windup.HasValue) Windup.Value.WriteTo(hasher);
            hasher.Add(AttackReadyTick);
        }

        private static void Add(StateHasher hasher, Vec2 value)
        {
            hasher.Add(value.X);
            hasher.Add(value.Y);
        }
    }
}
