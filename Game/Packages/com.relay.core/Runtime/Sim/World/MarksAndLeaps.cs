using System;

namespace Relay.Sim
{
    // What it takes for an assassin: a strike that marks someone, a leap to whoever is marked, and an afterimage that strikes along the
    // way of that leap. The rules are in Casting/Leaps.cs, Casting/Echoes.cs and Combat/Marks.cs.

    /// <summary>
    /// The dash of this cast goes to the hero whom this one has marked, wherever he runs meanwhile, and hits him on its last tick. Its
    /// <see cref="DashDef.DistanceMm"/> is how far away he may be at the press, and at the same time the most that it covers.
    /// </summary>
    public readonly struct LeapDef
    {
        public LeapDef(int damage, int reachMm, int trailTicks, AmountId amount = default)
        {
            if (damage <= 0) throw new ArgumentOutOfRangeException(nameof(damage));
            if (reachMm <= 0) throw new ArgumentOutOfRangeException(nameof(reachMm));
            if (trailTicks <= 0) throw new ArgumentOutOfRangeException(nameof(trailTicks));
            Damage = damage;
            ReachMm = reachMm;
            TrailTicks = trailTicks;
            Amount = amount;
        }

        /// <summary>To the marked one, and to nobody else.</summary>
        public int Damage { get; }

        /// <summary>Center to center when the leap is over. Whoever is further away by then has got away.</summary>
        public int ReachMm { get; }

        /// <summary>For how long after the arrival an <see cref="EchoDef"/> can repeat it.</summary>
        public int TrailTicks { get; }

        /// <summary>As <see cref="StrikeDef.Amount"/>.</summary>
        public AmountId Amount { get; }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(Damage);
            hasher.Add(ReachMm);
            hasher.Add(TrailTicks);
            hasher.Add((int)Amount);
        }
    }

    /// <summary>An afterimage makes the last leap once more, on the ground where it was: everyone hostile whom it touches is hit. No guard stops it.</summary>
    public readonly struct EchoDef
    {
        public EchoDef(int landTick, int widthMm, int damage, AmountId amount = default)
        {
            if (landTick < 1) throw new ArgumentOutOfRangeException(nameof(landTick));
            if (widthMm <= 0) throw new ArgumentOutOfRangeException(nameof(widthMm));
            if (damage <= 0) throw new ArgumentOutOfRangeException(nameof(damage));
            LandTick = landTick;
            WidthMm = widthMm;
            Damage = damage;
            Amount = amount;
        }

        /// <summary>Of the cast. Until then everyone who looks there sees the strip.</summary>
        public int LandTick { get; }

        /// <summary>The full width. As with a shot, it touches whoever is no further from the line than half of this and his radius.</summary>
        public int WidthMm { get; }

        public int Damage { get; }

        /// <summary>As <see cref="StrikeDef.Amount"/>.</summary>
        public AmountId Amount { get; }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(LandTick);
            hasher.Add(WidthMm);
            hasher.Add(Damage);
            hasher.Add((int)Amount);
        }
    }

    /// <summary>Whom a hero has marked. One at a time.</summary>
    public readonly struct HeroMark
    {
        public HeroMark(int targetId, int castId, int endTick)
        {
            TargetId = targetId;
            CastId = castId;
            EndTick = endTick;
        }

        public int TargetId { get; }

        /// <summary>The cast that did it. It marks nobody else after that.</summary>
        public int CastId { get; }

        /// <summary>The first tick on which it is over.</summary>
        public int EndTick { get; }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(TargetId);
            hasher.Add(CastId);
            hasher.Add(EndTick);
        }
    }

    /// <summary>The last leap of a hero: first where it is going, and then the way that it went.</summary>
    public readonly struct LeapTrail
    {
        public LeapTrail(int targetId, Vec2 from, Vec2 to, Vec2 goal, int endTick)
        {
            TargetId = targetId;
            From = from;
            To = to;
            Goal = goal;
            EndTick = endTick;
        }

        public int TargetId { get; }

        /// <summary>Where the hero stood at the press.</summary>
        public Vec2 From { get; }

        /// <summary>How far it has come.</summary>
        public Vec2 To { get; }

        /// <summary>Where the marked one is, or was last seen.</summary>
        public Vec2 Goal { get; }

        /// <summary>The first tick on which it is too late to repeat it.</summary>
        public int EndTick { get; }

        internal LeapTrail Toward(Vec2 goal) => new LeapTrail(TargetId, From, To, goal, EndTick);
        internal LeapTrail UpTo(Vec2 to) => new LeapTrail(TargetId, From, to, Goal, EndTick);
        internal LeapTrail Until(int endTick) => new LeapTrail(TargetId, From, To, Goal, endTick);

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(TargetId);
            hasher.Add(From.X);
            hasher.Add(From.Y);
            hasher.Add(To.X);
            hasher.Add(To.Y);
            hasher.Add(Goal.X);
            hasher.Add(Goal.Y);
            hasher.Add(EndTick);
        }
    }
}
