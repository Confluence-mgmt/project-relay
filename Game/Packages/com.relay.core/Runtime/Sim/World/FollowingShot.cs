namespace Relay.Sim
{
    /// <summary>
    /// The shot of a ranged basic attack, of anyone, on its way to the one unit it is meant for. Made by
    /// <see cref="WorldState.FireFollowingShot(HeroState, int, int)"/>. It turns toward its target on every tick, so unlike a <see cref="Projectile"/> it has to remember where it is.
    /// It needs nothing from its owner any more but a hero's eyes, and those also count when he is dead.
    /// </summary>
    public sealed class FollowingShot
    {
        /// <summary>2 s (SPEC section 11). Released on tick 100, it flies on ticks 100 to 159.</summary>
        public const int LifeTicks = 2 * Simulation.TicksPerSecond;

        /// <summary>
        /// 20 m in one tick. A faster shot flies this fast, which looks the same to everyone, and the sums in
        /// <see cref="Sweep"/> stay small.
        /// </summary>
        public const int MaxSpeedMmPerSec = 600_000;

        internal FollowingShot(int id, int ownerId, Team ownerTeam, int castId, int targetId, int damage, int speedMmPerSec, Vec2 origin, int startTick,
            int attackerBp, bool canBeBlocked, long distanceSquared, bool isSecond, int critBp)
        {
            Id = id;
            OwnerId = ownerId;
            OwnerTeam = ownerTeam;
            CastId = castId;
            TargetId = targetId;
            Damage = damage;
            SpeedMmPerSec = System.Math.Min(speedMmPerSec, MaxSpeedMmPerSec);
            Place = Fine(origin);
            StartTick = startTick;
            AttackerBp = attackerBp;
            CanBeBlocked = canBeBlocked;
            DistanceSquared = distanceSquared;
            IsSecond = isSecond;
            CritBp = critBp;
        }

        /// <summary>From the same count as <see cref="Projectile.Id"/>, so no two shots of a match share one.</summary>
        public int Id { get; }

        /// <summary>The entity that fired it.</summary>
        public int OwnerId { get; }

        /// <summary>The team that sees for it. The owner itself may be gone from the map.</summary>
        public Team OwnerTeam { get; }

        public int CastId { get; }

        /// <summary>The only unit it can hit. It never picks another, and passes through everyone else.</summary>
        public int TargetId { get; }

        /// <summary>Before any multiplier and any defence. It is always physical.</summary>
        public int Damage { get; }

        public int SpeedMmPerSec { get; }

        /// <summary>The tick on which it was released. It already flies on that tick.</summary>
        public int StartTick { get; }

        /// <summary>What the owner's buffs added when it was released, for <see cref="PendingHit.AttackerBp"/>.</summary>
        public int AttackerBp { get; }

        /// <summary>To its target when it left. Only told of the shot of a hero.</summary>
        public long DistanceSquared { get; }

        /// <summary>See <see cref="PendingHit.IsSecond"/>.</summary>
        public bool IsSecond { get; }

        /// <summary>See <see cref="PendingHit.CritBp"/>. No player may be told before it lands.</summary>
        public int CritBp { get; }

        /// <summary>False for the shots of gates and cores.</summary>
        public bool CanBeBlocked { get; }

        /// <summary>
        /// Where it is, in thirtieths of a millimetre like a walk (ruling R9): speed times one tick is then a whole number,
        /// and nothing is lost on the way.
        /// </summary>
        public Vec2 Place { get; private set; }

        /// <summary>Its center in whole millimetres.</summary>
        public Vec2 Position => Whole(Place);

        /// <summary>True when one tick is enough to get to this point.</summary>
        internal bool Reaches(Vec2 goal) => (Fine(goal) - Place).LengthSquared <= (long)SpeedMmPerSec * SpeedMmPerSec;

        /// <summary>Its <see cref="Place"/> after one tick straight toward this point, and past it if that is nearer. The same place when it is there.</summary>
        internal Vec2 NextPlace(Vec2 goal) =>
            Direction.TryFrom(Fine(goal) - Place, out Direction way) ? Place + way.Offset(SpeedMmPerSec) : Place;

        internal void FlyTo(Vec2 place) => Place = place;

        internal static Vec2 Whole(Vec2 place) => new Vec2(
            (int)IntMath.DivRound(place.X, Simulation.TicksPerSecond),
            (int)IntMath.DivRound(place.Y, Simulation.TicksPerSecond));

        private static Vec2 Fine(Vec2 position) => new Vec2(position.X * Simulation.TicksPerSecond, position.Y * Simulation.TicksPerSecond);

        internal FollowingShot Clone() => (FollowingShot)MemberwiseClone();

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(Id);
            hasher.Add(OwnerId);
            hasher.Add((int)OwnerTeam);
            hasher.Add(CastId);
            hasher.Add(TargetId);
            hasher.Add(Damage);
            hasher.Add(SpeedMmPerSec);
            hasher.Add(StartTick);
            hasher.Add(AttackerBp);
            hasher.Add(CanBeBlocked);
            hasher.Add(DistanceSquared);
            hasher.Add(IsSecond);
            hasher.Add(CritBp);
            hasher.Add(Place.X);
            hasher.Add(Place.Y);
        }
    }
}
