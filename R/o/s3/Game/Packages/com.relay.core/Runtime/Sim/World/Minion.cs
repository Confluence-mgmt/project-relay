namespace Relay.Sim
{
    /// <summary>
    /// One minion on the map. Its rules are in <see cref="MinionState"/>. This adds who and where it is.
    /// It is a struct in an array, so change it in place: <c>world.Minions[i].Place = there</c>, or through a <c>ref</c>.
    /// </summary>
    public struct Minion
    {
        internal Minion(int id, Team team, SmithLane lane, Vec2 place, Direction facing, MinionState state) : this()
        {
            Id = id;
            Team = team;
            Lane = lane;
            Place = StartPlace = place;
            Facing = facing;
            State = state;
        }

        public int Id { get; }
        public Team Team { get; }

        /// <summary>The road it walks.</summary>
        public SmithLane Lane { get; }

        /// <summary>Center, in whole millimetres.</summary>
        public Vec2 Place { get; set; }

        /// <summary>Where it stood when the tick began. The loop sets it, and shots are swept against the way from there to <see cref="Place"/>.</summary>
        public Vec2 StartPlace { get; set; }

        /// <summary>As <see cref="HeroState.MoveRemainder"/>.</summary>
        public Vec2 MoveRemainder { get; set; }

        public Direction Facing { get; set; }

        /// <summary>
        /// The cast id of its last attack, from <see cref="WorldState.TakeCastId"/> when the windup starts, so that all events and
        /// the hit of one attack share it. 0 before the first.
        /// </summary>
        public int CastId { get; set; }

        /// <summary>HP, target, attack. Every call gives back the next one: keep that.</summary>
        public MinionState State { get; set; }

        /// <summary>What the lane stage remembers about its way.</summary>
        public MinionPath Path { get; set; }

        public readonly UnitKind Kind => State.Kind;
        public readonly bool IsAlive => State.Hp > 0;

        internal readonly Minion Clone()
        {
            var clone = this;
            clone.Path = Path.Clone();
            return clone;
        }

        internal readonly void WriteTo(StateHasher hasher)
        {
            hasher.Add(Id);
            hasher.Add((int)Team);
            hasher.Add((int)Lane);
            hasher.Add(Place.X);
            hasher.Add(Place.Y);
            hasher.Add(StartPlace.X);
            hasher.Add(StartPlace.Y);
            hasher.Add(MoveRemainder.X);
            hasher.Add(MoveRemainder.Y);
            hasher.Add(Facing.X);
            hasher.Add(Facing.Y);
            hasher.Add(CastId);
            State.WriteTo(hasher);
            Path.WriteTo(hasher);
        }
    }
}
