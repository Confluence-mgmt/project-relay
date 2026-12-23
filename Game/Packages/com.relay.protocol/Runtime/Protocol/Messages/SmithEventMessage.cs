using Relay.Sim;

namespace Relay.Protocol
{
    /// <summary>
    /// Something the Smith did or somebody did to him, for screens and sounds: same fields as <see cref="SmithEvent"/>, and what each kind has is said at
    /// <see cref="SmithEventKind"/>. All of it is public, so everyone gets the same ones with the same numbers. Nothing changes because of it: what is
    /// true now is in <see cref="SmithSnapshot"/>.
    /// </summary>
    public sealed class SmithEventMessage : Message
    {
        public SmithEventMessage(int tick, int number, SmithEventKind kind, int heroId = EntityIds.None, Team? team = null, Vec2? place = null, Vec2? direction = null,
            ClaimBreak claimBreak = ClaimBreak.None, SmithLane? lane = null)
        {
            Tick = tick;
            Number = number;
            Kind = kind;
            HeroId = heroId;
            Team = team;
            Place = place;
            Direction = direction;
            ClaimBreak = claimBreak;
            Lane = lane;
        }

        public override MessageType Type => MessageType.SmithEvent;

        /// <summary>The tick on which it happened.</summary>
        public int Tick { get; }

        /// <summary>Counts up from 1 without a gap through the whole match. The receiver uses it to ignore copies.</summary>
        public int Number { get; }

        public SmithEventKind Kind { get; }

        /// <summary><see cref="EntityIds.None"/> when the kind has none. It can be a hero that the player does not see now.</summary>
        public int HeroId { get; }

        /// <summary>Null when the kind has none.</summary>
        public Team? Team { get; }

        /// <summary>Null when the kind has none.</summary>
        public Vec2? Place { get; }

        /// <summary>As <see cref="HeroSnapshot.Facing"/>. Null when the kind has none.</summary>
        public Vec2? Direction { get; }

        /// <summary>Why a claim ended early.</summary>
        public ClaimBreak ClaimBreak { get; }

        /// <summary>Where the rams go. Null when the kind has none.</summary>
        public SmithLane? Lane { get; }

        public static SmithEventMessage From(int tick, int number, SmithEvent said) => new SmithEventMessage(tick, number, said.Kind, said.HeroId, said.Team,
            HasPlace(said.Kind) ? said.Place : (Vec2?)null, HasDirection(said.Kind) ? SmithSnapshot.ToVec2(said.Direction) : (Vec2?)null, said.ClaimBreak, said.Lane);

        private static bool HasDirection(SmithEventKind kind) => kind == SmithEventKind.WindupStarted || kind == SmithEventKind.AimLocked || HasPlace(kind);

        private static bool HasPlace(SmithEventKind kind) => kind == SmithEventKind.WaveLeft || kind == SmithEventKind.SealBroken || kind == SmithEventKind.ReturnLeft;

        private static bool HasTeam(SmithEventKind kind) => kind == SmithEventKind.ClaimStarted || kind == SmithEventKind.ClaimBroken || kind == SmithEventKind.Claimed;

        private static bool HasHero(SmithEventKind kind) => HasTeam(kind) || kind == SmithEventKind.SealBroken || kind == SmithEventKind.ReturnLeft;

        internal override MessageRefusal Check()
        {
            if (Kind < SmithEventKind.Warned || Kind > SmithEventKind.Expired || Team < Sim.Team.Blue || Team > Sim.Team.Red
                || ClaimBreak < ClaimBreak.None || ClaimBreak > ClaimBreak.Died || Lane is SmithLane lane && !SmithSnapshot.IsLane(lane)) return MessageRefusal.UnknownEnum;
            if (Tick < 0 || Number < 1 || HeroId != EntityIds.None && !EntityIds.IsHero(HeroId)) return MessageRefusal.OutOfRange;
            if (Place is Vec2 place && !Crossroads.Contains(place) || Direction is Vec2 direction && !WireLimits.IsDirection(direction)) return MessageRefusal.OutOfRange;
            return (HeroId != EntityIds.None) == HasHero(Kind) && Team.HasValue == HasTeam(Kind) && Place.HasValue == HasPlace(Kind) && Direction.HasValue == HasDirection(Kind)
                && (ClaimBreak != ClaimBreak.None) == (Kind == SmithEventKind.ClaimBroken) && Lane.HasValue == (Kind == SmithEventKind.Claimed)
                ? MessageRefusal.None : MessageRefusal.Contradiction;
        }

        /// <summary>Only what the kind has.</summary>
        internal override void Write(ref WireWriter writer)
        {
            writer.WriteI32(Tick);
            writer.WriteI32(Number);
            writer.WriteU8((byte)Kind);
            if (HasHero(Kind)) writer.WriteU8((byte)HeroId);
            if (HasTeam(Kind)) writer.WriteU8((byte)Team!.Value);
            if (HasPlace(Kind)) OwnSnapshot.Write(ref writer, Place!.Value);
            if (HasDirection(Kind)) OwnSnapshot.Write(ref writer, Direction!.Value);
            if (Kind == SmithEventKind.ClaimBroken) writer.WriteU8((byte)ClaimBreak);
            if (Kind == SmithEventKind.Claimed) writer.WriteU8((byte)Lane!.Value);
        }

        internal static MessageRefusal Read(ref WireReader reader, out Message? message)
        {
            int tick = reader.ReadI32();
            int number = reader.ReadI32();
            var kind = (SmithEventKind)reader.ReadU8();
            int hero = HasHero(kind) ? reader.ReadU8() : EntityIds.None;
            var team = HasTeam(kind) ? (Team)reader.ReadU8() : (Team?)null;
            var place = HasPlace(kind) ? OwnSnapshot.ReadVec2(ref reader) : (Vec2?)null;
            var direction = HasDirection(kind) ? OwnSnapshot.ReadVec2(ref reader) : (Vec2?)null;
            var why = kind == SmithEventKind.ClaimBroken ? (ClaimBreak)reader.ReadU8() : ClaimBreak.None;
            var lane = kind == SmithEventKind.Claimed ? (SmithLane)reader.ReadU8() : (SmithLane?)null;
            message = new SmithEventMessage(tick, number, kind, hero, team, place, direction, why, lane);
            return MessageRefusal.None;
        }
    }
}
