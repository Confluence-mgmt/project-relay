using Relay.Sim;

namespace Relay.Protocol
{
    /// <summary>
    /// A strip on the ground on which something will strike in a moment: the afterimage of a leap (<see cref="EchoDef"/>). For everyone who sees any of it, so that
    /// he can walk out of it. It does not say whose it is, because that one may be out of sight. It is round at both ends (<see cref="Echoes.Touches"/>).
    /// </summary>
    public readonly struct StripSnapshot
    {
        public StripSnapshot(Team team, Vec2 from, Vec2 to, int widthMm, int landTick)
        {
            Team = team;
            From = from;
            To = to;
            WidthMm = widthMm;
            LandTick = landTick;
        }

        /// <summary>Of its owner. It hurts the other one.</summary>
        public Team Team { get; }

        public Vec2 From { get; }
        public Vec2 To { get; }

        /// <summary>The full width.</summary>
        public int WidthMm { get; }

        /// <summary>The server tick on which it strikes.</summary>
        public int LandTick { get; }

        public static StripSnapshot Of(in GroundStrip strip) => new StripSnapshot(strip.Team, strip.From, strip.To, strip.WidthMm, strip.LandTick);

        internal MessageRefusal Check(int tick)
        {
            if (Team < Team.Blue || Team > Team.Red) return MessageRefusal.UnknownEnum;
            return Crossroads.Contains(From) && Crossroads.Contains(To) && WidthMm >= 1 && WidthMm <= WallDef.MostMm && LandTick >= tick ? MessageRefusal.None : MessageRefusal.OutOfRange;
        }

        internal void Write(ref WireWriter writer)
        {
            writer.WriteU8((byte)Team);
            OwnSnapshot.Write(ref writer, From);
            OwnSnapshot.Write(ref writer, To);
            writer.WriteI32(WidthMm);
            writer.WriteI32(LandTick);
        }

        internal static StripSnapshot Read(ref WireReader reader) =>
            new StripSnapshot((Team)reader.ReadU8(), OwnSnapshot.ReadVec2(ref reader), OwnSnapshot.ReadVec2(ref reader), reader.ReadI32(), reader.ReadI32());
    }
}
