using Relay.Sim;

namespace Relay.Protocol
{
    /// <summary>
    /// A wall that a hero has raised, or the seam where it will rise (<see cref="Rampart"/>). Only for who sees it. It does not say who raised it, because that could be
    /// someone the player cannot see.
    /// </summary>
    public readonly struct RampartSnapshot
    {
        public RampartSnapshot(Team team, Vec2 place, Vec2 aim, int lengthMm, int widthMm, int riseTick, int endTick)
        {
            Team = team;
            Place = place;
            Aim = aim;
            LengthMm = lengthMm;
            WidthMm = widthMm;
            RiseTick = riseTick;
            EndTick = endTick;
        }

        public Team Team { get; }

        /// <summary>Its middle.</summary>
        public Vec2 Place { get; }

        /// <summary>Across it, as <see cref="HeroSnapshot.Facing"/>.</summary>
        public Vec2 Aim { get; }

        public int LengthMm { get; }
        public int WidthMm { get; }

        /// <summary>Up to and with this tick it is only a seam on the ground.</summary>
        public int RiseTick { get; }

        /// <summary>The first tick without it, unless its owner dies sooner.</summary>
        public int EndTick { get; }

        public static RampartSnapshot From(in Rampart rampart) =>
            new RampartSnapshot(rampart.Team, rampart.Place, new Vec2(rampart.Aim.X, rampart.Aim.Y), rampart.LengthMm, rampart.WidthMm, rampart.RiseTick, rampart.EndTick);

        internal MessageRefusal Check(int tick)
        {
            if (Team < Team.Blue || Team > Team.Red) return MessageRefusal.UnknownEnum;
            return Crossroads.Contains(Place) && WireLimits.IsDirection(Aim) && LengthMm >= 1 && LengthMm <= WallDef.MostMm && WidthMm >= 1 && WidthMm <= WallDef.MostMm
                && RiseTick >= 0 && EndTick > RiseTick && EndTick > tick ? MessageRefusal.None : MessageRefusal.OutOfRange;
        }

        internal void Write(ref WireWriter writer)
        {
            writer.WriteU8((byte)Team);
            OwnSnapshot.Write(ref writer, Place);
            OwnSnapshot.Write(ref writer, Aim);
            writer.WriteI32(LengthMm);
            writer.WriteI32(WidthMm);
            writer.WriteI32(RiseTick);
            writer.WriteI32(EndTick);
        }

        internal static RampartSnapshot Read(ref WireReader reader) => new RampartSnapshot((Team)reader.ReadU8(), OwnSnapshot.ReadVec2(ref reader), OwnSnapshot.ReadVec2(ref reader),
            reader.ReadI32(), reader.ReadI32(), reader.ReadI32(), reader.ReadI32());
    }
}
