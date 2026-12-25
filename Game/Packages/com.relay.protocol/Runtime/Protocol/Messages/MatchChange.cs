using System;
using System.Collections.Generic;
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

        private readonly int? _gold;
        private readonly BagSnapshot? _bag;
        private readonly MatchPhase? _phase;
        private readonly CampTimerSnapshot[]? _timers;
        private readonly HeroReturn[]? _returns;
        private readonly SpecSnapshot[]? _specs;
        private readonly UnitChange[] _units; // in order of their ids
        private readonly int[] _gone;         // the same

        private MatchChange(int? gold, BagSnapshot? bag, MatchPhase? phase, CampTimerSnapshot[]? timers, HeroReturn[]? returns, SpecSnapshot[]? specs, UnitChange[] units, int[] gone)
        {
            _gold = gold;
            _bag = bag;
            _phase = phase;
            _timers = timers;
            _returns = returns;
            _specs = specs;
            _units = units;
            _gone = gone;
        }

        public static MatchChange ToNew(MatchSnapshot now) => new MatchChange(now.Gold, now.Bag, now.Phase, now.Timers.ToArray(), now.Returns.ToArray(), now.Specs.ToArray(),
            now.Units.Select(u => new UnitChange(u, true, PartsOf(u.Id))).ToArray(), Array.Empty<int>());

        public static MatchChange Between(MatchSnapshot old, MatchSnapshot now)
        {
            var units = new List<UnitChange>();
            var gone = new List<int>();
            int before = 0;
            foreach (var unit in now.Units)
            {
                for (; before < old.Units.Count && old.Units[before].Id < unit.Id; before++) gone.Add(old.Units[before].Id);
                if (before == old.Units.Count || old.Units[before].Id != unit.Id)
                {
                    units.Add(new UnitChange(unit, true, PartsOf(unit.Id)));
                    continue;
                }
                var parts = unit.PartsUnlike(old.Units[before++]);
                if (parts != UnitParts.None) units.Add(new UnitChange(unit, false, parts));
            }
            for (; before < old.Units.Count; before++) gone.Add(old.Units[before].Id);
            return new MatchChange(
                now.Gold == old.Gold ? (int?)null : now.Gold,
                now.Bag.Equals(old.Bag) ? null : now.Bag,
                now.Phase.Equals(old.Phase) ? (MatchPhase?)null : now.Phase,
                now.Timers.SequenceEqual(old.Timers) ? null : now.Timers.ToArray(),
                now.Returns.SequenceEqual(old.Returns) ? null : now.Returns.ToArray(),
                now.Specs.SequenceEqual(old.Specs) ? null : now.Specs.ToArray(),
                units.ToArray(), gone.ToArray());
        }

        /// <summary>Null when it is not a whole one.</summary>
        public MatchSnapshot? AsNew() => _gold.HasValue && _bag != null && _phase.HasValue && _timers != null && _returns != null && _specs != null && _gone.Length == 0 && Array.TrueForAll(_units, u => u.IsNew)
            ? new MatchSnapshot(_gold.Value, _phase.Value, _timers, _returns, Array.ConvertAll(_units, u => u.Unit), _bag, _specs)
            : null;

        /// <summary>What it says about a unit that the old one does not have means nothing. No honest server says that.</summary>
        public MatchSnapshot Over(MatchSnapshot old)
        {
            var units = new List<UnitSnapshot>();
            int next = 0;
            foreach (var unit in old.Units)
            {
                for (; next < _units.Length && _units[next].Unit.Id < unit.Id; next++)
                    if (_units[next].IsNew) units.Add(_units[next].Unit);
                if (next < _units.Length && _units[next].Unit.Id == unit.Id)
                {
                    var change = _units[next++];
                    units.Add(change.IsNew ? change.Unit : change.Unit.Over(unit, change.Parts));
                }
                else if (Array.BinarySearch(_gone, unit.Id) < 0) units.Add(unit);
            }
            for (; next < _units.Length; next++)
                if (_units[next].IsNew) units.Add(_units[next].Unit);
            return new MatchSnapshot(_gold ?? old.Gold, _phase ?? old.Phase, _timers ?? old.Timers, _returns ?? old.Returns, units, _bag ?? old.Bag, _specs ?? old.Specs);
        }

        public MessageRefusal Check(int tick)
        {
            var refusal = MatchSnapshot.CheckParts(_gold, _phase, _timers, _returns, _bag, _specs);
            if (refusal != MessageRefusal.None) return refusal;
            if (_units.Length > MatchSnapshot.MaxUnits || _gone.Length > MatchSnapshot.MaxUnits) return MessageRefusal.BadCount;
            for (int i = 0; i < _units.Length; i++)
            {
                var change = _units[i];
                if (!WireLimits.IsUnit(change.Unit.Id) || i > 0 && change.Unit.Id <= _units[i - 1].Unit.Id) return MessageRefusal.BadOrder;
                refusal = change.IsNew ? change.Unit.Check(tick) : change.Unit.CheckParts(tick, change.Parts);
                if (refusal != MessageRefusal.None) return refusal;
            }
            for (int i = 0; i < _gone.Length; i++)
            {
                if (!WireLimits.IsUnit(_gone[i]) || i > 0 && _gone[i] <= _gone[i - 1]) return MessageRefusal.BadOrder;
                foreach (var change in _units)
                    if (change.Unit.Id == _gone[i]) return MessageRefusal.Contradiction;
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
            bits.Write(ref writer, _timers != null);
            if (_timers != null) WriteTimers(ref bits, ref writer, _timers);
            bits.Write(ref writer, _returns != null);
            if (_returns != null) WriteReturns(ref bits, ref writer, _returns);
            bits.Write(ref writer, _specs != null);
            foreach (var spec in _specs ?? Array.Empty<SpecSnapshot>()) spec.Write(ref bits, ref writer);

            bits.Write(ref writer, _units.Length, CountBits);
            int last = 0;
            foreach (var change in _units)
            {
                WriteId(ref bits, ref writer, change.Unit.Id, ref last);
                bits.Write(ref writer, change.IsNew);
                if (change.IsNew) change.Unit.WriteKind(ref bits, ref writer);
                else bits.Write(ref writer, (int)change.Parts, EntityIds.IsCamp(change.Unit.Id) ? 5 : 4);
                change.Unit.WriteParts(ref bits, ref writer, change.Parts);
            }
            bits.Write(ref writer, _gone.Length, CountBits);
            last = 0;
            foreach (int id in _gone) WriteId(ref bits, ref writer, id, ref last);
            bits.Flush(ref writer);
        }

        private static void WriteTimers(ref BitWriter bits, ref WireWriter writer, CampTimerSnapshot[] timers)
        {
            bits.Write(ref writer, timers.Length, TimerCountBits);
            int last = 0;
            foreach (var timer in timers)
            {
                WriteId(ref bits, ref writer, timer.CampId, ref last);
                bits.Write(ref writer, timer.Kind - CampTimerKind.Standing, TimerKindBits);
                if (timer.Kind == CampTimerKind.Returns) bits.Write(ref writer, timer.ReturnTick, NumberBits);
            }
        }

        private static void WriteReturns(ref BitWriter bits, ref WireWriter writer, HeroReturn[] returns)
        {
            for (int id = EntityIds.FirstHero, next = 0; id < EntityIds.FirstHero + WorldState.SeatCount; id++)
            {
                bool isDead = next < returns.Length && returns[next].HeroId == id;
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

        /// <summary>The values are checked by <see cref="Check"/>, once the whole message is there.</summary>
        public static MatchChange? Read(ref WireReader reader, int tick)
        {
            var bits = new BitReader();
            int? gold = null;
            MatchPhase? phase = null;
            CampTimerSnapshot[]? timers = null;
            HeroReturn[]? returns = null;
            if (bits.Read(ref reader)) gold = bits.Read(ref reader, NumberBits);
            BagSnapshot? bag = null;
            if (bits.Read(ref reader))
            {
                var slots = new ItemId[ItemTable.SlotCount];
                for (int i = 0; i < slots.Length; i++) slots[i] = (ItemId)bits.Read(ref reader, ItemBits);
                bag = new BagSnapshot(slots, bits.Read(ref reader, NumberBits), bits.Read(ref reader, UndoBits));
            }
            if (bits.Read(ref reader))
            {
                var status = (MatchStatus)bits.Read(ref reader, StatusBits);
                Team? holder = bits.Read(ref reader) ? bits.Read(ref reader) ? Team.Red : Team.Blue : (Team?)null;
                phase = new MatchPhase(status, holder, holder.HasValue ? bits.Read(ref reader, RingBits) : 0);
            }
            int last = 0;
            if (bits.Read(ref reader))
            {
                timers = new CampTimerSnapshot[bits.Read(ref reader, TimerCountBits)];
                for (int i = 0; i < timers.Length; i++)
                {
                    int id = ReadId(ref bits, ref reader, ref last);
                    var kind = CampTimerKind.Standing + bits.Read(ref reader, TimerKindBits);
                    timers[i] = new CampTimerSnapshot(id, kind, kind == CampTimerKind.Returns ? bits.Read(ref reader, NumberBits) : 0);
                }
            }
            if (bits.Read(ref reader))
            {
                var dead = new List<HeroReturn>();
                for (int id = EntityIds.FirstHero; id < EntityIds.FirstHero + WorldState.SeatCount; id++)
                    if (bits.Read(ref reader)) dead.Add(new HeroReturn(id, bits.Read(ref reader, NumberBits)));
                returns = dead.ToArray();
            }
            SpecSnapshot[]? specs = null;
            if (bits.Read(ref reader))
            {
                specs = new SpecSnapshot[WorldState.SeatCount];
                for (int i = 0; i < specs.Length; i++) specs[i] = SpecSnapshot.Read(ref bits, ref reader);
            }

            var units = new UnitChange[bits.Read(ref reader, CountBits)];
            last = 0;
            for (int i = 0; i < units.Length; i++)
            {
                int id = ReadId(ref bits, ref reader, ref last);
                bool isNew = bits.Read(ref reader);
                // The kind is part of what a new one says, so its other parts are read after it.
                var parts = isNew ? PartsOf(id) : (UnitParts)bits.Read(ref reader, EntityIds.IsCamp(id) ? 5 : 4);
                units[i] = new UnitChange(UnitSnapshot.Read(ref bits, ref reader, id, tick, isNew, parts), isNew, parts);
            }
            var gone = new int[bits.Read(ref reader, CountBits)];
            last = 0;
            for (int i = 0; i < gone.Length; i++) gone[i] = ReadId(ref bits, ref reader, ref last);
            if (!bits.IsRestEmpty) reader.Fail();
            return reader.Failed ? null : new MatchChange(gold, bag, phase, timers, returns, specs, units, gone);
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
