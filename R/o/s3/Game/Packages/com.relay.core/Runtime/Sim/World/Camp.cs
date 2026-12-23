namespace Relay.Sim
{
    /// <summary>
    /// One camp of the jungle. Its rules are in <see cref="CampState"/>. It stays in the list while it is away.
    /// It is a struct in an array, so change it in place.
    /// </summary>
    public struct Camp
    {
        /// <summary>The standard body of SPEC section 05, as big as a hero, so the map has a grid for it.</summary>
        public const int RadiusMm = 500;

        internal Camp(int id, CampPlace place) : this()
        {
            Id = id;
            Place = StartPlace = place.Home;
            Facing = place.Facing;
            State = new CampState(place.Kind, place.Home);
        }

        public int Id { get; }

        /// <summary>Center, in whole millimetres. It means nothing while the camp is away.</summary>
        public Vec2 Place { get; set; }

        /// <summary>As <see cref="Minion.StartPlace"/>. When it spawns, set both.</summary>
        public Vec2 StartPlace { get; set; }

        /// <summary>As <see cref="HeroState.MoveRemainder"/>.</summary>
        public Vec2 MoveRemainder { get; set; }

        public Direction Facing { get; set; }

        /// <summary>As <see cref="Minion.CastId"/>. A slam takes its id when the tell starts.</summary>
        public int CastId { get; set; }

        /// <summary>Coming, going, HP, target, attack, timers. Every call gives back the next one: keep that.</summary>
        public CampState State { get; set; }

        /// <summary>What the camp stage remembers about its way.</summary>
        public CampPath Path { get; set; }

        /// <summary>A camp on its way home cannot be hurt, so it cannot be a target either.</summary>
        public readonly bool IsAlive => State.CanBeHurt;

        // Nothing in a CampState can be changed from outside, so the clone may keep the same one.
        internal readonly Camp Clone()
        {
            var clone = this;
            clone.Path = Path.Clone();
            return clone;
        }

        internal readonly void WriteTo(StateHasher hasher)
        {
            hasher.Add(Id);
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
