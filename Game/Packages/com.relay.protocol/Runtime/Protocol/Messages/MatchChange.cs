using System.Linq;
using Relay.Sim;

namespace Relay.Protocol
{
    /// <summary>
    /// What is different in a <see cref="MatchSnapshot"/> from an older one. Everything about the match goes over the wire as one of these:
    /// a full one is the difference from nothing. It is packed in bits, because a big fight has far more units than heroes.
    /// </summary>
    internal sealed class MatchChange
    {
        private const int NumberBits = 20, CountBits = 8, StatusBits = 3, RingBits = 8, ItemBits = 8, UndoBits = 8, TimerCountBits = 4, TimerKindBits = 2, SmallGapBits = 4, IdBits = 16;
        private const UnitParts All = UnitParts.Place | UnitParts.Facing | UnitParts.Hp | UnitParts.Attack;

        private int? _gold;
        private BagSnapshot? _bag; // never changes, so many snapshots share one
        private readonly ItemId[] _slots = new ItemId[ItemTable.SlotCount]; // while it is read
        private MatchPhase? _phase;
        private bool _hasTimers, _hasReturns;
        private readonly KeptList<CampTimerSnapshot> _timers = new KeptList<CampTimerSnapshot>();
        private readonly KeptList<HeroReturn> _returns = new KeptList<HeroReturn>();
        private readonly KeptList<UnitChange> _units = new KeptList<UnitChange>(); // in order of their ids
        private readonly KeptList<int> _gone = new KeptList<int>();                // the same

        public void MakeRoom()
        {
            _timers.MakeRoom(MatchSnapshot.MaxTimers);
            _returns.MakeRoom(WorldState.SeatCount);
            _units.MakeRoom(MatchSnapshot.ManyUnits);
            _gone.MakeRoom(MatchSnapshot.ManyUnits);
        }

        public static MatchChange ToNew(MatchSnapshot now)
        {
            var change = new MatchChange { _gold = now.Gold, _bag = now.Bag, _phase = now.Phase, _hasTimers = true, _hasReturns = true };
            change._timers.Copy(now.Timers);
            change._returns.Copy(now.Returns);
            for (int i = 0; i < now.Units.Count; i++) change._units.Add(new UnitChange(now.Units[i], true, PartsOf(now.Units[i].Id)));
            return change;
        }

        public static MatchChange Between(MatchSnapshot old, MatchSnapshot now)
        {
            var change = new MatchChange
            {
                _gold = now.Gold == old.Gold ? (int?)null : now.Gold,
                _bag = now.Bag.Equals(old.Bag) ? null : now.Bag,
                _phase = now.Phase.Equals(old.Phase) ? (MatchPhase?)null : now.Phase,
                _hasTimers = !now.Timers.SequenceEqual(old.Timers),
                _hasReturns = !now.Returns.SequenceEqual(old.Returns),
            };
            if (change._hasTimers) change._timers.Copy(now.Timers);
            if (change._hasReturns) change._returns.Copy(now.Returns);
            int before = 0;
            for (int i = 0; i < now.Units.Count; i++)
            {
                var unit = now.Units[i];
                for (; before < old.Units.Count && old.Units[before].Id < unit.Id; before++) change._gone.Add(old.Units[before].Id);
                if (before == old.Units.Count || old.Units[before].Id != unit.Id)
                {
                    change._units.Add(new UnitChange(unit, true, PartsOf(unit.Id)));
                    continue;
                }
                var parts = unit.PartsUnlike(old.Units[before++]);
                if (parts != UnitParts.None) change._units.Add(new UnitChange(unit, false, parts));
            }
            for (; before < old.Units.Count; before++) change._gone.Add(old.Units[before].Id);
            return change;
        }

        /// <summary>False when it is not a whole one. Then nothing was written.</summary>
        public bool TryMake(MatchSnapshot now)
        {
            if (!_gold.HasValue || _bag == null || !_phase.HasValue || !_hasTimers || !_hasReturns || _gone.Count > 0) return false;
            for (int i = 0; i < _units.Count; i++)
                if (!_units[i].IsNew) return false;
            var units = now.Fill(_gold.Value, _bag, _phase.Value, _timers, _returns);
            for (int i = 0; i < _units.Count; i++) units.Add(_units[i].Unit);
            return true;
        }

        /// <summary>What it says about a unit that the old one does not have means nothing. No honest server says that.</summary>
        /// <param name="now">What comes of it, never the old one itself.</param>
        public void Over(MatchSnapshot old, MatchSnapshot now)
        {
            var units = now.Fill(_gold ?? old.Gold, _bag ?? old.Bag, _phase ?? old.Phase, _hasTimers ? _timers : old.Timers, _hasReturns ? _returns : old.Returns);
            int next = 0, gone = 0;
            for (int i = 0; i < old.Units.Count; i++)
            {
                var unit = old.Units[i];
                for (; next < _units.Count && _units[next].Unit.Id < unit.Id; next++)
                    if (_units[next].IsNew) units.Add(_units[next].Unit);
                if (next < _units.Count && _units[next].Unit.Id == unit.Id)
                {
                    var change = _units[next++];
                    units.Add(change.IsNew ? change.Unit : change.Unit.Over(unit, change.Parts));
                    continue;
                }
                while (gone < _gone.Count && _gone[gone] < unit.Id) gone++; // both are in order
                if (gone == _gone.Count || _gone[gone] != unit.Id) units.Add(unit);
            }
            for (; next < _units.Count; next++)
                if (_units[next].IsNew) units.Add(_units[next].Unit);
        }

        public MessageRefusal Check(int tick)
        {
            var refusal = MatchSnapshot.CheckParts(_gold, _phase, _hasTimers ? _timers : null, _hasReturns ? _returns : null, _bag);
            if (refusal != MessageRefusal.None) return refusal;
            if (_units.Count > MatchSnapshot.MaxUnits || _gone.Count > MatchSnapshot.MaxUnits) return MessageRefusal.BadCount;
            for (int i = 0; i < _units.Count; i++)
            {
                var change = _units[i];
                if (!WireLimits.IsUnit(change.Unit.Id) || i > 0 && change.Unit.Id <= _units[i - 1].Unit.Id) return MessageRefusal.BadOrder;
                refusal = change.IsNew ? change.Unit.Check(tick) : change.Unit.CheckParts(tick, change.Parts);
                if (refusal != MessageRefusal.None) return refusal;
            }
            for (int i = 0; i < _gone.Count; i++)
            {
                if (!WireLimits.IsUnit(_gone[i]) || i > 0 && _gone[i] <= _gone[i - 1]) return MessageRefusal.BadOrder;
                for (int j = 0; j < _units.Count; j++)
                    if (_units[j].Unit.Id == _gone[i]) return MessageRefusal.Contradiction;
            }
            return MessageRefusal.None;
        }

        // Who has a mode, and nobody else, says it.
        private static UnitParts PartsOf(int id) => EntityIds.IsCamp(id) ? All | UnitParts.Mode : All;

        public void Write(ref WireWriter writer)
        {
            var bits = new BitWriter();
            bits.Write(ref writer, _gold.HasValue);
            if (_gold is int gold) bits.Write(ref writer, gold, NumberBits);
            bits.Write(ref writer, _bag != null);
            if (_bag != null)
            {
                foreach (var item in _bag.Slots) bits.Write(ref writer, (int)item, ItemBits);
                bits.Write(ref writer, _bag.SpentGold, NumberBits);
                bits.Write(ref writer, _bag.UndoCount, UndoBits);
            }
            bits.Write(ref writer, _phase.HasValue);
            if (_phase is MatchPhase phase)
            {
                bits.Write(ref writer, (int)phase.Status, StatusBits);
                bits.Write(ref writer, phase.RingHolder.HasValue);
                if (phase.RingHolder is Team holder)
                {
                    bits.Write(ref writer, holder == Team.Red);
                    bits.Write(ref writer, phase.RingTicks, RingBits);
                }
            }
            bits.Write(ref writer, _hasTimers);
            if (_hasTimers) WriteTimers(ref bits, ref writer, _timers);
            bits.Write(ref writer, _hasReturns);
            if (_hasReturns) WriteReturns(ref bits, ref writer, _returns);

            bits.Write(ref writer, _units.Count, CountBits);
            int last = 0;
            for (int i = 0; i < _units.Count; i++)
            {
                var change = _units[i];
                WriteId(ref bits, ref writer, change.Unit.Id, ref last);
                bits.Write(ref writer, change.IsNew);
                if (change.IsNew) change.Unit.WriteKind(ref bits, ref writer);
                else bits.Write(ref writer, (int)change.Parts, EntityIds.IsCamp(change.Unit.Id) ? 5 : 4);
                change.Unit.WriteParts(ref bits, ref writer, change.Parts);
            }
            bits.Write(ref writer, _gone.Count, CountBits);
            last = 0;
            for (int i = 0; i < _gone.Count; i++) WriteId(ref bits, ref writer, _gone[i], ref last);
            bits.Flush(ref writer);
        }

        private static void WriteTimers(ref BitWriter bits, ref WireWriter writer, KeptList<CampTimerSnapshot> timers)
        {
            bits.Write(ref writer, timers.Count, TimerCountBits);
            int last = 0;
            for (int i = 0; i < timers.Count; i++)
            {
                var timer = timers[i];
                WriteId(ref bits, ref writer, timer.CampId, ref last);
                bits.Write(ref writer, timer.Kind - CampTimerKind.Standing, TimerKindBits);
                if (timer.Kind == CampTimerKind.Returns) bits.Write(ref writer, timer.ReturnTick, NumberBits);
            }
        }

        private static void WriteReturns(ref BitWriter bits, ref WireWriter writer, KeptList<HeroReturn> returns)
        {
            for (int id = EntityIds.FirstHero, next = 0; id < EntityIds.FirstHero + WorldState.SeatCount; id++)
            {
                bool isDead = next < returns.Count && returns[next].HeroId == id;
                bits.Write(ref writer, isDead);
                if (isDead) bits.Write(ref writer, returns[next++].Tick, NumberBits);
            }
        }

        // Mostly the next number, or one close by. So most take one bit.
        private static void WriteId(ref BitWriter bits, ref WireWriter writer, int id, ref int last)
        {
            int gap = id - last;
            last = id;
            bits.Write(ref writer, gap == 1);
            if (gap == 1) return;
            bool isSmall = gap - 2 < 1 << SmallGapBits;
            bits.Write(ref writer, isSmall);
            if (isSmall) bits.Write(ref writer, gap - 2, SmallGapBits);
            else bits.Write(ref writer, id, IdBits);
        }

        private static int ReadId(ref BitReader bits, ref WireReader reader, ref int last)
        {
            if (bits.Read(ref reader)) return ++last;
            if (bits.Read(ref reader)) return last += 2 + bits.Read(ref reader, SmallGapBits);
            int id = bits.Read(ref reader, IdBits);
            // There is one way to say each number, and this was not it.
            if (id - last - 2 < 1 << SmallGapBits) id = EntityIds.None;
            return last = id;
        }

        /// <summary>Writes over what was in it. False when it is no whole message. The values are checked by <see cref="Check"/>, once all of it is there.</summary>
        public bool Read(ref WireReader reader, int tick, SnapshotPool? pool)
        {
            var bits = new BitReader();
            _timers.Clear();
            _returns.Clear();
            _units.Clear();
            _gone.Clear();
            _gold = bits.Read(ref reader) ? bits.Read(ref reader, NumberBits) : (int?)null;
            _bag = null;
            if (bits.Read(ref reader))
            {
                for (int i = 0; i < _slots.Length; i++) _slots[i] = (ItemId)bits.Read(ref reader, ItemBits);
                int spent = bits.Read(ref reader, NumberBits), undo = bits.Read(ref reader, UndoBits);
                _bag = pool == null ? new BagSnapshot(_slots, spent, undo) : pool.BagOf(_slots, spent, undo);
            }
            _phase = null;
            if (bits.Read(ref reader))
            {
                var status = (MatchStatus)bits.Read(ref reader, StatusBits);
                Team? holder = bits.Read(ref reader) ? bits.Read(ref reader) ? Team.Red : Team.Blue : (Team?)null;
                _phase = new MatchPhase(status, holder, holder.HasValue ? bits.Read(ref reader, RingBits) : 0);
            }
            int last = 0;
            _hasTimers = bits.Read(ref reader);
            for (int left = _hasTimers ? bits.Read(ref reader, TimerCountBits) : 0; left > 0; left--)
            {
                int id = ReadId(ref bits, ref reader, ref last);
                var kind = CampTimerKind.Standing + bits.Read(ref reader, TimerKindBits);
                _timers.Add(new CampTimerSnapshot(id, kind, kind == CampTimerKind.Returns ? bits.Read(ref reader, NumberBits) : 0));
            }
            _hasReturns = bits.Read(ref reader);
            for (int id = EntityIds.FirstHero; _hasReturns && id < EntityIds.FirstHero + WorldState.SeatCount; id++)
                if (bits.Read(ref reader)) _returns.Add(new HeroReturn(id, bits.Read(ref reader, NumberBits)));

            last = 0;
            for (int left = bits.Read(ref reader, CountBits); left > 0; left--)
            {
                int id = ReadId(ref bits, ref reader, ref last);
                bool isNew = bits.Read(ref reader);
                // The kind is part of what a new one says, so its other parts are read after it.
                var parts = isNew ? PartsOf(id) : (UnitParts)bits.Read(ref reader, EntityIds.IsCamp(id) ? 5 : 4);
                _units.Add(new UnitChange(UnitSnapshot.Read(ref bits, ref reader, id, tick, isNew, parts), isNew, parts));
            }
            last = 0;
            for (int left = bits.Read(ref reader, CountBits); left > 0; left--) _gone.Add(ReadId(ref bits, ref reader, ref last));
            if (!bits.IsRestEmpty) reader.Fail();
            return !reader.Failed;
        }

        private readonly struct UnitChange
        {
            public UnitChange(UnitSnapshot unit, bool isNew, UnitParts parts)
            {
                Unit = unit;
                IsNew = isNew;
                Parts = parts;
            }

            /// <summary>Only its id and the parts that changed count, unless it is new.</summary>
            public UnitSnapshot Unit { get; }

            public bool IsNew { get; }

            public UnitParts Parts { get; }
        }
    }
}
