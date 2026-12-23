namespace Relay.Sim
{
    /// <summary>A block that has not been answered yet.</summary>
    public readonly struct SmithReturn
    {
        internal SmithReturn(int heroId, Vec2 place, Direction direction, int leaveTick)
        {
            HeroId = heroId;
            Place = place;
            Direction = direction;
            LeaveTick = leaveTick;
        }

        /// <summary>Who blocked. The return hits that hero's enemies, also when the hero is dead by then.</summary>
        public int HeroId { get; }

        /// <summary>Where the hero stood at the block.</summary>
        public Vec2 Place { get; }

        public Direction Direction { get; }
        public int LeaveTick { get; }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(HeroId);
            hasher.Add(Place.X);
            hasher.Add(Place.Y);
            hasher.Add(Direction.X);
            hasher.Add(Direction.Y);
            hasher.Add(LeaveTick);
        }
    }

    /// <summary>One hero who is claiming.</summary>
    public readonly struct SmithClaim
    {
        internal SmithClaim(int heroId, int startTick, SmithLane? ping)
        {
            HeroId = heroId;
            StartTick = startTick;
            Ping = ping;
        }

        public int HeroId { get; }

        /// <summary>It is done on this tick plus <see cref="SmithClock.ClaimTicks"/>.</summary>
        public int StartTick { get; }

        internal bool IsDone(int tick) => tick >= StartTick + SmithClock.ClaimTicks;

        /// <summary>The road this hero pinged last since the start.</summary>
        public SmithLane? Ping { get; }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(HeroId);
            hasher.Add(StartTick);
            hasher.Add(Ping.HasValue);
            if (Ping.HasValue) hasher.Add((int)Ping.Value);
        }
    }

    /// <summary>The reward: siege rams like any other (ruling R6), on top of what the wave has anyway.</summary>
    public readonly struct SmithRam
    {
        internal SmithRam(SmithLane lane, int waveTick, int count)
        {
            Lane = lane;
            WaveTick = waveTick;
            Count = count;
        }

        public SmithLane Lane { get; }

        /// <summary>They come with the wave of this tick.</summary>
        public int WaveTick { get; }

        /// <summary>From <see cref="SmithState.RamsByVisit"/>.</summary>
        public int Count { get; }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add((int)Lane);
            hasher.Add(WaveTick);
            hasher.Add(Count);
        }
    }
}
