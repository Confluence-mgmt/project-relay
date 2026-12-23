using Relay.Sim;

namespace Relay.Protocol
{
    /// <summary>
    /// What a hero has drawn on the ground (<see cref="GroundArea"/>): where, when, and whether it slows. Only for who sees it. It does not say who drew it, because that
    /// could be someone the player cannot see, and not how much it hurts.
    /// </summary>
    public readonly struct AreaSnapshot
    {
        /// <summary>Of <see cref="Count"/> and <see cref="EveryTicks"/>. Far more than any area needs, and too few to overflow a tick.</summary>
        public const int MostTicks = 1_000;

        public AreaSnapshot(Team team, Vec2 place, Vec2 aim, int lengthMm, int radiusMm, int startTick, int firstTick, int count, int everyTicks, int slowBp)
        {
            Team = team;
            Place = place;
            Aim = aim;
            LengthMm = lengthMm;
            RadiusMm = radiusMm;
            StartTick = startTick;
            FirstTick = firstTick;
            Count = count;
            EveryTicks = everyTicks;
            SlowBp = slowBp;
        }

        public Team Team { get; }

        /// <summary>The middle of a circle, the beginning of a strip.</summary>
        public Vec2 Place { get; }

        /// <summary>Where a strip leads, as <see cref="HeroSnapshot.Facing"/>.</summary>
        public Vec2 Aim { get; }

        /// <summary>0 for a circle.</summary>
        public int LengthMm { get; }

        /// <summary>Of the circle, or half the width of the strip.</summary>
        public int RadiusMm { get; }

        /// <summary>When it was drawn.</summary>
        public int StartTick { get; }

        /// <summary>When it works for the first time.</summary>
        public int FirstTick { get; }

        /// <summary>How often it works.</summary>
        public int Count { get; }

        public int EveryTicks { get; }

        /// <summary>Of a field that slows and does nothing else, in basis points. 0 for one that hurts.</summary>
        public int SlowBp { get; }

        /// <summary>The first tick without it, unless its owner dies sooner.</summary>
        public int EndTick => FirstTick + (Count - 1) * EveryTicks + 1;

        public static AreaSnapshot From(in GroundArea area)
        {
            AreaDef def = area.Def;
            int slow = def.Damage == 0 && def.Status is HitStatus status && status.Kind == StatusKind.Slow ? status.AmountBp : 0;
            return new AreaSnapshot(area.Team, area.Place, new Vec2(area.Aim.X, area.Aim.Y), def.LengthMm, def.RadiusMm, area.StartTick, area.StartTick + def.FirstTick, def.Count,
                def.EveryTicks, slow);
        }

        /// <summary>For the small world of a client. It belongs to nobody there, and its damage says only that there is some.</summary>
        public GroundArea ToArea()
        {
            var slow = SlowBp > 0 ? new HitStatus(StatusKind.Slow, SlowBp, EveryTicks + 1) : (HitStatus?)null;
            var def = new AreaDef(0, FirstTick - StartTick, Count, EveryTicks, LengthMm, RadiusMm, 0, slow.HasValue ? 0 : 1, slow);
            return new GroundArea(Team, EntityIds.None, 0, def, Place, Direction.From(Aim), StartTick);
        }

        internal MessageRefusal Check(int tick)
        {
            if (Team < Team.Blue || Team > Team.Red) return MessageRefusal.UnknownEnum;
            return Crossroads.Contains(Place) && WireLimits.IsDirection(Aim) && LengthMm >= 0 && LengthMm <= AreaDef.MostMm && RadiusMm >= 1 && RadiusMm <= AreaDef.MostMm
                && StartTick >= 0 && StartTick < tick && FirstTick >= StartTick && FirstTick - StartTick <= MostTicks && Count >= 1 && Count <= MostTicks
                && EveryTicks >= (Count > 1 ? 1 : 0) && EveryTicks <= MostTicks && SlowBp >= 0 && SlowBp <= DamageFormula.FullBp && EndTick > tick
                    ? MessageRefusal.None : MessageRefusal.OutOfRange;
        }

        internal void Write(ref WireWriter writer)
        {
            writer.WriteU8((byte)Team);
            OwnSnapshot.Write(ref writer, Place);
            OwnSnapshot.Write(ref writer, Aim);
            writer.WriteI32(LengthMm);
            writer.WriteI32(RadiusMm);
            writer.WriteI32(StartTick);
            writer.WriteI32(FirstTick);
            writer.WriteI32(Count);
            writer.WriteI32(EveryTicks);
            writer.WriteI32(SlowBp);
        }

        internal static AreaSnapshot Read(ref WireReader reader) => new AreaSnapshot((Team)reader.ReadU8(), OwnSnapshot.ReadVec2(ref reader), OwnSnapshot.ReadVec2(ref reader),
            reader.ReadI32(), reader.ReadI32(), reader.ReadI32(), reader.ReadI32(), reader.ReadI32(), reader.ReadI32(), reader.ReadI32());
    }
}
