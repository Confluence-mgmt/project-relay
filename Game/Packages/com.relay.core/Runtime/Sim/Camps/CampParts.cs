using System;

namespace Relay.Sim
{
    /// <summary>What a camp needs to know about one hero on one tick.</summary>
    public readonly struct CampHero
    {
        public CampHero(int id, Vec2 place, bool isAlive)
        {
            if (id <= EntityIds.None) throw new ArgumentOutOfRangeException(nameof(id));
            Id = id;
            Place = place;
            IsAlive = isAlive;
        }

        public int Id { get; }
        public Vec2 Place { get; }
        public bool IsAlive { get; }
    }

    /// <summary>What one team sees of a camp on one tick.</summary>
    public readonly struct CampSight
    {
        /// <param name="seesCamp">The place where it stands now. Not read while it is away.</param>
        /// <param name="seesHome">Its home, whether it is there or not. While it is at home this is the same.</param>
        public CampSight(bool seesCamp, bool seesHome)
        {
            SeesCamp = seesCamp;
            SeesHome = seesHome;
        }

        public bool SeesCamp { get; }
        public bool SeesHome { get; }
    }

    /// <summary>One hit a camp took.</summary>
    public readonly struct CampDamage
    {
        internal CampDamage(int heroId, int tick, int damage)
        {
            HeroId = heroId;
            Tick = tick;
            Damage = damage;
        }

        public int HeroId { get; }
        public int Tick { get; }
        public int Damage { get; }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(HeroId);
            hasher.Add(Tick);
            hasher.Add(Damage);
        }
    }

    /// <summary>An attack that everyone can see coming.</summary>
    public readonly struct CampTell
    {
        internal CampTell(int heroId, Vec2 place, int landTick)
        {
            HeroId = heroId;
            Place = place;
            LandTick = landTick;
        }

        /// <summary>Who will be bitten or shot at. <see cref="EntityIds.None"/> for a slam, which hits everyone in its circle.</summary>
        public int HeroId { get; }

        /// <summary>Where the camp stood when it began. For a slam the middle of the circle.</summary>
        public Vec2 Place { get; }

        /// <summary>When it lands, or when the shot leaves.</summary>
        public int LandTick { get; }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(HeroId);
            hasher.Add(Place.X);
            hasher.Add(Place.Y);
            hasher.Add(LandTick);
        }
    }

    public enum CampTimerKind
    {
        /// <summary>As far as the team knows it is there. That can be wrong, and then nobody has told them yet.</summary>
        Standing = 1,

        /// <summary>It comes back on <see cref="CampTimer.ReturnTick"/>.</summary>
        Returns = 2,

        /// <summary>The team found its home empty and has not seen it die. It may still live and fight somewhere near.</summary>
        Unknown = 3,

        /// <summary>It does not come back before 15:00, or 15:00 is over.</summary>
        Over = 4,
    }

    /// <summary>What one team may see on its map about one camp.</summary>
    public readonly struct CampTimer
    {
        internal CampTimer(CampTimerKind kind, int returnTick = 0)
        {
            Kind = kind;
            ReturnTick = returnTick;
        }

        public CampTimerKind Kind { get; }

        /// <summary>Zero for every kind except <see cref="CampTimerKind.Returns"/>.</summary>
        public int ReturnTick { get; }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add((int)Kind);
            hasher.Add(ReturnTick);
        }
    }
}
