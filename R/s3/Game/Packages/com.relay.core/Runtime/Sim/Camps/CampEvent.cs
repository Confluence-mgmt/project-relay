using System.Collections.Generic;

namespace Relay.Sim
{
    public enum CampEventKind
    {
        /// <summary>It stands at its home with full HP.</summary>
        Spawned = 1,

        /// <summary>Somebody hit it for the first time. Has the hero.</summary>
        Woke = 2,

        /// <summary>Has the hero and the damage. It lands now, and a guard can block it. <see cref="BiteStarted"/> came before it.</summary>
        Bite = 3,

        /// <summary>The tell. Has the place of the circle, which stays there.</summary>
        SlamStarted = 4,

        /// <summary>Has the place. A <see cref="SlamHit"/> for each hero inside comes right after it.</summary>
        SlamLanded = 5,

        /// <summary>Has the hero, the damage and the place. A guard can block it, unlike other ground areas (SPEC section 38).</summary>
        SlamHit = 6,

        /// <summary>A shot leaves now, after <see cref="BoltStarted"/>. Has the hero it is meant for, the damage, the place and the direction. It does not turn.</summary>
        BoltLeft = 7,

        /// <summary>It goes home and cannot be hurt on the way.</summary>
        GaveUp = 8,

        /// <summary>It is home, full and calm.</summary>
        GotHome = 9,

        /// <summary>Has the hero who gets the gold and the HP.</summary>
        Died = 10,

        /// <summary>15:00. It is taken off the map, and nobody gets anything for it.</summary>
        Removed = 11,

        /// <summary>The tell of a bite. Has the hero it is meant for.</summary>
        BiteStarted = 12,

        /// <summary>The hero got too far away during the tell. Has the hero.</summary>
        BiteMissed = 13,

        /// <summary>The tell of a bolt. Has the hero it is meant for. It aims when it leaves.</summary>
        BoltStarted = 14,

        /// <summary>The hero of a bite or bolt died during the tell, so nothing comes of it.</summary>
        TellStopped = 15,
    }

    /// <summary>Something that happened. Each kind says what it has, the rest is empty.</summary>
    public readonly struct CampEvent
    {
        internal CampEvent(CampEventKind kind, int heroId = EntityIds.None, int damage = 0, Vec2 place = default,
            Direction direction = default)
        {
            Kind = kind;
            HeroId = heroId;
            Damage = damage;
            Place = place;
            Direction = direction;
        }

        public CampEventKind Kind { get; }
        public int HeroId { get; }

        /// <summary>Before guards, reductions and shields.</summary>
        public int Damage { get; }

        public Vec2 Place { get; }
        public Direction Direction { get; }
    }

    /// <summary>Where a camp wants to go this tick. It stops there. Walls are up to the map.</summary>
    public readonly struct CampWalk
    {
        internal CampWalk(Vec2 goal, int mmPerSec)
        {
            Goal = goal;
            MmPerSec = mmPerSec;
        }

        public Vec2 Goal { get; }
        public int MmPerSec { get; }
    }

    /// <summary>What one call gives back.</summary>
    public readonly struct CampTurn
    {
        internal CampTurn(CampState next, IReadOnlyList<CampEvent> events, CampWalk? walk = null)
        {
            Next = next;
            Events = events;
            Walk = walk;
        }

        /// <summary>Keep this one.</summary>
        public CampState Next { get; }

        /// <summary>In the order they happened.</summary>
        public IReadOnlyList<CampEvent> Events { get; }

        /// <summary>Null when it stays where it is. Always null after a hit.</summary>
        public CampWalk? Walk { get; }
    }
}
