using System;
using System.Collections.Generic;
using System.Linq;
using Relay.Sim;

namespace Relay.Protocol
{
    /// <summary>
    /// The Smith as he is now (<see cref="SmithState"/>). All of it is public (SPEC sections 10 and 38), so both teams get the same: he stands in the
    /// middle, and everyone may see the line, the seals, the return to come, who claims and where the rams will go. A hero named here can still be
    /// someone the player does not see: then he is not in <see cref="SnapshotMessage.Heroes"/>.
    /// <para>For anyone who has just come, and for what stands still. What happens is said by <see cref="SmithEventMessage"/>.</para>
    /// </summary>
    public sealed class SmithSnapshot
    {
        private readonly KeptList<SmithClaimSnapshot> _claims = new KeptList<SmithClaimSnapshot>();

        /// <summary>To be filled.</summary>
        internal SmithSnapshot() { }

        internal void MakeRoom() => _claims.MakeRoom(WorldState.SeatCount);

        internal void Copy(SmithSnapshot other)
        {
            IsHere = other.IsHere;
            BrokenSeals = other.BrokenSeals;
            Aim = other.Aim;
            Return = other.Return;
            _claims.Copy(other._claims);
            BlueRams = other.BlueRams;
            RedRams = other.RedRams;
        }

        public SmithSnapshot(bool isHere, int brokenSeals, Vec2? aim, SmithReturnSnapshot? pending, IReadOnlyList<SmithClaimSnapshot> claims,
            SmithRamsSnapshot? blueRams, SmithRamsSnapshot? redRams)
        {
            IsHere = isHere;
            BrokenSeals = brokenSeals;
            Aim = aim;
            Return = pending;
            _claims.Copy(claims);
            BlueRams = blueRams;
            RedRams = redRams;
        }

        /// <summary>From his spawn until he is claimed or his time is up. His place is <see cref="SmithState.Place"/>.</summary>
        public bool IsHere { get; private set; }

        /// <summary>0 to <see cref="SmithState.Seals"/>.</summary>
        public int BrokenSeals { get; private set; }

        /// <summary>Both seals are gone and he can be claimed.</summary>
        public bool IsKneeling => IsHere && BrokenSeals == SmithState.Seals;

        /// <summary>Where the line points now, as <see cref="HeroSnapshot.Facing"/>. Null when no windup runs. It turns until <see cref="SmithEventKind.AimLocked"/>.</summary>
        public Vec2? Aim { get; private set; }

        /// <summary>A return that is about to leave.</summary>
        public SmithReturnSnapshot? Return { get; private set; }

        /// <summary>Who claims him, the earliest start first.</summary>
        public IReadOnlyList<SmithClaimSnapshot> Claims => _claims;

        /// <summary>What the last claim gave the blue team. Null once that wave has come.</summary>
        public SmithRamsSnapshot? BlueRams { get; private set; }

        /// <summary>The same for the red team.</summary>
        public SmithRamsSnapshot? RedRams { get; private set; }

        /// <summary>Null when he is away and no rams of his are still to come, which is most of the match.</summary>
        /// <param name="state">Of the match.</param>
        /// <param name="tick">The next one to work out, as in <see cref="SnapshotMessage.Tick"/>.</param>
        public static SmithSnapshot? From(SmithState state, int tick)
        {
            SmithRamsSnapshot? Coming(SmithRam? ram) => ram is SmithRam r && r.WaveTick >= tick ? new SmithRamsSnapshot(r.Lane, r.WaveTick, r.Count) : (SmithRamsSnapshot?)null;
            SmithRamsSnapshot? blue = Coming(state.BlueRam), red = Coming(state.RedRam);
            if (!state.IsHere && blue == null && red == null) return null;
            var pending = state.Return is SmithReturn back ? new SmithReturnSnapshot(back.HeroId, back.Place, ToVec2(back.Direction), back.LeaveTick) : (SmithReturnSnapshot?)null;
            return new SmithSnapshot(state.IsHere, state.BrokenSeals, state.Aim is Direction aim ? ToVec2(aim) : (Vec2?)null, pending,
                state.Claims.Select(c => new SmithClaimSnapshot(c.HeroId, c.StartTick, c.Ping)).ToArray(), blue, red);
        }

        internal static Vec2 ToVec2(Direction direction) => new Vec2(direction.X, direction.Y);

        internal static bool IsLane(SmithLane lane) => lane == SmithLane.Upper || lane == SmithLane.Lower;

        internal MessageRefusal Check(int tick)
        {
            if (BrokenSeals < 0 || BrokenSeals > SmithState.Seals) return MessageRefusal.OutOfRange;
            if (Claims.Count > WorldState.SeatCount) return MessageRefusal.BadCount;
            if (Aim is Vec2 aim && !WireLimits.IsDirection(aim)) return MessageRefusal.OutOfRange;
            if (Return is SmithReturnSnapshot back && !(EntityIds.IsHero(back.HeroId) && Crossroads.Contains(back.Place) && WireLimits.IsDirection(back.Direction) && back.LeaveTick >= tick))
                return MessageRefusal.OutOfRange;
            for (int i = 0; i < Claims.Count; i++)
            {
                if (!EntityIds.IsHero(Claims[i].HeroId) || Claims[i].StartTick < 0 || Claims[i].StartTick > tick) return MessageRefusal.OutOfRange;
                if (Claims[i].Ping is SmithLane ping && !IsLane(ping)) return MessageRefusal.UnknownEnum;
                for (int j = 0; j < i; j++)
                    if (Claims[j].HeroId == Claims[i].HeroId || Claims[j].StartTick > Claims[i].StartTick) return MessageRefusal.BadOrder;
            }
            var refusal = Check(BlueRams, tick);
            if (refusal == MessageRefusal.None) refusal = Check(RedRams, tick);
            if (refusal != MessageRefusal.None) return refusal;
            bool isAwayWithMore = !IsHere && (BrokenSeals > 0 || Aim.HasValue || Return.HasValue);
            return isAwayWithMore || !IsKneeling && Claims.Count > 0 || IsKneeling && Aim.HasValue ? MessageRefusal.Contradiction : MessageRefusal.None;
        }

        private static MessageRefusal Check(SmithRamsSnapshot? rams, int tick)
        {
            if (!(rams is SmithRamsSnapshot r)) return MessageRefusal.None;
            if (!IsLane(r.Lane)) return MessageRefusal.UnknownEnum;
            return r.WaveTick < tick || r.Count < 1 || r.Count > byte.MaxValue ? MessageRefusal.OutOfRange : MessageRefusal.None;
        }

        internal void Write(ref WireWriter writer)
        {
            writer.WriteBool(IsHere);
            writer.WriteU8((byte)BrokenSeals);
            writer.WriteBool(Aim.HasValue);
            if (Aim is Vec2 aim) OwnSnapshot.Write(ref writer, aim);
            writer.WriteBool(Return.HasValue);
            if (Return is SmithReturnSnapshot back)
            {
                writer.WriteU8((byte)back.HeroId);
                OwnSnapshot.Write(ref writer, back.Place);
                OwnSnapshot.Write(ref writer, back.Direction);
                writer.WriteI32(back.LeaveTick);
            }
            writer.WriteU8((byte)Claims.Count);
            foreach (var claim in Claims)
            {
                writer.WriteU8((byte)claim.HeroId);
                writer.WriteI32(claim.StartTick);
                writer.WriteU8((byte)(claim.Ping ?? 0));
            }
            foreach (var rams in new[] { BlueRams, RedRams })
            {
                writer.WriteU8((byte)(rams?.Lane ?? 0));
                if (!(rams is SmithRamsSnapshot r)) continue;
                writer.WriteI32(r.WaveTick);
                writer.WriteU8((byte)r.Count);
            }
        }

        internal MessageRefusal Read(ref WireReader reader)
        {
            byte isHere = reader.ReadU8();
            int seals = reader.ReadU8();
            byte hasAim = reader.ReadU8();
            var aim = hasAim == 1 ? OwnSnapshot.ReadVec2(ref reader) : (Vec2?)null;
            byte hasReturn = reader.ReadU8();
            // Not ReadBool: that would call a bad flag a bad length.
            if (isHere > 1 || hasAim > 1 || hasReturn > 1) return MessageRefusal.UnknownEnum;
            SmithReturnSnapshot? back = null;
            if (hasReturn == 1) back = new SmithReturnSnapshot(reader.ReadU8(), OwnSnapshot.ReadVec2(ref reader), OwnSnapshot.ReadVec2(ref reader), reader.ReadI32());
            int count = reader.ReadU8();
            if (count > WorldState.SeatCount) return MessageRefusal.BadCount;
            _claims.Clear();
            for (int i = 0; i < count; i++)
            {
                int hero = reader.ReadU8(), start = reader.ReadI32();
                byte ping = reader.ReadU8();
                _claims.Add(new SmithClaimSnapshot(hero, start, ping == 0 ? (SmithLane?)null : (SmithLane)ping));
            }
            (IsHere, BrokenSeals, Aim, Return) = (isHere == 1, seals, aim, back);
            BlueRams = ReadRams(ref reader);
            RedRams = ReadRams(ref reader);
            return MessageRefusal.None;
        }

        private static SmithRamsSnapshot? ReadRams(ref WireReader reader)
        {
            byte lane = reader.ReadU8();
            return lane == 0 ? (SmithRamsSnapshot?)null : new SmithRamsSnapshot((SmithLane)lane, reader.ReadI32(), reader.ReadU8());
        }
    }

    /// <summary>A block that has not been answered yet: the bright line on the ground.</summary>
    public readonly struct SmithReturnSnapshot
    {
        public SmithReturnSnapshot(int heroId, Vec2 place, Vec2 direction, int leaveTick)
        {
            HeroId = heroId;
            Place = place;
            Direction = direction;
            LeaveTick = leaveTick;
        }

        /// <summary>Who blocked. It hits that hero's enemies.</summary>
        public int HeroId { get; }

        /// <summary>From here, also when the hero has moved on. As long and as wide as <see cref="SmithWaves.Return"/>.</summary>
        public Vec2 Place { get; }

        /// <summary>As <see cref="HeroSnapshot.Facing"/>.</summary>
        public Vec2 Direction { get; }

        public int LeaveTick { get; }
    }

    /// <summary>One hero who is claiming.</summary>
    public readonly struct SmithClaimSnapshot
    {
        public SmithClaimSnapshot(int heroId, int startTick, SmithLane? ping)
        {
            HeroId = heroId;
            StartTick = startTick;
            Ping = ping;
        }

        public int HeroId { get; }

        public int StartTick { get; }

        /// <summary>When it is done, if nothing breaks it.</summary>
        public int EndTick => StartTick + SmithClock.ClaimTicks;

        /// <summary>The lane this hero chose for the rams. Null: the shortest road decides. Both sides see it (SPEC section 10).</summary>
        public SmithLane? Ping { get; }
    }

    /// <summary>Rams on their way to a team.</summary>
    public readonly struct SmithRamsSnapshot
    {
        public SmithRamsSnapshot(SmithLane lane, int waveTick, int count)
        {
            Lane = lane;
            WaveTick = waveTick;
            Count = count;
        }

        public SmithLane Lane { get; }

        /// <summary>They come with the wave of this tick.</summary>
        public int WaveTick { get; }

        public int Count { get; }
    }
}
