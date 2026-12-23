namespace Relay.Sim
{
    /// <summary>
    /// Something about units, gold or the match that is no hit (those are <see cref="SimEvent"/>). For screens, sounds and logs.
    /// No rule may read it. Make them with <see cref="TickData.Announce"/>.
    /// </summary>
    public readonly struct MatchEvent
    {
        internal MatchEvent(int tick, int number, MatchEventKind kind, int unitId, int otherId, Team? team, Vec2 place, int amount)
        {
            Tick = tick;
            Number = number;
            Kind = kind;
            UnitId = unitId;
            OtherId = otherId;
            Team = team;
            Place = place;
            Amount = amount;
        }

        public int Tick { get; }

        /// <summary>From the same count as <see cref="SimEvent.Number"/>.</summary>
        public int Number { get; }

        public MatchEventKind Kind { get; }

        /// <summary>Who it is about. <see cref="EntityIds.None"/> when it is about the match.</summary>
        public int UnitId { get; }

        public int OtherId { get; }
        public Team? Team { get; }
        public Vec2 Place { get; }
        public int Amount { get; }
    }

    /// <summary>Each says what it has besides the unit. The rest is empty. The numbers will go over the wire: add new ones at the end.</summary>
    public enum MatchEventKind
    {
        /// <summary>A minion or camp stands on the map now, or a hero is back. Has the place, and the team if there is one.</summary>
        Spawned = 1,

        /// <summary>Taken off the map at 15:00. Nobody gets anything for it.</summary>
        Removed = 2,

        /// <summary>A camp was hit for the first time. Has the hero. ResolveHits announces it.</summary>
        CampWoke = 3,

        /// <summary>A camp goes home and cannot be hurt.</summary>
        CampGaveUp = 4,

        /// <summary>A camp is home and full.</summary>
        CampGotHome = 5,

        /// <summary>The tell. Has the middle of the circle, and as amount the tick on which it lands.</summary>
        SlamStarted = 6,

        /// <summary>Has the middle of the circle.</summary>
        SlamLanded = 7,

        /// <summary>Has the HP it got, and the camp it killed or the core of its fountain.</summary>
        Healed = 8,

        /// <summary>A hero gets gold. Has how much, and what died for it, if anything.</summary>
        GoldEarned = 9,

        /// <summary>A hero goes up. The amount is the new level.</summary>
        LevelReached = 10,

        /// <summary>Tied at 15:00.</summary>
        OvertimeStarted = 11,

        /// <summary>Another team holds the ring now, or nobody. Has the team.</summary>
        RingChanged = 12,

        /// <summary>The amount is the <see cref="MatchStatus"/>, and there is a team if one has won.</summary>
        MatchEnded = 13,

        /// <summary>A hero died. Has who took it down, if anyone, and as amount the tick on which it is back.</summary>
        HeroFell = 14,

        /// <summary>A hero stands still to go home. The amount is the tick on which it is there.</summary>
        RecallStarted = 15,

        /// <summary>It is over. The amount is 1 when the hero is home and 0 when something ended it. Has the place where it stood until now.</summary>
        RecallEnded = 16,
    }
}
