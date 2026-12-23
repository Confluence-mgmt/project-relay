using System;

namespace Relay.Sim
{
    /// <summary>One of the two roads, with the numbers the map content uses. The simulation cannot see that one.</summary>
    public enum SmithLane
    {
        Upper = 1,
        Lower = 2,
    }

    /// <summary>What a player can want from the Smith.</summary>
    public enum SmithOrderKind
    {
        /// <summary>F went down. Next to the kneeling Smith the hero stands still and claims him. In the last four ticks before he can be claimed it waits.</summary>
        Claim = 1,

        /// <summary>F came up. It ends the claim.</summary>
        LetGo = 2,

        /// <summary>The rams of the claim should go this way.</summary>
        PingUpper = 3,

        PingLower = 4,
    }

    /// <summary>
    /// One of those, from one player. It came as a <see cref="Verb"/>, but it takes the place of no order to walk, attack or cast, so it goes its own way
    /// from the intake on.
    /// </summary>
    public readonly struct SmithOrder
    {
        /// <param name="sequence">From the same count as <see cref="Command.Sequence"/>: of an order to walk and F on one tick the later one wins.</param>
        public SmithOrder(int seat, int sequence, SmithOrderKind kind)
        {
            Seat = seat;
            Sequence = sequence;
            Kind = kind;
        }

        public int Seat { get; }
        public int Sequence { get; }
        public SmithOrderKind Kind { get; }
    }

    /// <summary>A press of F that waits for him to kneel.</summary>
    public readonly struct ClaimPress
    {
        public ClaimPress(int sequence, int tick)
        {
            Sequence = sequence;
            Tick = tick;
        }

        /// <summary>As <see cref="SmithOrder.Sequence"/>.</summary>
        public int Sequence { get; }

        /// <summary>On which it was read.</summary>
        public int Tick { get; }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(Sequence);
            hasher.Add(Tick);
        }
    }

    /// <summary>What ends a claim early (SPEC section 10). An enemy who only stands near does not.</summary>
    public enum ClaimBreak
    {
        None = 0,

        /// <summary>An enemy hero damaged HP or a shield. Minions, camps and structures do not count.</summary>
        EnemyHeroDamage = 1,

        /// <summary>Pushed.</summary>
        Displaced = 2,

        /// <summary>Walked, or is out of reach for whatever reason.</summary>
        Moved = 3,

        /// <summary>Let go of F (<see cref="SmithOrderKind.LetGo"/>).</summary>
        LetGo = 4,

        /// <summary>Began an ability, or the way home.</summary>
        Cast = 5,

        /// <summary>The rules see this one themselves.</summary>
        Died = 6,
    }

    /// <summary>What the Smith needs to know about one hero on one tick.</summary>
    public readonly struct SmithHero
    {
        /// <param name="pressesF">F went down on this tick. Still holding it from before does not count.</param>
        /// <param name="claimBreak">What this hero did or suffered on this tick that ends a claim. One is enough.</param>
        /// <param name="ping">The road this hero pinged on this tick.</param>
        public SmithHero(int id, Team team, Vec2 place, bool isAlive, bool pressesF = false,
            ClaimBreak claimBreak = ClaimBreak.None, SmithLane? ping = null)
        {
            if (id <= EntityIds.None) throw new ArgumentOutOfRangeException(nameof(id));
            Id = id;
            Team = team;
            Place = place;
            IsAlive = isAlive;
            PressesF = pressesF;
            ClaimBreak = isAlive ? claimBreak : ClaimBreak.Died;
            Ping = ping;
        }

        public int Id { get; }
        public Team Team { get; }
        public Vec2 Place { get; }
        public bool IsAlive { get; }
        public bool PressesF { get; }
        public ClaimBreak ClaimBreak { get; }
        public SmithLane? Ping { get; }
    }

    /// <summary>
    /// How far one team still has to go: along each road, from its foremost minion to the next intact enemy gate, or to
    /// the core once that gate is gone. Null for a road without a minion.
    /// </summary>
    public readonly struct RoadsLeft
    {
        public RoadsLeft(int? upperMm, int? lowerMm)
        {
            if (upperMm < 0) throw new ArgumentOutOfRangeException(nameof(upperMm));
            if (lowerMm < 0) throw new ArgumentOutOfRangeException(nameof(lowerMm));
            UpperMm = upperMm;
            LowerMm = lowerMm;
        }

        public int? UpperMm { get; }
        public int? LowerMm { get; }

        /// <summary>The road with the least left. Equal, or no minion at all: upper.</summary>
        public SmithLane Shortest =>
            LowerMm.HasValue && (!UpperMm.HasValue || LowerMm < UpperMm) ? SmithLane.Lower : SmithLane.Upper;
    }
}
