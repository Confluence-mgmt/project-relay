using System;

namespace Relay.Sim
{
    /// <summary>What minions and structures need to know about one unit on one tick.</summary>
    public readonly struct LaneUnit
    {
        /// <param name="kind">A hero, a minion, a gate or a core. Camps and the boss are no business of theirs.</param>
        /// <param name="isSeen">The other team sees it. True for structures.</param>
        /// <param name="isInJungle">On no road and in no base. Minions never go there.</param>
        public LaneUnit(int id, UnitKind kind, Team team, Vec2 place, bool isAlive = true, bool isSeen = true, bool isInJungle = false)
        {
            if (id <= EntityIds.None) throw new ArgumentOutOfRangeException(nameof(id));
            if (kind != UnitKind.Hero && !LaneNumbers.IsMinion(kind) && !LaneNumbers.IsStructure(kind)) throw new ArgumentOutOfRangeException(nameof(kind));
            if (team != Team.Blue && team != Team.Red) throw new ArgumentOutOfRangeException(nameof(team));
            Id = id;
            Kind = kind;
            Team = team;
            Place = place;
            IsAlive = isAlive;
            IsSeen = isSeen;
            IsInJungle = isInJungle;
        }

        public int Id { get; }
        public UnitKind Kind { get; }
        public Team Team { get; }
        public Vec2 Place { get; }
        public bool IsAlive { get; }
        public bool IsSeen { get; }
        public bool IsInJungle { get; }
    }

    public enum LaneEventKind
    {
        None = 0,

        /// <summary>Has the target. If another windup was running, that one is over without a hit.</summary>
        WindupStarted = 1,

        /// <summary>Its target died or went out of sight. The next attack may start at once.</summary>
        WindupStopped = 2,

        /// <summary>Has the target and the damage. It lands now.</summary>
        Struck = 3,

        /// <summary>
        /// Has the target and the damage. A shot leaves now for this target and never picks another.
        /// Its speed, and whether a guard can stop it, are in <see cref="LaneNumbers"/>.
        /// </summary>
        ShotLeft = 4,

        /// <summary>Has the target, who got out of reach during the windup. The attack is spent.</summary>
        Missed = 5,

        /// <summary>15:00. Take this minion off the map. Nobody gets anything for it.</summary>
        Removed = 6,
    }

    /// <summary>What one minion or structure did on one tick. It never does two of these at once.</summary>
    public readonly struct LaneEvent
    {
        internal LaneEvent(LaneEventKind kind, int targetId = EntityIds.None, int damage = 0)
        {
            Kind = kind;
            TargetId = targetId;
            Damage = damage;
        }

        public LaneEventKind Kind { get; }
        public int TargetId { get; }

        /// <summary>
        /// The base damage, for a ram already doubled against a structure. What a structure really loses says
        /// <see cref="StructureState.Hit"/>.
        /// </summary>
        public int Damage { get; }
    }

    /// <summary>Where a minion wants to go this tick, at <see cref="LaneNumbers.MarchMmPerSec"/>. The map knows the way.</summary>
    public enum MinionWalk
    {
        Stay = 0,

        /// <summary>On toward the enemy core.</summary>
        AlongRoad = 1,

        /// <summary>To <see cref="MinionTurn.TargetId"/>, without leaving the road for the jungle.</summary>
        ToTarget = 2,

        /// <summary>The nearest way back to its own road.</summary>
        BackToRoad = 3,
    }

    public readonly struct MinionTurn
    {
        internal MinionTurn(MinionState next, LaneEvent what, MinionWalk walk, int targetId)
        {
            Next = next;
            Event = what;
            Walk = walk;
            TargetId = targetId;
        }

        /// <summary>Keep this one.</summary>
        public MinionState Next { get; }

        public LaneEvent Event { get; }
        public MinionWalk Walk { get; }

        /// <summary>Who it is after, <see cref="EntityIds.None"/> for nobody.</summary>
        public int TargetId { get; }
    }

    public readonly struct StructureTurn
    {
        internal StructureTurn(StructureState next, LaneEvent what, int targetId)
        {
            Next = next;
            Event = what;
            TargetId = targetId;
        }

        /// <summary>Keep this one.</summary>
        public StructureState Next { get; }

        public LaneEvent Event { get; }

        /// <summary>Who it aims at, <see cref="EntityIds.None"/> for nobody.</summary>
        public int TargetId { get; }
    }

    /// <summary>What one hit did.</summary>
    /// <typeparam name="TState"><see cref="MinionState"/> or <see cref="StructureState"/>.</typeparam>
    public readonly struct LaneHit<TState> where TState : struct
    {
        internal LaneHit(TState next, int taken, bool isLast)
        {
            Next = next;
            Taken = taken;
            IsLast = isLast;
        }

        /// <summary>Keep this one.</summary>
        public TState Next { get; }

        /// <summary>The HP it lost. Zero when it was already dead or nothing can hurt it now.</summary>
        public int Taken { get; }

        /// <summary>This hit killed it. Of several on one tick only one is the last.</summary>
        public bool IsLast { get; }
    }
}
