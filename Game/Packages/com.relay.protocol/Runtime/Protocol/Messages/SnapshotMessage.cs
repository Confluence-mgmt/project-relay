using System;
using System.Collections.Generic;
using System.Linq;
using Relay.Sim;

namespace Relay.Protocol
{
    /// <summary>
    /// The state of the match as the server has it, for one client. In Phase 1 it is always complete:
    /// all six heroes, also the dead ones. Leaving out what did not change, what a player may not see, and cooldowns
    /// comes in Phase 2 with a new protocol version.
    /// </summary>
    public sealed class SnapshotMessage : Message
    {
        public SnapshotMessage(int tick, int lastSequence, IReadOnlyList<HeroSnapshot> heroes)
        {
            Tick = tick;
            LastSequence = lastSequence;
            Heroes = heroes.ToArray();
        }

        public override MessageType Type => MessageType.Snapshot;

        /// <summary>As <see cref="WorldState.Tick"/> between steps: the next tick to work out. A higher one is newer.</summary>
        public int Tick { get; }

        /// <summary>The highest command sequence of the receiving client that was processed. 0 before the first.</summary>
        public int LastSequence { get; }

        /// <summary>In order of entity id, so the hero of seat s is Heroes[s].</summary>
        public IReadOnlyList<HeroSnapshot> Heroes { get; }

        /// <summary>What to send to the client in this seat. Call it between steps.</summary>
        public static SnapshotMessage From(WorldState world, int seat) =>
            new SnapshotMessage(world.Tick, world.Seats[seat].LastSequence, Array.ConvertAll(world.Heroes, HeroSnapshot.From));

        internal override MessageRefusal Check()
        {
            if (Tick < 0 || LastSequence < 0) return MessageRefusal.OutOfRange;
            if (Heroes.Count != WorldState.SeatCount) return MessageRefusal.BadCount;
            for (int i = 0; i < Heroes.Count; i++)
            {
                if (Heroes[i].EntityId != i + 1) return MessageRefusal.BadOrder;
                var refusal = Heroes[i].Check(Tick);
                if (refusal != MessageRefusal.None) return refusal;
            }
            return MessageRefusal.None;
        }

        internal override void Write(ref WireWriter writer)
        {
            writer.WriteI32(Tick);
            writer.WriteI32(LastSequence);
            writer.WriteU8((byte)Heroes.Count);
            foreach (var hero in Heroes) hero.Write(ref writer);
        }

        internal static MessageRefusal Read(ref WireReader reader, out Message? message)
        {
            message = null;
            int tick = reader.ReadI32();
            int lastSequence = reader.ReadI32();
            int count = reader.ReadU8();
            if (count > WorldState.SeatCount) return MessageRefusal.BadCount;
            var heroes = new HeroSnapshot[count];
            for (int i = 0; i < count; i++)
            {
                var refusal = HeroSnapshot.Read(ref reader, out heroes[i]);
                if (refusal != MessageRefusal.None) return refusal;
            }
            message = new SnapshotMessage(tick, lastSequence, heroes);
            return MessageRefusal.None;
        }
    }

    /// <summary>One hero, as much as a client needs to draw it.</summary>
    public readonly struct HeroSnapshot
    {
        public HeroSnapshot(int entityId, Team team, Vec2 position, Direction facing, int hp, int maxHp, WindupSnapshot? windup)
            : this(entityId, team, position, new Vec2(facing.X, facing.Y), hp, maxHp, windup) { }

        private HeroSnapshot(int entityId, Team team, Vec2 position, Vec2 facing, int hp, int maxHp, WindupSnapshot? windup)
        {
            EntityId = entityId;
            Team = team;
            Position = position;
            Facing = facing;
            Hp = hp;
            MaxHp = maxHp;
            Windup = windup;
        }

        public int EntityId { get; }

        public Team Team { get; }

        /// <summary>Center, in whole millimetres.</summary>
        public Vec2 Position { get; }

        /// <summary>
        /// The X and Y of the hero's <see cref="Direction"/>: a vector as long as <see cref="Direction.Scale"/>, not a place.
        /// It is not a Direction, because making one again could round it differently.
        /// </summary>
        public Vec2 Facing { get; }

        /// <summary>0 means dead.</summary>
        public int Hp { get; }

        public int MaxHp { get; }

        /// <summary>The basic attack that is winding up, null when there is none.</summary>
        public WindupSnapshot? Windup { get; }

        internal static HeroSnapshot From(HeroState hero)
        {
            WindupSnapshot? windup = null;
            if (hero.Windup is AttackWindup w)
                windup = new WindupSnapshot(w.CastId, w.TargetId, w.StartTick, w.StartTick + hero.Def.Basic.WindupTicks);
            return new HeroSnapshot(hero.EntityId, hero.Team, hero.Position, hero.Facing, hero.Hp, hero.Def.MaxHp, windup);
        }

        /// <summary>The entity id is checked by the snapshot, which knows the order.</summary>
        internal MessageRefusal Check(int tick)
        {
            if (Team != Team.Blue && Team != Team.Red) return MessageRefusal.UnknownEnum;
            if (!Crossroads.Contains(Position) || !IsDirection(Facing) || MaxHp < 1 || Hp < 0 || Hp > MaxHp) return MessageRefusal.OutOfRange;
            return Windup.HasValue ? Windup.Value.Check(tick) : MessageRefusal.None;
        }

        private static bool IsDirection(Vec2 facing)
        {
            // The axes first: squaring two extreme ones would overflow.
            if (!WireLimits.IsWithin(facing.X, Direction.Scale) || !WireLimits.IsWithin(facing.Y, Direction.Scale)) return false;
            // Each axis of a Direction is rounded by at most half, so its length is off by less than one.
            const long shortest = Direction.Scale - 1, longest = Direction.Scale + 1;
            return facing.LengthSquared >= shortest * shortest && facing.LengthSquared <= longest * longest;
        }

        internal void Write(ref WireWriter writer)
        {
            writer.WriteI32(EntityId);
            writer.WriteU8((byte)Team);
            writer.WriteI32(Position.X);
            writer.WriteI32(Position.Y);
            writer.WriteI32(Facing.X);
            writer.WriteI32(Facing.Y);
            writer.WriteI32(Hp);
            writer.WriteI32(MaxHp);
            writer.WriteBool(Windup.HasValue);
            if (Windup.HasValue) Windup.Value.Write(ref writer);
        }

        internal static MessageRefusal Read(ref WireReader reader, out HeroSnapshot hero)
        {
            int entityId = reader.ReadI32();
            var team = (Team)reader.ReadU8();
            int x = reader.ReadI32(), y = reader.ReadI32();
            int facingX = reader.ReadI32(), facingY = reader.ReadI32();
            int hp = reader.ReadI32();
            int maxHp = reader.ReadI32();
            // Not ReadBool: that would call a bad flag a bad length.
            byte hasWindup = reader.ReadU8();
            var windup = hasWindup == 1 ? WindupSnapshot.Read(ref reader) : (WindupSnapshot?)null;
            hero = new HeroSnapshot(entityId, team, new Vec2(x, y), new Vec2(facingX, facingY), hp, maxHp, windup);
            return hasWindup > 1 ? MessageRefusal.UnknownEnum : MessageRefusal.None;
        }
    }

    /// <summary>A basic attack that has started and has not been released yet.</summary>
    public readonly struct WindupSnapshot
    {
        public WindupSnapshot(int castId, int targetId, int startTick, int releaseTick)
        {
            CastId = castId;
            TargetId = targetId;
            StartTick = startTick;
            ReleaseTick = releaseTick;
        }

        /// <summary>The same as in the combat events of this attack.</summary>
        public int CastId { get; }

        public int TargetId { get; }

        public int StartTick { get; }

        /// <summary>The server tick on which it will release. SPEC section 21: show a hostile windup by this.</summary>
        public int ReleaseTick { get; }

        internal MessageRefusal Check(int tick) =>
            CastId >= 1 && WireLimits.IsEntity(TargetId) && StartTick >= 0 && StartTick <= tick && ReleaseTick >= StartTick
                ? MessageRefusal.None
                : MessageRefusal.OutOfRange;

        internal void Write(ref WireWriter writer)
        {
            writer.WriteI32(CastId);
            writer.WriteI32(TargetId);
            writer.WriteI32(StartTick);
            writer.WriteI32(ReleaseTick);
        }

        internal static WindupSnapshot Read(ref WireReader reader)
        {
            int castId = reader.ReadI32();
            int targetId = reader.ReadI32();
            int startTick = reader.ReadI32();
            int releaseTick = reader.ReadI32();
            return new WindupSnapshot(castId, targetId, startTick, releaseTick);
        }
    }
}
