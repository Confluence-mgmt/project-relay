using System;
using System.Collections.Generic;
using System.Linq;
using Relay.Sim;

namespace Relay.Protocol
{
    /// <summary>What a player owns and has spent (<see cref="HeroBag"/>). For him alone: what he spent and earned is his gold, and that is a secret.</summary>
    public sealed class BagSnapshot : IEquatable<BagSnapshot>
    {
        /// <summary>More than this many purchases to take back are told as this many.</summary>
        public const int MostUndo = 255;

        public static readonly BagSnapshot Empty = new BagSnapshot(new ItemId[ItemTable.SlotCount], 0, 0);

        public BagSnapshot(IReadOnlyList<ItemId> slots, int spentGold, int undoCount) => (Slots, SpentGold, UndoCount) = (slots.ToArray(), spentGold, undoCount);

        /// <summary>As <see cref="HeroBag.Slots"/>, always all of them.</summary>
        public IReadOnlyList<ItemId> Slots { get; }

        public int SpentGold { get; }
        public int UndoCount { get; }

        public static BagSnapshot From(HeroBag bag) => new BagSnapshot(bag.Slots, bag.SpentGold, Math.Min(MostUndo, bag.UndoCount));

        public bool Equals(BagSnapshot? other) => other != null && SpentGold == other.SpentGold && UndoCount == other.UndoCount && Slots.SequenceEqual(other.Slots);
        public override bool Equals(object? other) => Equals(other as BagSnapshot);
        public override int GetHashCode() => SpentGold;

        internal MessageRefusal Check() =>
            Slots.Count != ItemTable.SlotCount ? MessageRefusal.BadCount
            : !AreItems(Slots) ? MessageRefusal.UnknownEnum
            : SpentGold < 0 || SpentGold > MatchSnapshot.MaxNumber || UndoCount < 0 || UndoCount > MostUndo ? MessageRefusal.OutOfRange : MessageRefusal.None;

        internal static bool AreItems(IReadOnlyList<ItemId> slots) => slots.All(i => i == ItemId.None || ItemTable.Exists(i));
    }
}
