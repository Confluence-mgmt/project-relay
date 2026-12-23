using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>One thing in the shop. Never changes, so all heroes share it.</summary>
    public sealed class ItemDef
    {
        private readonly ItemId[] _parts;

        internal ItemDef(ItemId id, string name, ItemKind kind, int price, ItemRole role, ItemPassive passive, ItemId[] parts, params StatBonus[] stats)
        {
            Id = id;
            Name = name;
            Kind = kind;
            Price = price;
            Role = role;
            Passive = passive;
            _parts = parts;
            Stats = new StatSource(isItem: true, stats);
        }

        public ItemId Id { get; }
        public string Name { get; }
        public ItemKind Kind { get; }

        /// <summary>For someone who owns none of its parts.</summary>
        public int Price { get; }

        /// <summary>What is left to pay when all of its parts are there. For a plain part all of it.</summary>
        public int CombinePrice
        {
            get
            {
                int price = Price;
                foreach (var part in _parts) price -= ItemTable.Of(part).Price;
                return price;
            }
        }

        public ItemRole Role { get; }
        public ItemPassive Passive { get; }

        /// <summary>What it is built from, none for a plain part. They may have parts themselves, and one can be in it twice.</summary>
        public IReadOnlyList<ItemId> Parts => _parts;

        /// <summary>For the sheet of its owner.</summary>
        public StatSource Stats { get; }

        /// <summary>Boots and the part of them. They have their own slot, and nobody wears two.</summary>
        public bool IsForFeet => Kind == ItemKind.Boots || Id == ItemId.Sandals;

        /// <summary>What it adds to one stat.</summary>
        public int Of(StatKind stat)
        {
            int sum = 0;
            foreach (var bonus in Stats.Bonuses) if (bonus.Stat == stat) sum += bonus.Amount;
            return sum;
        }

        /// <summary>Whether its owner gets health back with it, or gives it. Then a healing cut is an answer.</summary>
        public bool Heals => Kind == ItemKind.Full && (Of(StatKind.Lifesteal) > 0 || Of(StatKind.HealPower) > 0 || Passive == ItemPassive.SlowBlood);
    }

    /// <summary>When the shop suggests another order of a build. Plain counts of what the other team was last seen with.</summary>
    public enum SwapWhen
    {
        Never = 0,

        /// <summary>Two of them with <see cref="ItemTable.MuchArmor"/> or more from items.</summary>
        TwoWearArmor = 1,

        /// <summary>One of them with an item or a spec that heals.</summary>
        OneHeals = 2,

        /// <summary>One of them lives from ability power.</summary>
        OneIsMage = 3,

        /// <summary>One of them lives from ability power, and none of them heals.</summary>
        OneIsMageAndNoneHeals = 4,

        /// <summary>No count can say it: someone always jumps on her. The shop shows it, and does not suggest it.</summary>
        OnlyHeKnows = 5,
    }

    /// <summary>What to buy for one hero with one spec, first to last.</summary>
    public sealed class ItemBuild
    {
        private readonly ItemId[] _items;

        internal ItemBuild(HeroStats hero, string spec, SwapWhen swapWhen, ItemId swapItem, int swapPlace, params ItemId[] items)
        {
            Hero = hero;
            Spec = spec;
            SwapWhen = swapWhen;
            SwapItem = swapItem;
            SwapPlace = swapPlace;
            _items = items;
        }

        public HeroStats Hero { get; }
        public string Spec { get; }
        public IReadOnlyList<ItemId> Items => _items;
        public SwapWhen SwapWhen { get; }

        /// <summary>What comes earlier then. <see cref="ItemId.None"/> without a swap.</summary>
        public ItemId SwapItem { get; }

        /// <summary>1 is first.</summary>
        public int SwapPlace { get; }

        /// <summary>The build with its swap: that item moves to its place, all others keep their order.</summary>
        public IReadOnlyList<ItemId> Swapped()
        {
            var items = new List<ItemId>(_items);
            if (SwapWhen == SwapWhen.Never) return items;
            if (!items.Remove(SwapItem)) throw new InvalidOperationException($"{SwapItem} is not in the build.");
            items.Insert(SwapPlace - 1, SwapItem);
            return items;
        }
    }
}
