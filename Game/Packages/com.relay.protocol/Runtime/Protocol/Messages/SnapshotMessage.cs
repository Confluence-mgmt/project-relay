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

        private const int SmithBit = 0x80; // in the same byte as the number of ramparts

        private readonly KeptList<HeroSnapshot> _heroes = new KeptList<HeroSnapshot>();
        private readonly KeptList<int> _gone = new KeptList<int>();
        private readonly KeptList<RampartSnapshot> _ramparts = new KeptList<RampartSnapshot>();
        private MatchChange? _change; // only in a delta

        // What it had once, to be written over when it is used again. Nobody else has any of them.
        private OwnSnapshot? _keptOwn;
        private MatchSnapshot? _keptMatch;
        private MatchChange? _keptChange;
        private SmithSnapshot? _keptSmith;
        private SnapshotPool? _pool; // where it was taken from. Null when it came from none, or is back

        /// <summary>A full one.</summary>
        /// <param name="match">Null in a match with nothing but heroes.</param>
        /// <param name="ramparts">Those that the player sees. Null for none.</param>
        /// <param name="smith">From <see cref="SmithSnapshot.From"/>. Null while there is nothing to say about him.</param>
        public SnapshotMessage(int tick, int lastSequence, IReadOnlyList<HeroSnapshot> heroes, OwnSnapshot own, MatchSnapshot? match = null,
            IReadOnlyList<RampartSnapshot>? ramparts = null, SmithSnapshot? smith = null)
            : this(tick, tick, lastSequence, heroes, Array.Empty<int>(), own, match, null, ramparts ?? Array.Empty<RampartSnapshot>(), smith) { }

        private SnapshotMessage(int tick, int baseTick, int lastSequence, IReadOnlyList<HeroSnapshot> heroes, IReadOnlyList<int> gone, OwnSnapshot? own,
            MatchSnapshot? match, MatchChange? change, IReadOnlyList<RampartSnapshot> ramparts, SmithSnapshot? smith)
        {
            Tick = tick;
            BaseTick = baseTick;
            LastSequence = lastSequence;
            _heroes.Copy(heroes);
            _gone.Copy(gone);
            Own = own;
            Match = match;
            _change = change;
            _ramparts.Copy(ramparts);
            Smith = smith;
        }

        /// <summary>To be filled.</summary>
        internal SnapshotMessage() { }

        /// <summary>For one that is used again and again: all its parts, as large as a match needs them.</summary>
        internal SnapshotMessage WithRoom()
        {
            _heroes.MakeRoom(WorldState.SeatCount);
            _gone.MakeRoom(WorldState.SeatCount);
            _ramparts.MakeRoom(MaxRamparts);
            _keptOwn = new OwnSnapshot();
            _keptOwn.MakeRoom();
            _keptMatch = new MatchSnapshot();
            _keptMatch.MakeRoom();
            _keptChange = new MatchChange();
            _keptChange.MakeRoom();
            _keptSmith = new SmithSnapshot();
            _keptSmith.MakeRoom();
            return this;
        }

        internal SnapshotMessage TakenFrom(SnapshotPool pool)
        {
            _pool = pool;
            return this;
        }

        /// <summary>False when it is not from there, or is back already.</summary>
        internal bool LeaveTo(SnapshotPool pool)
        {
            if (_pool != pool) return false;
            _pool = null;
            return true;
        }

        /// <summary>The same in an object of its own, for whoever keeps it longer than the client does (<see cref="SnapshotPool"/>). Only of a full one.</summary>
        public SnapshotMessage Copy()
        {
            if (!IsFull) throw new InvalidOperationException("Only a full snapshot can be copied.");
            var copy = new SnapshotMessage();
            copy._heroes.Copy(_heroes);
            copy.Fill(this, Own!, Match, Ramparts, Smith);
            return copy;
        }

        // All but the heroes, as a full one. Nothing is shared: any of these can be written over.
        private void Fill(SnapshotMessage of, OwnSnapshot own, MatchSnapshot? match, IReadOnlyList<RampartSnapshot> ramparts, SmithSnapshot? smith)
        {
            Tick = BaseTick = of.Tick;
            LastSequence = of.LastSequence;
            _gone.Clear();
            _change = null;
            Own = _keptOwn ??= new OwnSnapshot();
            Own.Copy(own);
            Match = match == null ? null : _keptMatch ??= new MatchSnapshot();
            if (match != null) Match!.Copy(match);
            _ramparts.Copy(ramparts);
            Smith = smith == null ? null : _keptSmith ??= new SmithSnapshot();
            if (smith != null) Smith!.Copy(smith);
        }

        public override MessageType Type => MessageType.Snapshot;

        /// <summary>As <see cref="WorldState.Tick"/> between steps: the next tick to work out. A higher one is newer.</summary>
        public int Tick { get; private set; }

        /// <summary>The tick of the full snapshot that this one builds on. A full one names its own tick.</summary>
        public int BaseTick { get; private set; }

        public bool IsFull => BaseTick == Tick;

        /// <summary>The highest command sequence of the receiving client that was processed. 0 before the first.</summary>
        public int LastSequence { get; private set; }

        /// <summary>
        /// In order of entity id. All that the player sees, the dead included, or in a delta those that are new or different.
        /// Not one per seat: use <see cref="Find"/>.
        /// </summary>
        public IReadOnlyList<HeroSnapshot> Heroes => _heroes;

        /// <summary>Only in a delta: who was in the full snapshot and is not seen any more, in order of entity id.</summary>
        public IReadOnlyList<int> Gone => _gone;

        /// <summary>The player's own things. Null only in a delta, when they are as before.</summary>
        public OwnSnapshot? Own { get; private set; }

        /// <summary>
        /// Minions, gates, camps, gold and how the match stands. Null in a match with nothing but heroes, and in a delta: what that says
        /// can only be read after <see cref="ApplyTo"/>.
        /// </summary>
        public MatchSnapshot? Match { get; private set; }

        /// <summary>The walls that heroes have raised, and the seams of those that will rise, as far as the player sees them. All of them, in a delta too: mostly there are none.</summary>
        public IReadOnlyList<RampartSnapshot> Ramparts => _ramparts;

        /// <summary>
        /// The Smith, the same for everyone. Null while he is away and no rams of his are to come, and in a match without him. In a delta too it is all of
        /// him, not a change: null means the same there.
        /// </summary>
        public SmithSnapshot? Smith { get; private set; }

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
                null, Match == null || baseline.Match == null ? null : MatchChange.Between(baseline.Match, Match), Ramparts, Smith);
        }

        /// <summary>The full snapshot that this delta stands for.</summary>
        /// <param name="baseline">The full one of tick <see cref="BaseTick"/>.</param>
        public SnapshotMessage ApplyTo(SnapshotMessage baseline) => ApplyTo(baseline, new SnapshotMessage());

        internal SnapshotMessage ApplyTo(SnapshotMessage baseline, SnapshotMessage now)
        {
            if (IsFull || !baseline.IsFull || baseline.Tick != BaseTick) throw new ArgumentException("This is not what the delta builds on.", nameof(baseline));
            // All three lists are in the order of the ids.
            now._heroes.Clear();
            int next = 0, gone = 0;
            for (int i = 0; i < baseline._heroes.Count; i++)
            {
                var old = baseline._heroes[i];
                while (next < _heroes.Count && _heroes[next].EntityId < old.EntityId) now._heroes.Add(_heroes[next++]);
                if (next < _heroes.Count && _heroes[next].EntityId == old.EntityId) now._heroes.Add(_heroes[next++]);
                else
                {
                    while (gone < _gone.Count && _gone[gone] < old.EntityId) gone++;
                    if (gone == _gone.Count || _gone[gone] != old.EntityId) now._heroes.Add(old);
                }
            }
            while (next < _heroes.Count) now._heroes.Add(_heroes[next++]);

            now.Fill(this, Own ?? baseline.Own!, _change == null ? baseline.Match : null, Ramparts, Smith);
            if (_change == null || baseline.Match == null) return now;
            now.Match = now._keptMatch ??= new MatchSnapshot();
            _change.Over(baseline.Match, now.Match);
            return now;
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
            for (int i = 0; i < _ramparts.Count; i++)
            {
                var refusal = _ramparts[i].Check(Tick);
                if (refusal != MessageRefusal.None) return refusal;
            }
            var smith = Smith?.Check(Tick) ?? MessageRefusal.None;
            if (smith != MessageRefusal.None) return smith;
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
            for (int i = 0; i < _heroes.Count; i++) _heroes[i].Write(ref writer);
            writer.WriteU8((byte)Gone.Count);
            for (int i = 0; i < _gone.Count; i++) writer.WriteI32(_gone[i]);
            writer.WriteBool(Own != null);
            Own?.Write(ref writer);
            writer.WriteBool(Match != null || _change != null);
            Match?.Write(ref writer);
            _change?.Write(ref writer);
            writer.WriteU8((byte)(Ramparts.Count | (Smith != null ? SmithBit : 0)));
            for (int i = 0; i < _ramparts.Count; i++) _ramparts[i].Write(ref writer);
            Smith?.Write(ref writer);
        }

        /// <param name="pool">Null for one that nobody writes over.</param>
        /// <param name="message">Never null. After a refusal nothing in it means anything.</param>
        internal static MessageRefusal Read(ref WireReader reader, SnapshotPool? pool, out Message? message)
        {
            var snapshot = pool?.Take() ?? new SnapshotMessage();
            message = snapshot;
            return snapshot.Read(ref reader);
        }

        // Everything in it is written, whatever was there before.
        private MessageRefusal Read(ref WireReader reader)
        {
            _heroes.Clear();
            _gone.Clear();
            _ramparts.Clear();
            (Own, Match, _change, Smith) = (null, null, null, null);
            Tick = reader.ReadI32();
            BaseTick = reader.ReadI32();
            LastSequence = reader.ReadI32();
            int count = reader.ReadU8();
            if (count > WorldState.SeatCount) return MessageRefusal.BadCount;
            for (int i = 0; i < count; i++)
            {
                var refusal = HeroSnapshot.Read(ref reader, out var hero);
                if (refusal != MessageRefusal.None) return refusal;
                _heroes.Add(hero);
            }
            count = reader.ReadU8();
            if (count > WorldState.SeatCount) return MessageRefusal.BadCount;
            for (int i = 0; i < count; i++) _gone.Add(reader.ReadI32());
            byte hasOwn = reader.ReadU8();
            if (hasOwn > 1) return MessageRefusal.UnknownEnum;
            if (hasOwn == 1)
            {
                Own = _keptOwn ??= new OwnSnapshot();
                var refusal = Own.Read(ref reader);
                if (refusal != MessageRefusal.None) return refusal;
            }
            byte hasMatch = reader.ReadU8();
            if (hasMatch > 1) return MessageRefusal.UnknownEnum;
            if (hasMatch == 1)
            {
                _change = _keptChange ??= new MatchChange();
                if (!_change.Read(ref reader, Tick, _pool)) return MessageRefusal.BadLength;
                if (IsFull)
                {
                    Match = _keptMatch ??= new MatchSnapshot();
                    if (!_change.TryMake(Match)) return MessageRefusal.Contradiction;
                    _change = null;
                }
            }
            byte rampartsAndSmith = reader.ReadU8();
            count = rampartsAndSmith & ~SmithBit;
            if (count > MaxRamparts) return MessageRefusal.BadCount;
            for (int i = 0; i < count; i++) _ramparts.Add(RampartSnapshot.Read(ref reader));
            if ((rampartsAndSmith & SmithBit) == 0) return MessageRefusal.None;
            Smith = _keptSmith ??= new SmithSnapshot();
            return Smith.Read(ref reader);
        }
    }

    /// <summary>One hero, as much as everyone who sees it may know.</summary>
    public readonly struct HeroSnapshot
    {
        private const int ImmuneBit = 0x80, RecallBit = 0x40, BlockBit = 0x20; // in the same byte as the level

        public HeroSnapshot(int entityId, Team team, Vec2 position, Direction facing, int hp, int maxHp, WindupSnapshot? windup, int level = 1, bool isImmune = false,
            int? recallStartTick = null, bool isBlocking = false)
            : this(entityId, team, position, new Vec2(facing.X, facing.Y), hp, maxHp, windup, level, isImmune, recallStartTick, isBlocking) { }

        private HeroSnapshot(int entityId, Team team, Vec2 position, Vec2 facing, int hp, int maxHp, WindupSnapshot? windup, int level, bool isImmune, int? recallStartTick,
            bool isBlocking)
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

        /// <summary>The basic attack that is winding up, null when there is none.</summary>
        public WindupSnapshot? Windup { get; }

        /// <param name="hero">Someone the receiver sees.</param>
        /// <param name="castId">What the receiver knows the windup by. Not used when there is none.</param>
        /// <param name="targetId">Of the windup. <see cref="EntityIds.None"/> when the receiver does not see that one.</param>
        /// <param name="isImmune">See <see cref="HeroState.ImmuneEndTick"/>.</param>
        /// <param name="maxHp">What the receiver may know of it. Null for the true one.</param>
        public static HeroSnapshot From(HeroState hero, int castId, int targetId, bool isImmune = false, int? maxHp = null)
        {
            WindupSnapshot? windup = null;
            if (hero.Windup is AttackWindup w)
                windup = new WindupSnapshot(castId, targetId, w.StartTick, w.StartTick + hero.Def.Basic.WindupTicks);
            return new HeroSnapshot(hero.EntityId, hero.Team, hero.Position, hero.Facing, hero.Hp, maxHp ?? hero.MaxHp, windup, hero.Level, isImmune, hero.RecallStartTick, hero.IsBlocking);
        }

        /// <summary>The entity id is checked by the snapshot, which knows the order.</summary>
        internal MessageRefusal Check(int tick)
        {
            if (Team != Team.Blue && Team != Team.Red) return MessageRefusal.UnknownEnum;
            if (!Crossroads.Contains(Position) || !WireLimits.IsDirection(Facing) || MaxHp < 1 || Hp < 0 || Hp > MaxHp || Level < 1 || Level > StatTable.MostLevel) return MessageRefusal.OutOfRange;
            if (RecallStartTick < 0 || RecallStartTick > tick) return MessageRefusal.OutOfRange;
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
            // Not ReadBool: that would call a bad flag a bad length.
            byte hasWindup = reader.ReadU8();
            var windup = hasWindup == 1 ? WindupSnapshot.Read(ref reader) : (WindupSnapshot?)null;
            hero = new HeroSnapshot(entityId, team, new Vec2(x, y), new Vec2(facingX, facingY), hp, maxHp, windup, level & ~(ImmuneBit | RecallBit | BlockBit), (level & ImmuneBit) != 0, recall,
                (level & BlockBit) != 0);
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
