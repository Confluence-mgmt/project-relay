using System.Collections.Generic;

namespace Relay.Sim
{
    public enum SmithEventKind
    {
        Warned = 1,
        Spawned = 2,

        /// <summary>Has the direction of the line. It may still turn: read <see cref="SmithState.Aim"/>.</summary>
        WindupStarted = 3,

        /// <summary>Nobody was in the pit. This strike is spent.</summary>
        WindupSkipped = 4,

        /// <summary>Has the direction, which is final.</summary>
        AimLocked = 5,

        /// <summary>The wave leaves on this tick. Has the place and the direction.</summary>
        WaveLeft = 6,

        /// <summary>Has the hero who blocked, and the place and direction of the return to come.</summary>
        SealBroken = 7,

        /// <summary>The second seal is gone. From here on he can be claimed.</summary>
        Kneeled = 8,

        /// <summary>The return leaves on this tick. Has the hero who owns it, the place and the direction.</summary>
        ReturnLeft = 9,

        /// <summary>Has the hero and the team.</summary>
        ClaimStarted = 10,

        /// <summary>Has the hero, the team and the reason.</summary>
        ClaimBroken = 11,

        /// <summary>Has the hero, the team and the lane of the ram. He is gone.</summary>
        Claimed = 12,

        /// <summary>
        /// Comes right after <see cref="Claimed"/>, once for each hero who was done on the same tick and lost only by the
        /// order. Has that hero and the team. Count these: they show whether one side gains from the order.
        /// </summary>
        ClaimTied = 13,

        /// <summary>36 s are over without a claim. He is gone.</summary>
        Expired = 14,
    }

    /// <summary>Something that happened. Each kind says what it has, the rest is empty.</summary>
    public readonly struct SmithEvent
    {
        internal SmithEvent(SmithEventKind kind, int heroId = EntityIds.None, Team? team = null, Vec2 place = default,
            Direction direction = default, ClaimBreak claimBreak = ClaimBreak.None, SmithLane? lane = null)
        {
            Kind = kind;
            HeroId = heroId;
            Team = team;
            Place = place;
            Direction = direction;
            ClaimBreak = claimBreak;
            Lane = lane;
        }

        public SmithEventKind Kind { get; }
        public int HeroId { get; }
        public Team? Team { get; }
        public Vec2 Place { get; }
        public Direction Direction { get; }
        public ClaimBreak ClaimBreak { get; }
        public SmithLane? Lane { get; }
    }

    /// <summary>What one call gives back.</summary>
    public readonly struct SmithTurn
    {
        internal SmithTurn(SmithState next, IReadOnlyList<SmithEvent> events)
        {
            Next = next;
            Events = events;
        }

        /// <summary>Keep this one.</summary>
        public SmithState Next { get; }

        /// <summary>In the order they happened.</summary>
        public IReadOnlyList<SmithEvent> Events { get; }
    }
}
