using System;

namespace Relay.Sim
{
    /// <summary>A mark on the ground to which its owner can jump once, with a second press of the same button.</summary>
    public readonly struct BeaconDef
    {
        /// <param name="songMm">0 for a beacon to jump to.</param>
        public BeaconDef(int riseTick, int ticks, int rangeMm, int songMm = 0)
        {
            if (songMm < 0) throw new ArgumentOutOfRangeException(nameof(songMm));
            if (riseTick < 1) throw new ArgumentOutOfRangeException(nameof(riseTick));
            if (ticks < 1) throw new ArgumentOutOfRangeException(nameof(ticks));
            if (rangeMm < 1) throw new ArgumentOutOfRangeException(nameof(rangeMm));
            RiseTick = riseTick;
            Ticks = ticks;
            RangeMm = rangeMm;
            SongMm = songMm;
        }

        /// <summary>Until then it is only announced, and a stun takes it away.</summary>
        public int RiseTick { get; }

        /// <summary>120 after a rise on tick 6: the jump is possible on the ticks 7 to 125 of the cast, and on 126 it is gone.</summary>
        public int Ticks { get; }

        /// <summary>The furthest from the hero.</summary>
        public int RangeMm { get; }

        /// <summary>The second press does not jump: it uses the beacon up and heals every friend so near to it (<see cref="SpecId.Healer"/>). 0 for the jump.</summary>
        public int SongMm { get; }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(RiseTick);
            hasher.Add(Ticks);
            hasher.Add(RangeMm);
            hasher.Add(SongMm);
        }
    }

    /// <summary>A beacon on the map (<see cref="BeaconDef"/>). It has no body: nobody bumps into it, and nobody can hit it. It is gone when it was used, when its time is over, or when its owner dies.</summary>
    public readonly struct Beacon
    {
        /// <param name="castId">0 for a client: then no stun takes it away.</param>
        public Beacon(Team team, int ownerId, int castId, Vec2 place, int riseTick, int endTick)
        {
            Team = team;
            OwnerId = ownerId;
            CastId = castId;
            Place = place;
            RiseTick = riseTick;
            EndTick = endTick;
        }

        public Team Team { get; }

        /// <summary><see cref="EntityIds.None"/> for a client whose own it is not.</summary>
        public int OwnerId { get; }

        public int CastId { get; }
        public Vec2 Place { get; }
        public int RiseTick { get; }

        /// <summary>The first tick without it.</summary>
        public int EndTick { get; }

        /// <summary>Its owner can jump to it on this tick.</summary>
        public bool IsUp(int tick) => tick > RiseTick && tick < EndTick;

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add((int)Team);
            hasher.Add(OwnerId);
            hasher.Add(CastId);
            hasher.Add(Place.X);
            hasher.Add(Place.Y);
            hasher.Add(RiseTick);
            hasher.Add(EndTick);
        }
    }
}
