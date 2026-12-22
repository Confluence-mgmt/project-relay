using System;
using System.Collections.Generic;
using System.Linq;
using Relay.Sim;

namespace Relay.Protocol
{
    /// <summary>
    /// The match as one player may know it: his own team, the enemies his team sees, and what is his alone. An enemy he does not
    /// see is not in it at all. Whoever makes one decides who is seen, there is no way to ask for everybody.
    /// <para>It is either full, or says only what is different from a full one that the client has acknowledged. A delta must go
    /// through <see cref="ApplyTo"/> before anything else reads it.</para>
    /// </summary>
    public sealed class SnapshotMessage : Message
    {
        /// <summary>A full one.</summary>
        public SnapshotMessage(int tick, int lastSequence, IReadOnlyList<HeroSnapshot> heroes, OwnSnapshot own)
            : this(tick, tick, lastSequence, heroes, Array.Empty<int>(), own) { }

        private SnapshotMessage(int tick, int baseTick, int lastSequence, IReadOnlyList<HeroSnapshot> heroes, IReadOnlyList<int> gone, OwnSnapshot? own)
        {
            Tick = tick;
            BaseTick = baseTick;
            LastSequence = lastSequence;
            Heroes = heroes.ToArray();
            Gone = gone.ToArray();
            Own = own;
        }

        public override MessageType Type => MessageType.Snapshot;

        /// <summary>As <see cref="WorldState.Tick"/> between steps: the next tick to work out. A higher one is newer.</summary>
        public int Tick { get; }

        /// <summary>The tick of the full snapshot that this one builds on. A full one names its own tick.</summary>
        public int BaseTick { get; }

        public bool IsFull => BaseTick == Tick;

        /// <summary>The highest command sequence of the receiving client that was processed. 0 before the first.</summary>
        public int LastSequence { get; }

        /// <summary>
        /// In order of entity id. All that the player sees, the dead included, or in a delta those that are new or different.
        /// Not one per seat: use <see cref="Find"/>.
        /// </summary>
        public IReadOnlyList<HeroSnapshot> Heroes { get; }

        /// <summary>Only in a delta: who was in the full snapshot and is not seen any more, in order of entity id.</summary>
        public IReadOnlyList<int> Gone { get; }

        /// <summary>The player's own things. Null only in a delta, when they are as before.</summary>
        public OwnSnapshot? Own { get; }

        /// <summary>The hero with this entity id. Null when it is not seen now.</summary>
        public HeroSnapshot? Find(int entityId)
        {
            foreach (var hero in Heroes)
                if (hero.EntityId == entityId) return hero;
            return null;
        }

        /// <summary>The same state as this full snapshot, said as what is different from an older full one.</summary>
        public SnapshotMessage DeltaFrom(SnapshotMessage baseline)
        {
            if (!IsFull || !baseline.IsFull || baseline.Tick >= Tick) throw new ArgumentException("A delta is made of two full snapshots, the older one as the base.", nameof(baseline));
            var changed = Heroes.Where(h => !(baseline.Find(h.EntityId) is HeroSnapshot old && old.IsSame(h)));
            var gone = baseline.Heroes.Where(h => Find(h.EntityId) == null).Select(h => h.EntityId);
            return new SnapshotMessage(Tick, baseline.Tick, LastSequence, changed.ToArray(), gone.ToArray(), Own!.IsSame(baseline.Own!) ? null : Own);
        }

        /// <summary>The full snapshot that this delta stands for.</summary>
        /// <param name="baseline">The full one of tick <see cref="BaseTick"/>.</param>
        public SnapshotMessage ApplyTo(SnapshotMessage baseline)
        {
            if (IsFull || !baseline.IsFull || baseline.Tick != BaseTick) throw new ArgumentException("This is not what the delta builds on.", nameof(baseline));
            var heroes = baseline.Heroes.Where(h => Find(h.EntityId) == null && !Gone.Contains(h.EntityId)).Concat(Heroes).OrderBy(h => h.EntityId);
            return new SnapshotMessage(Tick, LastSequence, heroes.ToArray(), Own ?? baseline.Own!);
        }

        internal override MessageRefusal Check()
        {
            if (Tick < 0 || BaseTick < 0 || BaseTick > Tick || LastSequence < 0) return MessageRefusal.OutOfRange;
            if (Heroes.Count > WorldState.SeatCount || Gone.Count > WorldState.SeatCount) return MessageRefusal.BadCount;
            for (int i = 0; i < Heroes.Count; i++)
            {
                if (!WireLimits.IsEntity(Heroes[i].EntityId) || (i > 0 && Heroes[i].EntityId <= Heroes[i - 1].EntityId)) return MessageRefusal.BadOrder;
                var refusal = Heroes[i].Check(Tick);
                if (refusal != MessageRefusal.None) return refusal;
            }
            for (int i = 0; i < Gone.Count; i++)
            {
                if (!WireLimits.IsEntity(Gone[i]) || (i > 0 && Gone[i] <= Gone[i - 1])) return MessageRefusal.BadOrder;
                if (Find(Gone[i]) != null) return MessageRefusal.Contradiction;
            }
            // Nobody is ever without his own hero.
            if (IsFull && (Heroes.Count == 0 || Gone.Count > 0 || Own == null)) return MessageRefusal.Contradiction;
            return Own?.Check(Tick) ?? MessageRefusal.None;
        }

        internal override void Write(ref WireWriter writer)
        {
            writer.WriteI32(Tick);
            writer.WriteI32(BaseTick);
            writer.WriteI32(LastSequence);
            writer.WriteU8((byte)Heroes.Count);
            foreach (var hero in Heroes) hero.Write(ref writer);
            writer.WriteU8((byte)Gone.Count);
            foreach (int id in Gone) writer.WriteI32(id);
            writer.WriteBool(Own != null);
            Own?.Write(ref writer);
        }

        internal static MessageRefusal Read(ref WireReader reader, out Message? message)
        {
            message = null;
            int tick = reader.ReadI32();
            int baseTick = reader.ReadI32();
            int lastSequence = reader.ReadI32();
            int count = reader.ReadU8();
            if (count > WorldState.SeatCount) return MessageRefusal.BadCount;
            var heroes = new HeroSnapshot[count];
            for (int i = 0; i < count; i++)
            {
                var refusal = HeroSnapshot.Read(ref reader, out heroes[i]);
                if (refusal != MessageRefusal.None) return refusal;
            }
            count = reader.ReadU8();
            if (count > WorldState.SeatCount) return MessageRefusal.BadCount;
            var gone = new int[count];
            for (int i = 0; i < count; i++) gone[i] = reader.ReadI32();
            byte hasOwn = reader.ReadU8();
            if (hasOwn > 1) return MessageRefusal.UnknownEnum;
            OwnSnapshot? own = null;
            if (hasOwn == 1)
            {
                var refusal = OwnSnapshot.Read(ref reader, out own);
                if (refusal != MessageRefusal.None) return refusal;
            }
            message = new SnapshotMessage(tick, baseTick, lastSequence, heroes, gone, own);
            return MessageRefusal.None;
        }
    }

    /// <summary>One hero, as much as everyone who sees it may know.</summary>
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

        /// <param name="hero">Someone the receiver sees.</param>
        /// <param name="castId">What the receiver knows the windup by. Not used when there is none.</param>
        /// <param name="targetId">Of the windup. <see cref="EntityIds.None"/> when the receiver does not see that one.</param>
        public static HeroSnapshot From(HeroState hero, int castId, int targetId)
        {
            WindupSnapshot? windup = null;
            if (hero.Windup is AttackWindup w)
                windup = new WindupSnapshot(castId, targetId, w.StartTick, w.StartTick + hero.Def.Basic.WindupTicks);
            return new HeroSnapshot(hero.EntityId, hero.Team, hero.Position, hero.Facing, hero.Hp, hero.Def.MaxHp, windup);
        }

        /// <summary>The entity id is checked by the snapshot, which knows the order.</summary>
        internal MessageRefusal Check(int tick)
        {
            if (Team != Team.Blue && Team != Team.Red) return MessageRefusal.UnknownEnum;
            if (!Crossroads.Contains(Position) || !WireLimits.IsDirection(Facing) || MaxHp < 1 || Hp < 0 || Hp > MaxHp) return MessageRefusal.OutOfRange;
            return Windup.HasValue ? Windup.Value.Check(tick) : MessageRefusal.None;
        }

        /// <summary>Compares the bytes, so that no field can be forgotten.</summary>
        internal bool IsSame(HeroSnapshot other)
        {
            var mine = new WireWriter(stackalloc byte[64]);
            var theirs = new WireWriter(stackalloc byte[64]);
            Write(ref mine);
            other.Write(ref theirs);
            return !mine.Failed && !theirs.Failed && mine.Written.SequenceEqual(theirs.Written);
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

        /// <summary><see cref="EntityIds.None"/> when the player does not see the target.</summary>
        public int TargetId { get; }

        public int StartTick { get; }

        /// <summary>The server tick on which it will release. SPEC section 21: show a hostile windup by this.</summary>
        public int ReleaseTick { get; }

        internal MessageRefusal Check(int tick) =>
            CastId >= 1 && WireLimits.IsEntityOrNone(TargetId) && StartTick >= 0 && StartTick <= tick && ReleaseTick >= StartTick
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
