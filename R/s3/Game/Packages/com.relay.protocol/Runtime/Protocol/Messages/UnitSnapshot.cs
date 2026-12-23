using System;
using Relay.Sim;

namespace Relay.Protocol
{
    /// <summary>
    /// One minion, gate, core or camp, as much as everyone who sees it may know. Places are rounded to 2 cm and facings to about one degree.
    /// HP is exact, because the last hit counts. What never changes, such as its radius, is in <see cref="LaneNumbers"/> and <see cref="CampNumbers"/>.
    /// </summary>
    public readonly struct UnitSnapshot
    {
        /// <summary>Places are whole multiples of this.</summary>
        public const int PlaceStepMm = 20;

        private const int PlaceBitsX = 13, PlaceBitsY = 12, FacingBits = 8, FacingSteps = 1 << FacingBits, MinionHpBits = 10, HpBits = 13;
        private const int LandBits = 6, NearBits = 7, ModeBits = 3, NearestOffset = -(1 << (NearBits - 1)), IdBits = 16;

        private readonly byte _facing;

        /// <param name="id">What the receiver knows it by. See <see cref="Id"/>.</param>
        /// <param name="team">Null for a camp.</param>
        /// <param name="camp">Which camp, null for everyone else.</param>
        public UnitSnapshot(int id, UnitKind kind, Team? team, Vec2 position, Direction facing, int hp, UnitAttack? attack = null, CampKind? camp = null, CampMode mode = CampMode.Away)
            : this(id, kind, team, camp, Rounded(position), StepOf(facing), hp, attack, mode) { }

        private UnitSnapshot(int id, UnitKind kind, Team? team, CampKind? camp, Vec2 position, byte facing, int hp, UnitAttack? attack, CampMode mode)
        {
            Id = id;
            Kind = kind;
            Team = team;
            Camp = camp;
            Position = position;
            _facing = facing;
            Hp = hp;
            Attack = attack;
            Mode = mode;
        }

        /// <summary>
        /// Structures and camps have their entity id. Minions are counted anew for each team, in the order it first saw them, so that the
        /// number of one says nothing about others. A client uses it like any other id, also as the target of an attack.
        /// </summary>
        public int Id { get; }

        public UnitKind Kind { get; }

        /// <summary>Null for a camp.</summary>
        public Team? Team { get; }

        /// <summary>Which of the three camps it is. Null for everyone else.</summary>
        public CampKind? Camp { get; }

        /// <summary>Center, in millimetres.</summary>
        public Vec2 Position { get; }

        public Direction Facing => Direction.From(VectorOf(_facing));

        /// <summary>0 means dead. It stays in the snapshots for a moment, so that its death can be shown. A fallen gate stays for good.</summary>
        public int Hp { get; }

        public int MaxHp => Kind == UnitKind.Camp ? CampNumbers.Of(Camp!.Value).MaxHp : LaneNumbers.Of(Kind).MaxHp;

        /// <summary>The attack that is winding up, or what a camp is about to do. Null when there is none.</summary>
        public UnitAttack? Attack { get; }

        /// <summary>What a camp is doing. <see cref="CampMode.Returning"/> cannot be hurt, and <see cref="CampMode.Kneeling"/> takes double damage. Away for a dead one, and for everyone who is no camp.</summary>
        public CampMode Mode { get; }

        /// <summary>The same one after its death.</summary>
        public UnitSnapshot Fallen(Vec2 place) => new UnitSnapshot(Id, Kind, Team, Camp, Rounded(place), _facing, 0, null, CampMode.Away);

        private static Vec2 Rounded(Vec2 place) => new Vec2(Rounded(place.X), Rounded(place.Y));

        private static int Rounded(int mm) => (Math.Abs(mm) + PlaceStepMm / 2) / PlaceStepMm * PlaceStepMm * Math.Sign(mm);

        // Steps along the edge of a square that stands on its corner. That needs no angles, so every machine gets the same.
        private static byte StepOf(Direction facing)
        {
            const int quarter = FacingSteps / 4;
            long x = Math.Abs((long)facing.X), y = Math.Abs((long)facing.Y), sum = x + y;
            if (sum == 0) return 0;
            bool isEast = facing.X > 0 || facing.X == 0 && facing.Y < 0, isNorth = facing.Y > 0 || facing.Y == 0 && facing.X > 0;
            long along = isEast == isNorth ? y : x;
            int step = (int)((along * quarter * 2 + sum) / (sum * 2));
            int start = isNorth ? (isEast ? 0 : 1) : (isEast ? 3 : 2);
            return (byte)((start * quarter + step) % FacingSteps);
        }

        private static Vec2 VectorOf(byte step)
        {
            const int quarter = FacingSteps / 4;
            int along = step % quarter, left = quarter - along;
            return (step / quarter) switch
            {
                0 => new Vec2(left, along),
                1 => new Vec2(-along, left),
                2 => new Vec2(-left, -along),
                _ => new Vec2(along, -left),
            };
        }

        /// <summary>The id is checked by the snapshot, which knows the order.</summary>
        internal MessageRefusal Check(int tick)
        {
            bool isMinion = EntityIds.IsMinion(Id), isStructure = EntityIds.IsStructure(Id);
            if (isMinion != LaneNumbers.IsMinion(Kind) || isStructure != LaneNumbers.IsStructure(Kind)) return MessageRefusal.Contradiction;
            bool isCamp = !isMinion && !isStructure;
            if (isCamp != (Kind == UnitKind.Camp) || isCamp != Camp.HasValue || isCamp == Team.HasValue || !isCamp && Mode != CampMode.Away) return MessageRefusal.Contradiction;
            if (Team.HasValue && Team != Sim.Team.Blue && Team != Sim.Team.Red) return MessageRefusal.UnknownEnum;
            if (Camp < CampKind.Fang || Camp > CampKind.Ember || Mode < CampMode.Away || Mode > CampMode.Kneeling) return MessageRefusal.UnknownEnum;
            if (!Crossroads.Contains(Position) || Hp < 0 || Hp > MaxHp) return MessageRefusal.OutOfRange;
            return Attack?.Check(tick) ?? MessageRefusal.None;
        }

        /// <summary>What has to be said about this one to someone who has the old one.</summary>
        internal UnitParts PartsUnlike(in UnitSnapshot old)
        {
            var parts = UnitParts.None;
            if (Position != old.Position) parts |= UnitParts.Place;
            if (_facing != old._facing) parts |= UnitParts.Facing;
            if (Hp != old.Hp) parts |= UnitParts.Hp;
            if (Attack?.TargetId != old.Attack?.TargetId || Attack?.LandTick != old.Attack?.LandTick) parts |= UnitParts.Attack;
            if (Mode != old.Mode) parts |= UnitParts.Mode;
            return parts;
        }

        /// <summary>The old one with these parts of this one.</summary>
        internal UnitSnapshot Over(in UnitSnapshot old, UnitParts parts) => new UnitSnapshot(Id, old.Kind, old.Team, old.Camp,
            (parts & UnitParts.Place) != 0 ? Position : old.Position,
            (parts & UnitParts.Facing) != 0 ? _facing : old._facing,
            (parts & UnitParts.Hp) != 0 ? Hp : old.Hp,
            (parts & UnitParts.Attack) != 0 ? Attack : old.Attack,
            (parts & UnitParts.Mode) != 0 ? Mode : old.Mode);

        internal void WriteKind(ref BitWriter bits, ref WireWriter writer)
        {
            if (Kind == UnitKind.Camp) bits.Write(ref writer, (int)Camp!.Value, 2);
            else
            {
                bits.Write(ref writer, Team == Sim.Team.Red);
                if (LaneNumbers.IsMinion(Kind)) bits.Write(ref writer, Kind - UnitKind.MeleeMinion, 2);
                else bits.Write(ref writer, Kind == UnitKind.Core);
            }
        }

        internal void WriteParts(ref BitWriter bits, ref WireWriter writer, UnitParts parts)
        {
            if ((parts & UnitParts.Place) != 0)
            {
                bits.Write(ref writer, (Position.X + Crossroads.HalfWidthMm) / PlaceStepMm, PlaceBitsX);
                bits.Write(ref writer, (Position.Y + Crossroads.HalfHeightMm) / PlaceStepMm, PlaceBitsY);
            }
            if ((parts & UnitParts.Facing) != 0) bits.Write(ref writer, _facing, FacingBits);
            if ((parts & UnitParts.Hp) != 0) bits.Write(ref writer, Hp, EntityIds.IsMinion(Id) ? MinionHpBits : HpBits);
            if ((parts & UnitParts.Attack) != 0) WriteAttack(ref bits, ref writer);
            if ((parts & UnitParts.Mode) != 0) bits.Write(ref writer, (int)Mode, ModeBits);
        }

        private void WriteAttack(ref BitWriter bits, ref WireWriter writer)
        {
            bits.Write(ref writer, Attack.HasValue);
            if (!(Attack is UnitAttack attack)) return;
            bits.Write(ref writer, attack.LandTick % (1 << LandBits), LandBits);
            bits.Write(ref writer, attack.TargetId != EntityIds.None);
            if (attack.TargetId == EntityIds.None) return;
            // Those who fight each other mostly came at about the same time, so their numbers are near each other.
            int offset = attack.TargetId - Id;
            bool isNear = IsNear(offset);
            bits.Write(ref writer, isNear);
            if (isNear) bits.Write(ref writer, offset - NearestOffset, NearBits);
            else bits.Write(ref writer, attack.TargetId, IdBits);
        }

        private static bool IsNear(int offset) => offset >= NearestOffset && offset < -NearestOffset;

        /// <param name="id">Read before.</param>
        /// <param name="isNew">Then its kind comes first. Otherwise only the parts that changed mean something.</param>
        internal static UnitSnapshot Read(ref BitReader bits, ref WireReader reader, int id, int tick, bool isNew, UnitParts parts)
        {
            UnitKind kind = default;
            Team? team = null;
            CampKind? camp = null;
            if (isNew)
            {
                if (EntityIds.IsMinion(id))
                {
                    team = bits.Read(ref reader) ? Sim.Team.Red : Sim.Team.Blue;
                    kind = UnitKind.MeleeMinion + bits.Read(ref reader, 2);
                }
                else if (EntityIds.IsStructure(id))
                {
                    team = bits.Read(ref reader) ? Sim.Team.Red : Sim.Team.Blue;
                    kind = bits.Read(ref reader) ? UnitKind.Core : UnitKind.Gate;
                }
                else
                {
                    kind = UnitKind.Camp;
                    camp = (CampKind)bits.Read(ref reader, 2);
                }
            }
            Vec2 place = default;
            if ((parts & UnitParts.Place) != 0)
            {
                int x = bits.Read(ref reader, PlaceBitsX), y = bits.Read(ref reader, PlaceBitsY);
                place = new Vec2(x * PlaceStepMm - Crossroads.HalfWidthMm, y * PlaceStepMm - Crossroads.HalfHeightMm);
            }
            byte facing = (parts & UnitParts.Facing) != 0 ? (byte)bits.Read(ref reader, FacingBits) : (byte)0;
            int hp = (parts & UnitParts.Hp) != 0 ? bits.Read(ref reader, EntityIds.IsMinion(id) ? MinionHpBits : HpBits) : 0;
            var attack = (parts & UnitParts.Attack) != 0 ? ReadAttack(ref bits, ref reader, id, tick) : null;
            var mode = (parts & UnitParts.Mode) != 0 ? (CampMode)bits.Read(ref reader, ModeBits) : CampMode.Away;
            return new UnitSnapshot(id, kind, team, camp, place, facing, hp, attack, mode);
        }

        private static UnitAttack? ReadAttack(ref BitReader bits, ref WireReader reader, int id, int tick)
        {
            if (!bits.Read(ref reader)) return null;
            // The next tick that ends in these bits. It is never far.
            const int span = 1 << LandBits;
            int low = bits.Read(ref reader, LandBits);
            long land = (long)tick + ((low - tick % span) + span) % span;
            int target = EntityIds.None;
            if (bits.Read(ref reader))
            {
                bool isNear = bits.Read(ref reader);
                target = isNear ? id + NearestOffset + bits.Read(ref reader, NearBits) : bits.Read(ref reader, IdBits);
                // There is one way to say each number. What says it in another way is refused.
                if (target == EntityIds.None || isNear != IsNear(target - id)) target = -1;
            }
            return new UnitAttack(target, (int)Math.Min(land, int.MaxValue));
        }

        /// <summary>The parts of a changed unit that arrived, or could be sent. The others are zero, and the kind is not known.</summary>
        internal MessageRefusal CheckParts(int tick, UnitParts parts)
        {
            if ((parts & UnitParts.Mode) != 0 && !EntityIds.IsCamp(Id)) return MessageRefusal.Contradiction;
            if ((parts & UnitParts.Place) != 0 && !Crossroads.Contains(Position)) return MessageRefusal.OutOfRange;
            return Attack?.Check(tick) ?? MessageRefusal.None;
        }
    }

    /// <summary>An attack that has started and has not landed yet.</summary>
    public readonly struct UnitAttack
    {
        /// <summary>More ticks than this ahead cannot be said.</summary>
        public const int MaxTicksAhead = 63;

        public UnitAttack(int targetId, int landTick)
        {
            TargetId = targetId;
            LandTick = landTick;
        }

        /// <summary><see cref="EntityIds.None"/> for a slam, which is for a place, and when the player does not see the target.</summary>
        public int TargetId { get; }

        /// <summary>The server tick on which it lands, or its shot leaves.</summary>
        public int LandTick { get; }

        internal MessageRefusal Check(int tick) =>
            WireLimits.IsEntityOrNone(TargetId) && LandTick >= tick && LandTick - tick <= MaxTicksAhead ? MessageRefusal.None : MessageRefusal.OutOfRange;
    }

    /// <summary>What can change about a unit, one bit on the wire each.</summary>
    [Flags]
    internal enum UnitParts
    {
        None = 0,
        Place = 1,
        Facing = 2,
        Hp = 4,
        Attack = 8,

        /// <summary>Only camps have one.</summary>
        Mode = 16,
    }
}
