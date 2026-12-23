using Relay.Sim;

namespace Relay.Protocol
{
    /// <summary>
    /// Something about units, gold or the match that a player should see or hear, but that is no hit. Same fields as <see cref="MatchEvent"/>.
    /// What the kinds mean is in <see cref="MatchEventKind"/>. A player is told only of what he may know: the server leaves out the rest, and the
    /// names of those he does not see. Nothing changes because of it: gold, levels and HP come from snapshots.
    /// </summary>
    public sealed class AnnouncementMessage : Message
    {
        public AnnouncementMessage(int tick, int number, MatchEventKind kind, int unitId, int otherId, Team? team, Vec2? place, int amount)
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

        public override MessageType Type => MessageType.Announcement;

        /// <summary>The tick on which it happened.</summary>
        public int Tick { get; }

        /// <summary>Counts up from 1 without a gap through all that this seat was told. The receiver uses it to ignore copies.</summary>
        public int Number { get; }

        public MatchEventKind Kind { get; }

        /// <summary>As <see cref="UnitSnapshot.Id"/>. <see cref="EntityIds.None"/> when it is about the match.</summary>
        public int UnitId { get; }

        /// <summary><see cref="EntityIds.None"/> also when there is one whom the player does not see.</summary>
        public int OtherId { get; }

        public Team? Team { get; }

        /// <summary>Null when the kind has none.</summary>
        public Vec2? Place { get; }

        public int Amount { get; }

        internal override MessageRefusal Check()
        {
            if (Kind < MatchEventKind.Spawned || Kind > MatchEventKind.RecallEnded || Team < Sim.Team.Blue || Team > Sim.Team.Red) return MessageRefusal.UnknownEnum;
            if (Tick < 0 || Number < 1 || Amount < 0 || !WireLimits.IsEntityOrNone(UnitId) || !WireLimits.IsEntityOrNone(OtherId)) return MessageRefusal.OutOfRange;
            if (Place is Vec2 place && !Crossroads.Contains(place)) return MessageRefusal.OutOfRange;
            bool isAboutTheMatch = Kind == MatchEventKind.OvertimeStarted || Kind == MatchEventKind.RingChanged || Kind == MatchEventKind.MatchEnded;
            return isAboutTheMatch == (UnitId == EntityIds.None) ? MessageRefusal.None : MessageRefusal.Contradiction;
        }

        internal override void Write(ref WireWriter writer)
        {
            writer.WriteI32(Tick);
            writer.WriteI32(Number);
            writer.WriteU8((byte)Kind);
            writer.WriteU16((ushort)UnitId);
            writer.WriteU16((ushort)OtherId);
            writer.WriteU8(Team.HasValue ? (byte)(Team.Value + 1) : (byte)0);
            writer.WriteBool(Place.HasValue);
            if (Place is Vec2 place) OwnSnapshot.Write(ref writer, place);
            writer.WriteI32(Amount);
        }

        internal static MessageRefusal Read(ref WireReader reader, out Message? message)
        {
            message = null;
            int tick = reader.ReadI32();
            int number = reader.ReadI32();
            var kind = (MatchEventKind)reader.ReadU8();
            int unitId = reader.ReadU16();
            int otherId = reader.ReadU16();
            byte team = reader.ReadU8(), hasPlace = reader.ReadU8();
            // Not ReadBool: that would call a bad flag a bad length.
            if (hasPlace > 1) return MessageRefusal.UnknownEnum;
            var place = hasPlace == 1 ? OwnSnapshot.ReadVec2(ref reader) : (Vec2?)null;
            message = new AnnouncementMessage(tick, number, kind, unitId, otherId, team == 0 ? (Team?)null : (Team)(team - 1), place, reader.ReadI32());
            return MessageRefusal.None;
        }
    }
}
