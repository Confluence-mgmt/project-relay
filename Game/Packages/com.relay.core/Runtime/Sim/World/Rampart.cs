using System;

namespace Relay.Sim
{
    /// <summary>
    /// A wall that someone raises for a while (<see cref="WallDef"/>), straight across his aim. First it is only a seam on the ground that tells where it will come.
    /// From the end of <see cref="RiseTick"/> on it stops bodies, shots and sight of both teams, until it falls: when its time is over, or at once when
    /// its owner dies.
    /// </summary>
    public readonly struct Rampart
    {
        /// <summary>Its own coordinates count in quarters of a millimetre, or a body that slides along a slanted wall would catch on the rounding.</summary>
        private const int Fine = 4;

        /// <param name="ownerId"><see cref="EntityIds.None"/> for a client that is not told: then nobody's death takes it down.</param>
        /// <param name="castId">The same: then no stun takes the seam away.</param>
        public Rampart(Team team, int ownerId, int castId, Vec2 place, Direction aim, int lengthMm, int widthMm, int riseTick, int endTick)
        {
            Team = team;
            OwnerId = ownerId;
            CastId = castId;
            Place = place;
            Aim = aim;
            LengthMm = lengthMm;
            WidthMm = widthMm;
            RiseTick = riseTick;
            EndTick = endTick;
        }

        /// <summary>Of its owner. It stands in the way of both.</summary>
        public Team Team { get; }

        public int OwnerId { get; }
        public int CastId { get; }

        /// <summary>Its middle.</summary>
        public Vec2 Place { get; }

        /// <summary>Across the wall, away from its owner.</summary>
        public Direction Aim { get; }

        public int LengthMm { get; }

        /// <summary>How thick it is.</summary>
        public int WidthMm { get; }

        public int RiseTick { get; }

        /// <summary>The first tick without it.</summary>
        public int EndTick { get; }

        /// <summary>It was up when this tick began.</summary>
        public bool IsUp(int tick) => RiseTick < tick;

        /// <summary>
        /// Along the wall to the north, or to the middle of the map if neither end is further north. So the first of two ends is the same whoever raised it, and on the
        /// other half of the map it is the mirrored one.
        /// </summary>
        public Direction Along
        {
            get
            {
                bool isTurned = Aim.X < 0 || Aim.X == 0 && Aim.Y > 0 != Place.X > 0;
                return Direction.From(isTurned ? new Vec2(Aim.Y, -Aim.X) : new Vec2(-Aim.Y, Aim.X));
            }
        }

        /// <summary>True when a body on this way comes closer than its radius.</summary>
        public bool Overlaps(Vec2 from, Vec2 to, int bodyRadiusMm) =>
            Boxes.Overlap(Local(from), Local(to), LengthMm * Fine / 2, WidthMm * Fine / 2, bodyRadiusMm * Fine);

        /// <summary>True when a point on this way touches it, edge included.</summary>
        public bool Touches(Vec2 from, Vec2 to, out ImpactTime time) => Boxes.Touch(Local(from), Local(to), LengthMm * Fine / 2, WidthMm * Fine / 2, out time);

        /// <summary>This far along the wall from its middle, and this far across.</summary>
        public Vec2 At(int alongMm, int acrossMm) => Place + Along.Offset(alongMm) + Aim.Offset(acrossMm);

        /// <summary>Where a place is as seen from the wall: X along it and Y across.</summary>
        public Vec2 Seen(Vec2 place)
        {
            Vec2 fine = Local(place);
            return new Vec2((int)IntMath.DivRound(fine.X, Fine), (int)IntMath.DivRound(fine.Y, Fine));
        }

        private Vec2 Local(Vec2 place)
        {
            Vec2 off = place - Place;
            Direction along = Along;
            return new Vec2((int)IntMath.DivRound(((long)off.X * along.X + (long)off.Y * along.Y) * Fine, Direction.Scale),
                (int)IntMath.DivRound(((long)off.X * Aim.X + (long)off.Y * Aim.Y) * Fine, Direction.Scale));
        }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add((int)Team);
            hasher.Add(OwnerId);
            hasher.Add(CastId);
            hasher.Add(Place.X);
            hasher.Add(Place.Y);
            hasher.Add(Aim.X);
            hasher.Add(Aim.Y);
            hasher.Add(LengthMm);
            hasher.Add(WidthMm);
            hasher.Add(RiseTick);
            hasher.Add(EndTick);
        }
    }
}
