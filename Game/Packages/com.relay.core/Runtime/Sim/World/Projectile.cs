using System;

namespace Relay.Sim
{
    /// <summary>
    /// A shot that flies straight. The ones that follow a hero are <see cref="FollowingShot"/>.
    /// Made by <see cref="WorldState.FireShot"/>. Where it is follows from the tick, so nothing is added up from tick to tick.
    /// It needs nothing from its owner any more, who may be dead.
    /// </summary>
    public sealed class Projectile
    {
        internal Projectile(int id, int ownerId, int castId, Team? targetTeam, ShotDef shot, Vec2 origin, Direction direction, int startTick, int attackerBp, bool canBeBlocked, WaveKind wave,
            (int Damage, HitKind Kind) first, (int Damage, HitKind Kind) later, int heal = 0)
        {
            Id = id;
            OwnerId = ownerId;
            CastId = castId;
            TargetTeam = targetTeam;
            Shot = shot;
            Origin = origin;
            Direction = direction;
            StartTick = startTick;
            AttackerBp = attackerBp;
            First = first;
            Later = later;
            Heal = heal;
            CanBeBlocked = canBeBlocked;
            Wave = wave;
        }

        /// <summary>Counts up through the match from 1. Not an entity id: a shot cannot be hit.</summary>
        public int Id { get; }

        /// <summary>The entity that fired it.</summary>
        public int OwnerId { get; }

        public int CastId { get; }

        /// <summary>
        /// It may hit living heroes of this team, or of both when it is null, as from a camp. It passes through everyone else, also through
        /// minions and camps, unless <see cref="ShotDef.HitsMinionsAndCamps"/> is set: then the minions of this team and every camp are targets
        /// too. Dragon Kick is meant for heroes only (SPEC section 38). Structures are never hit.
        /// </summary>
        public Team? TargetTeam { get; }

        /// <summary>Its width, speed, range, and whether it ends at the first hit. Its damage is in <see cref="First"/> and <see cref="Later"/>.</summary>
        public ShotDef Shot { get; }

        /// <summary>The owner's center when it was fired.</summary>
        public Vec2 Origin { get; }

        public Direction Direction { get; }

        /// <summary>The tick on which it was fired. It already flies on that tick.</summary>
        public int StartTick { get; }

        /// <summary>What the owner's buffs added when it was fired, for <see cref="PendingHit.AttackerBp"/>.</summary>
        public int AttackerBp { get; }

        /// <summary>What it does to the first target, before any defence, with the stats that the owner had when it was fired.</summary>
        public (int Damage, HitKind Kind) First { get; }

        /// <summary>To every target after the first.</summary>
        public (int Damage, HitKind Kind) Later { get; }

        /// <summary>For the first friend it touches, with the stats that the owner had when it was fired. 0 for none.</summary>
        public int Heal { get; }

        /// <summary>It has met that friend.</summary>
        public bool HasHealed { get; private set; }

        internal void RememberHeal() => HasHealed = true;

        public bool CanBeBlocked { get; }

        /// <summary>Whether it is one of the Smith's.</summary>
        public WaveKind Wave { get; }

        /// <summary>The heroes it has hit, in that order. Only a piercing shot lives long enough to need it.</summary>
        public int[] HitIds { get; private set; } = Array.Empty<int>();

        public void RememberHit(int entityId)
        {
            var ids = new int[HitIds.Length + 1];
            HitIds.CopyTo(ids, 0);
            ids[HitIds.Length] = entityId;
            HitIds = ids;
        }

        /// <summary>
        /// Its center when this tick begins. During tick t it flies from PositionAt(t) to PositionAt(t + 1).
        /// It stands still once it has flown its range.
        /// </summary>
        public Vec2 PositionAt(int tick) => Origin + Direction.Offset(DistanceAt(tick));

        /// <summary>How far it has flown when this tick begins. At <see cref="ShotDef.RangeMm"/> it is done.</summary>
        public int DistanceAt(int tick) =>
            (int)Math.Min(Shot.RangeMm, (long)Shot.SpeedMmPerSec * (tick - StartTick) / Simulation.TicksPerSecond);

        internal Projectile Clone()
        {
            var clone = (Projectile)MemberwiseClone();
            clone.HitIds = (int[])HitIds.Clone();
            return clone;
        }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(Id);
            hasher.Add(OwnerId);
            hasher.Add(CastId);
            hasher.Add(TargetTeam.HasValue);
            if (TargetTeam.HasValue) hasher.Add((int)TargetTeam.Value);
            Shot.WriteTo(hasher);
            hasher.Add(Origin.X);
            hasher.Add(Origin.Y);
            hasher.Add(Direction.X);
            hasher.Add(Direction.Y);
            hasher.Add(StartTick);
            hasher.Add(AttackerBp);
            hasher.Add(First.Damage);
            hasher.Add((int)First.Kind);
            hasher.Add(Later.Damage);
            hasher.Add((int)Later.Kind);
            hasher.Add(Heal);
            hasher.Add(HasHealed);
            hasher.Add(CanBeBlocked);
            hasher.Add((int)Wave);
            hasher.AddLength(HitIds.Length);
            foreach (int id in HitIds) hasher.Add(id);
        }
    }
}
