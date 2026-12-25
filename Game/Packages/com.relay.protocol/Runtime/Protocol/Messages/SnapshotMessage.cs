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
        /// <summary>One for each hero: each has a cooldown far longer than it stands.</summary>
        public const int MaxRamparts = WorldState.SeatCount;

        /// <summary>Three for each hero: his cooldowns are longer than anything lies there.</summary>
        public const int MaxAreas = 3 * WorldState.SeatCount;

        /// <summary>One for each hero as well.</summary>
        public const int MaxStrips = WorldState.SeatCount;

        private const int SmithBit = 0x80, StripsBit = 0x40, AreasBit = 0x20; // in the same byte as the number of ramparts

        private readonly MatchChange? _change; // only in a delta

        /// <summary>A full one.</summary>
        /// <param name="match">Null in a match with nothing but heroes.</param>
        /// <param name="ramparts">Those that the player sees. Null for none.</param>
        /// <param name="strips">As the ramparts.</param>
        /// <param name="smith">From <see cref="SmithSnapshot.From"/>. Null while there is nothing to say about him.</param>
        /// <param name="areas">What the player sees on the ground. Null for nothing.</param>
        public SnapshotMessage(int tick, int lastSequence, IReadOnlyList<HeroSnapshot> heroes, OwnSnapshot own, MatchSnapshot? match = null,
            IReadOnlyList<RampartSnapshot>? ramparts = null, SmithSnapshot? smith = null, IReadOnlyList<StripSnapshot>? strips = null,
            IReadOnlyList<AreaSnapshot>? areas = null, MysticSnapshot? mystic = null)
            : this(tick, tick, lastSequence, heroes, Array.Empty<int>(), own, match, null, ramparts ?? Array.Empty<RampartSnapshot>(), smith, strips ?? Array.Empty<StripSnapshot>(), areas ?? Array.Empty<AreaSnapshot>(), mystic ?? MysticSnapshot.None) { }

        private SnapshotMessage(int tick, int baseTick, int lastSequence, IReadOnlyList<HeroSnapshot> heroes, IReadOnlyList<int> gone, OwnSnapshot? own,
            MatchSnapshot? match, MatchChange? change, IReadOnlyList<RampartSnapshot> ramparts, SmithSnapshot? smith, IReadOnlyList<StripSnapshot> strips,
            IReadOnlyList<AreaSnapshot> areas, MysticSnapshot mystic)
        {
            Tick = tick;
            BaseTick = baseTick;
            LastSequence = lastSequence;
            Heroes = heroes.ToArray();
            Gone = gone.ToArray();
            Own = own;
            Match = match;
            _change = change;
            Ramparts = ramparts.ToArray();
            Smith = smith;
            Areas = areas.ToArray();
            Strips = strips.ToArray();
            Mystic = mystic;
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

        /// <summary>
        /// Minions, gates, camps, gold and how the match stands. Null in a match with nothing but heroes, and in a delta: what that says
        /// can only be read after <see cref="ApplyTo"/>.
        /// </summary>
        public MatchSnapshot? Match { get; }

        /// <summary>The walls that heroes have raised, and the seams of those that will rise, as far as the player sees them. All of them, in a delta too: mostly there are none.</summary>
        public IReadOnlyList<RampartSnapshot> Ramparts { get; }

        /// <summary>What heroes have drawn on the ground, from the press on, as far as the player sees it. All of it, in a delta too.</summary>
        public IReadOnlyList<AreaSnapshot> Areas { get; }
        /// <summary>Where something will strike the ground in a moment, as far as the player sees it. All of them, in a delta too.</summary>
        public IReadOnlyList<StripSnapshot> Strips { get; }

        /// <summary>
        /// The Smith, the same for everyone. Null while he is away and no rams of his are to come, and in a match without him. In a delta too it is all of
        /// him, not a change: null means the same there.
        /// </summary>
        public SmithSnapshot? Smith { get; }

        /// <summary>The beacons and fields that the player sees. Never null.</summary>
        public MysticSnapshot Mystic { get; }

        /// <summary>One of his own buttons, as whoever wants to press it has to see it: with a beacon of his own that stands, E is ready.</summary>
        /// <param name="kit">Of his hero.</param>
        public AbilityState ButtonOf(HeroDef kit, AbilitySlot slot) =>
            Beacons.ButtonOf(Own!.Abilities[(int)slot], Beacons.HasSecondPress(kit.Ability(slot)) && Mystic.Mine(Tick).HasValue);

        /// <summary>The hero with this entity id. Null when it is not seen now.</summary>
        public HeroSnapshot? Find(int entityId)
        {
            // Asked for many times on a frame, and foreach over an interface makes a new object each time.
            for (int i = 0; i < Heroes.Count; i++)
                if (Heroes[i].EntityId == entityId) return Heroes[i];
            return null;
        }

        /// <summary>Whether this full snapshot shows anyone with this id, hero or not.</summary>
        public bool Shows(int id) => Find(id) != null || Match?.Find(id) != null;

        /// <summary>The same state as this full snapshot, said as what is different from an older full one.</summary>
        public SnapshotMessage DeltaFrom(SnapshotMessage baseline)
        {
            if (!IsFull || !baseline.IsFull || baseline.Tick >= Tick) throw new ArgumentException("A delta is made of two full snapshots, the older one as the base.", nameof(baseline));
            var changed = Heroes.Where(h => !(baseline.Find(h.EntityId) is HeroSnapshot old && old.IsSame(h)));
            var gone = baseline.Heroes.Where(h => Find(h.EntityId) == null).Select(h => h.EntityId);
            return new SnapshotMessage(Tick, baseline.Tick, LastSequence, changed.ToArray(), gone.ToArray(), Own!.IsSame(baseline.Own!) ? null : Own,
                null, Match == null || baseline.Match == null ? null : MatchChange.Between(baseline.Match, Match), Ramparts, Smith, Strips, Areas, Mystic);
        }

        /// <summary>The full snapshot that this delta stands for.</summary>
        /// <param name="baseline">The full one of tick <see cref="BaseTick"/>.</param>
        public SnapshotMessage ApplyTo(SnapshotMessage baseline)
        {
            if (IsFull || !baseline.IsFull || baseline.Tick != BaseTick) throw new ArgumentException("This is not what the delta builds on.", nameof(baseline));
            var heroes = baseline.Heroes.Where(h => Find(h.EntityId) == null && !Gone.Contains(h.EntityId)).Concat(Heroes).OrderBy(h => h.EntityId);
            var match = baseline.Match == null ? null : _change?.Over(baseline.Match) ?? baseline.Match;
            return new SnapshotMessage(Tick, LastSequence, heroes.ToArray(), Own ?? baseline.Own!, match, Ramparts, Smith, Strips, Areas, Mystic);
        }

        internal override MessageRefusal Check()
        {
            if (Tick < 0 || BaseTick < 0 || BaseTick > Tick || LastSequence < 0) return MessageRefusal.OutOfRange;
            if (Heroes.Count > WorldState.SeatCount || Gone.Count > WorldState.SeatCount) return MessageRefusal.BadCount;
            for (int i = 0; i < Heroes.Count; i++)
            {
                if (!EntityIds.IsHero(Heroes[i].EntityId) || (i > 0 && Heroes[i].EntityId <= Heroes[i - 1].EntityId)) return MessageRefusal.BadOrder;
                var refusal = Heroes[i].Check(Tick);
                if (refusal != MessageRefusal.None) return refusal;
            }
            for (int i = 0; i < Gone.Count; i++)
            {
                if (!EntityIds.IsHero(Gone[i]) || (i > 0 && Gone[i] <= Gone[i - 1])) return MessageRefusal.BadOrder;
                if (Find(Gone[i]) != null) return MessageRefusal.Contradiction;
            }
            if (Ramparts.Count > MaxRamparts) return MessageRefusal.BadCount;
            foreach (var rampart in Ramparts)
            {
                var refusal = rampart.Check(Tick);
                if (refusal != MessageRefusal.None) return refusal;
            }
            if (Strips.Count > MaxStrips) return MessageRefusal.BadCount;
            foreach (var strip in Strips)
            {
                var refusal = strip.Check(Tick);
                if (refusal != MessageRefusal.None) return refusal;
            }
            if (Areas.Count > MaxAreas) return MessageRefusal.BadCount;
            foreach (var area in Areas)
            {
                var refusal = area.Check(Tick);
                if (refusal != MessageRefusal.None) return refusal;
            }
            var smith = Smith?.Check(Tick) ?? MessageRefusal.None;
            if (smith != MessageRefusal.None) return smith;
            var mystic = Mystic.Check(Tick);
            if (mystic != MessageRefusal.None) return mystic;
            // Nobody is ever without his own hero.
            if (IsFull && (Heroes.Count == 0 || Gone.Count > 0 || Own == null || _change != null)) return MessageRefusal.Contradiction;
            if (!IsFull && Match != null) return MessageRefusal.Contradiction;
            var own = Own?.Check(Tick) ?? MessageRefusal.None;
            return own != MessageRefusal.None ? own : Match?.Check(Tick) ?? _change?.Check(Tick) ?? MessageRefusal.None;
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
            writer.WriteBool(Match != null || _change != null);
            Match?.Write(ref writer);
            _change?.Write(ref writer);
            writer.WriteU8((byte)(Ramparts.Count | (Smith != null ? SmithBit : 0) | (Strips.Count > 0 ? StripsBit : 0) | (Areas.Count > 0 ? AreasBit : 0)));
            foreach (var rampart in Ramparts) rampart.Write(ref writer);
            Smith?.Write(ref writer);
            if (Strips.Count > 0)
            {
                writer.WriteU8((byte)Strips.Count);
                foreach (var strip in Strips) strip.Write(ref writer);
            }
            if (Areas.Count > 0)
            {
                writer.WriteU8((byte)Areas.Count);
                foreach (var area in Areas) area.Write(ref writer);
            }
            Mystic.Write(ref writer);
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
            byte hasMatch = reader.ReadU8();
            if (hasMatch > 1) return MessageRefusal.UnknownEnum;
            MatchChange? change = null;
            MatchSnapshot? match = null;
            if (hasMatch == 1)
            {
                change = MatchChange.Read(ref reader, tick);
                if (change == null) return MessageRefusal.BadLength;
                if (tick == baseTick)
                {
                    match = change.AsNew();
                    if (match == null) return MessageRefusal.Contradiction;
                    change = null;
                }
            }
            byte rest = reader.ReadU8();
            count = rest & ~(SmithBit | StripsBit | AreasBit);
            if (count > MaxRamparts) return MessageRefusal.BadCount;
            var ramparts = new RampartSnapshot[count];
            for (int i = 0; i < count; i++) ramparts[i] = RampartSnapshot.Read(ref reader);
            SmithSnapshot? smith = null;
            if ((rest & SmithBit) != 0)
            {
                var refusal = SmithSnapshot.Read(ref reader, out smith);
                if (refusal != MessageRefusal.None) return refusal;
            }
            var strips = Array.Empty<StripSnapshot>();
            if ((rest & StripsBit) != 0)
            {
                count = reader.ReadU8();
                // There is one way to say none, and this is not it.
                if (count < 1 || count > MaxStrips) return MessageRefusal.BadCount;
                strips = new StripSnapshot[count];
                for (int i = 0; i < count; i++) strips[i] = StripSnapshot.Read(ref reader);
            }
            var areas = Array.Empty<AreaSnapshot>();
            if ((rest & AreasBit) != 0)
            {
                count = reader.ReadU8();
                if (count == 0 || count > MaxAreas) return MessageRefusal.BadCount;
                areas = new AreaSnapshot[count];
                for (int i = 0; i < count; i++) areas[i] = AreaSnapshot.Read(ref reader);
            }
            var bad = MysticSnapshot.Read(ref reader, out var mystic);
            if (bad != MessageRefusal.None) return bad;
            message = new SnapshotMessage(tick, baseTick, lastSequence, heroes, gone, own, match, change, ramparts, smith, strips, areas, mystic);
            return MessageRefusal.None;
        }
    }

    /// <summary>One hero, as much as everyone who sees it may know.</summary>
    public readonly struct HeroSnapshot
    {
        private const int MostStacks = 10, StackBits = 4; // in the byte of the spec
        private const int ImmuneBit = 0x80, RecallBit = 0x40, BlockBit = 0x20; // in the same byte as the level

        public HeroSnapshot(int entityId, Team team, Vec2 position, Direction facing, int hp, int maxHp, WindupSnapshot? windup, int level = 1, bool isImmune = false,
            int? recallStartTick = null, bool isBlocking = false, ChoiceNode? node = null, int stacks = 0)
            : this(entityId, team, position, new Vec2(facing.X, facing.Y), hp, maxHp, windup, level, isImmune, recallStartTick, isBlocking, node, stacks) { }

        private HeroSnapshot(int entityId, Team team, Vec2 position, Vec2 facing, int hp, int maxHp, WindupSnapshot? windup, int level, bool isImmune, int? recallStartTick,
            bool isBlocking, ChoiceNode? node, int stacks)
        {
            EntityId = entityId;
            Team = team;
            Position = position;
            Facing = facing;
            Hp = hp;
            MaxHp = maxHp;
            Windup = windup;
            Level = level;
            IsImmune = isImmune;
            RecallStartTick = recallStartTick;
            IsBlocking = isBlocking;
            Node = node;
            Stacks = stacks;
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

        /// <summary>1 to 10. Everyone who sees a hero sees its level.</summary>
        public int Level { get; }

        /// <summary>It has just come back, and nothing hurts it for the moment.</summary>
        public bool IsImmune { get; }

        /// <summary>
        /// When it began to recall, null when it does not. It is home <see cref="RecallStage.ChannelTicks"/> later. When it is, it is gone from here for
        /// everyone who does not see the fountain, as if it had walked out of sight. <see cref="MatchEventKind.RecallEnded"/> tells the difference.
        /// </summary>
        public int? RecallStartTick { get; }

        /// <summary>
        /// His arms are up (<see cref="HeroState.IsBlocking"/>), and <see cref="Facing"/> is the front of the block. Also for who comes into sight in
        /// the middle of it and never heard the cast begin. The moment it is false the block is over, whatever ended it.
        /// </summary>
        public bool IsBlocking { get; }

        /// <summary>The spec he plays with now, and so what his buttons do (<see cref="SpecKits"/>). His body shows it, so whoever sees him knows it. Null for the plain hero.</summary>
        public ChoiceNode? Node { get; }

        /// <summary>0 to 10: the layers of Iron Body or the Rage of a Warrior (<see cref="HeroState.ShownStacks"/>).</summary>
        public int Stacks { get; }

        /// <summary>The basic attack that is winding up, null when there is none.</summary>
        public WindupSnapshot? Windup { get; }

        /// <param name="hero">Someone the receiver sees.</param>
        /// <param name="castId">What the receiver knows the windup by. Not used when there is none.</param>
        /// <param name="targetId">Of the windup. <see cref="EntityIds.None"/> when the receiver does not see that one.</param>
        /// <param name="isImmune">See <see cref="HeroState.ImmuneEndTick"/>.</param>
        public static HeroSnapshot From(HeroState hero, int castId, int targetId, bool isImmune = false)
        {
            WindupSnapshot? windup = null;
            if (hero.Windup is AttackWindup w)
                windup = new WindupSnapshot(castId, targetId, w.StartTick, w.StartTick + hero.Def.Basic.WindupTicks);
            return new HeroSnapshot(hero.EntityId, hero.Team, hero.Position, hero.Facing, hero.Hp, hero.MaxHp, windup, hero.Level, isImmune, hero.RecallStartTick, hero.IsBlocking,
                SpecChoice.NodeOf(hero.Spec), hero.ShownStacks);
        }

        /// <summary>The entity id is checked by the snapshot, which knows the order.</summary>
        internal MessageRefusal Check(int tick)
        {
            if (Team != Team.Blue && Team != Team.Red) return MessageRefusal.UnknownEnum;
            if (!Crossroads.Contains(Position) || !WireLimits.IsDirection(Facing) || MaxHp < 1 || Hp < 0 || Hp > MaxHp || Level < 1 || Level > StatTable.MostLevel) return MessageRefusal.OutOfRange;
            if (RecallStartTick < 0 || RecallStartTick > tick) return MessageRefusal.OutOfRange;
            if (Node is ChoiceNode node && !node.IsKnown) return MessageRefusal.UnknownEnum;
            if (Stacks < 0 || Stacks > MostStacks) return MessageRefusal.OutOfRange;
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
            writer.WriteU8((byte)(Level | (IsImmune ? ImmuneBit : 0) | (RecallStartTick.HasValue ? RecallBit : 0) | (IsBlocking ? BlockBit : 0)));
            if (RecallStartTick.HasValue) writer.WriteI32(RecallStartTick.Value);
            writer.WriteU8((byte)(SpecSnapshot.ToByte(Node) << StackBits | Stacks));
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
            byte level = reader.ReadU8();
            int? recall = (level & RecallBit) != 0 ? reader.ReadI32() : (int?)null;
            byte spec = reader.ReadU8();
            // Not ReadBool: that would call a bad flag a bad length.
            byte hasWindup = reader.ReadU8();
            var windup = hasWindup == 1 ? WindupSnapshot.Read(ref reader) : (WindupSnapshot?)null;
            hero = new HeroSnapshot(entityId, team, new Vec2(x, y), new Vec2(facingX, facingY), hp, maxHp, windup, level & ~(ImmuneBit | RecallBit | BlockBit), (level & ImmuneBit) != 0, recall,
                (level & BlockBit) != 0, spec >> StackBits > SpecSnapshot.MostNode ? null : SpecSnapshot.ToNode(spec >> StackBits), spec & (1 << StackBits) - 1);
            return hasWindup > 1 || spec >> StackBits > SpecSnapshot.MostNode ? MessageRefusal.UnknownEnum : MessageRefusal.None;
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
