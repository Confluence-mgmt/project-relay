using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>Why the shop did not do it. The numbers will go into messages: add new ones at the end.</summary>
    public enum ShopRefusal
    {
        /// <summary>It was done.</summary>
        None = 0,

        /// <summary>Alive and not in the own fountain.</summary>
        NotAtHome = 1,
        TooLittleGold = 2,
        SlotsFull = 3,

        /// <summary>The same full item, or Sandals, a second time.</summary>
        AlreadyOwned = 4,

        /// <summary>Other boots. They have to be sold first.</summary>
        HasBoots = 5,

        /// <summary>No such item, or nothing in that slot.</summary>
        NothingThere = 6,
        NothingToUndo = 7,
    }

    /// <summary>
    /// What a hero has bought, and the shop's rules for it (docs/design/ITEMS.md, "The shop"). One for each hero, for a whole match.
    /// <para>It never holds gold. It knows what was <b>spent</b>, and whoever asks brings what was <b>earned</b>. So the bounty and everything
    /// else that counts earned gold does not notice the shop, and gold cannot come from nowhere.</para>
    /// </summary>
    public sealed class HeroBag
    {
        private ItemId[] _slots = new ItemId[ItemTable.SlotCount];

        // Everything as it was before each purchase and sale that can still be taken back, the latest last.
        private Before[] _undo = Array.Empty<Before>();

        /// <summary>Purchases minus sales, at the prices of that moment.</summary>
        public int SpentGold { get; private set; }

        /// <summary>By slot. The first is for the feet (<see cref="ItemTable.BootsSlot"/>). Selling leaves a hole, so nothing moves under a click.</summary>
        public IReadOnlyList<ItemId> Slots => _slots;

        public int UndoCount => _undo.Length;

        public bool IsEmpty => Array.TrueForAll(_slots, s => s == ItemId.None);

        public HeroBag() { }

        /// <summary>For a client, which is told both. It cannot take anything back by itself.</summary>
        public HeroBag(IReadOnlyList<ItemId> slots, int spentGold)
        {
            if (slots == null || slots.Count != ItemTable.SlotCount) throw new ArgumentException($"A bag has {ItemTable.SlotCount} slots.", nameof(slots));
            for (int i = 0; i < _slots.Length; i++) _slots[i] = slots[i];
            SpentGold = spentGold;
        }

        /// <summary>What he can spend.</summary>
        /// <param name="earnedGold">Everything he was ever paid, without the gold he starts with.</param>
        public int PocketGold(int earnedGold)
        {
            if (earnedGold < 0) throw new ArgumentOutOfRangeException(nameof(earnedGold));
            return ItemTable.StartGold + earnedGold - SpentGold;
        }

        /// <summary>Whether he can buy, sell and take back now. Looking is always possible.</summary>
        public static bool IsOpen(bool isAlive, Vec2 place, Vec2 ownFountain) =>
            !isAlive || Ranges.InRange(place, ownFountain, ItemTable.ShopRadiusMm);

        public bool Has(ItemId item) => item != ItemId.None && Array.IndexOf(_slots, item) >= 0;

        public PassiveSet Passives
        {
            get
            {
                var all = new PassiveSet();
                foreach (var item in _slots) if (item != ItemId.None) all = all.With(ItemTable.Of(item).Passive);
                return all;
            }
        }

        /// <summary>Everything he owns, for <see cref="StatSheet"/>.</summary>
        public void AddStats(List<StatStack> to)
        {
            if (to == null) throw new ArgumentNullException(nameof(to));
            foreach (var item in _slots) if (item != ItemId.None) to.Add(new StatStack(ItemTable.Of(item).Stats));
        }

        /// <summary>What it costs him now: without the parts that he already has, and without the parts of those that he does not have.</summary>
        public int PriceNow(ItemId item)
        {
            var def = ItemTable.Of(item);
            int price = def.Price;
            foreach (int slot in OwnedParts(def)) price -= ItemTable.Of(_slots[slot]).Price;
            return price;
        }

        /// <summary>What a sale of it pays.</summary>
        public static int SalePrice(ItemId item) => (int)((long)ItemTable.Of(item).Price * ItemTable.SaleBp / StatTable.FullBp);

        /// <summary>What would stand in the way, if gold and place did not.</summary>
        internal ShopRefusal Fits(ItemId item) => Fits(ItemTable.Of(item), out _);

        /// <summary>
        /// Buys it, or builds it from what he has. What is missing of its parts is paid with it, so they need no slot. When there is more than
        /// one reason against it, the one that gold would not cure comes first.
        /// </summary>
        public ShopRefusal Buy(ItemId item, int earnedGold, bool isOpen)
        {
            int gold = PocketGold(earnedGold);
            if (!ItemTable.Exists(item)) return ShopRefusal.NothingThere;
            if (!isOpen) return ShopRefusal.NotAtHome;
            var def = ItemTable.Of(item);
            var refusal = Fits(def, out int place);
            if (refusal != ShopRefusal.None) return refusal;
            int price = PriceNow(item);
            if (price > gold) return ShopRefusal.TooLittleGold;

            var slots = Remember();
            foreach (int part in OwnedParts(def)) slots[part] = ItemId.None;
            slots[place] = item;
            _slots = slots;
            SpentGold += price;
            return ShopRefusal.None;
        }

        public ShopRefusal Sell(int slot, bool isOpen)
        {
            if (slot < 0 || slot >= _slots.Length || _slots[slot] == ItemId.None) return ShopRefusal.NothingThere;
            if (!isOpen) return ShopRefusal.NotAtHome;
            int price = SalePrice(_slots[slot]);
            var slots = Remember();
            slots[slot] = ItemId.None;
            _slots = slots;
            SpentGold -= price;
            return ShopRefusal.None;
        }

        /// <summary>
        /// Takes back the last purchase or sale for exactly what was paid. He always has the gold for that: whatever he bought with the money of a
        /// sale is taken back before the sale.
        /// </summary>
        public ShopRefusal Undo(bool isOpen)
        {
            if (!isOpen) return ShopRefusal.NotAtHome;
            if (_undo.Length == 0) return ShopRefusal.NothingToUndo;
            Before last = _undo[_undo.Length - 1];
            _undo = _undo.AsSpan(0, _undo.Length - 1).ToArray();
            _slots = last.Slots;
            SpentGold = last.SpentGold;
            return ShopRefusal.None;
        }

        /// <summary>
        /// Everything is bought for good. When he leaves the fountain, returns to life, is hurt, casts or attacks: from then on he may have had
        /// something of it.
        /// </summary>
        public void EndUndo() => _undo = Array.Empty<Before>();

        /// <param name="place">Where it goes: the slot of its first part, or the first free one.</param>
        private ShopRefusal Fits(ItemDef def, out int place)
        {
            place = -1;
            if (def.IsForFeet)
            {
                place = ItemTable.BootsSlot;
                ItemId worn = _slots[place];
                if (worn == def.Id) return ShopRefusal.AlreadyOwned;
                return worn == ItemId.None || worn == ItemId.Sandals ? ShopRefusal.None : ShopRefusal.HasBoots;
            }
            if (def.Kind == ItemKind.Full && Has(def.Id)) return ShopRefusal.AlreadyOwned;

            var parts = OwnedParts(def);
            place = parts.Count > 0 ? parts[0] : Array.IndexOf(_slots, ItemId.None, ItemTable.BootsSlot + 1);
            return place < 0 ? ShopRefusal.SlotsFull : ShopRefusal.None;
        }

        /// <summary>
        /// The slots whose parts would go into it, the lowest first. Each slot once, also for an item with the same part twice. A finished part counts before
        /// the parts of a part, so he never pays for something that he has.
        /// </summary>
        private List<int> OwnedParts(ItemDef def)
        {
            var slots = new List<int>();
            Collect(def);
            slots.Sort();
            return slots;

            void Collect(ItemDef whole)
            {
                var missing = new List<ItemId>();
                foreach (var part in whole.Parts)
                {
                    int slot = Array.FindIndex(_slots, s => s == part);
                    while (slot >= 0 && slots.Contains(slot)) slot = Array.FindIndex(_slots, slot + 1, s => s == part);
                    if (slot >= 0) slots.Add(slot);
                    else missing.Add(part);
                }
                foreach (var part in missing) Collect(ItemTable.Of(part));
            }
        }

        /// <summary>What he still has to buy or build for it, in the order of its parts. Without what is missing of those.</summary>
        internal List<ItemId> MissingParts(ItemId item)
        {
            var left = new List<ItemId>(_slots);
            var missing = new List<ItemId>();
            foreach (var part in ItemTable.Of(item).Parts) if (!left.Remove(part)) missing.Add(part);
            return missing;
        }

        /// <returns>A copy of the slots to change. The old ones belong to the memory now.</returns>
        private ItemId[] Remember()
        {
            var undo = new Before[_undo.Length + 1];
            _undo.CopyTo(undo, 0);
            undo[_undo.Length] = new Before(_slots, SpentGold);
            _undo = undo;
            return (ItemId[])_slots.Clone();
        }

        public HeroBag Clone()
        {
            var clone = (HeroBag)MemberwiseClone();
            clone._slots = (ItemId[])_slots.Clone();
            clone._undo = Array.ConvertAll(_undo, b => new Before((ItemId[])b.Slots.Clone(), b.SpentGold));
            return clone;
        }

        public void WriteTo(StateHasher hasher)
        {
            Write(hasher, _slots, SpentGold);
            hasher.AddLength(_undo.Length);
            foreach (var before in _undo) Write(hasher, before.Slots, before.SpentGold);
        }

        private static void Write(StateHasher hasher, ItemId[] slots, int spentGold)
        {
            hasher.AddLength(slots.Length);
            foreach (var item in slots) hasher.Add((int)item);
            hasher.Add(spentGold);
        }

        private readonly struct Before
        {
            public Before(ItemId[] slots, int spentGold) => (Slots, SpentGold) = (slots, spentGold);

            public ItemId[] Slots { get; }
            public int SpentGold { get; }
        }
    }
}
