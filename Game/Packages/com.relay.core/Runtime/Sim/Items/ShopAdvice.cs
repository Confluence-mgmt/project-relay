using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>What the one key buys next.</summary>
    public readonly struct NextPurchase
    {
        internal NextPurchase(ItemId item, int price, ItemId goal) => (Item, Price, Goal) = (item, price, goal);

        /// <summary>What a press buys, as soon as he has <see cref="Price"/>.</summary>
        public ItemId Item { get; }

        public int Price { get; }

        /// <summary>What it is for. The same as <see cref="Item"/> when that is no part.</summary>
        public ItemId Goal { get; }
    }

    /// <summary>One of the other team, as his items were when he was last seen. Never with what they are now: that would betray a trip home.</summary>
    public readonly struct EnemyLook
    {
        /// <param name="items">As last seen, empty slots and all.</param>
        /// <param name="specHeals">Whether his spec heals, if it is known.</param>
        public EnemyLook(HeroStats hero, IReadOnlyList<ItemId> items, bool specHeals = false)
        {
            if (hero == null) throw new ArgumentNullException(nameof(hero));
            if (items == null) throw new ArgumentNullException(nameof(items));
            ArmorFromItems = 0;
            Heals = specHeals;
            IsMage = false;
            foreach (var amount in hero.Abilities) IsMage |= amount.With == ScalesWith.AbilityPower;
            foreach (var id in items)
            {
                if (id == ItemId.None) continue;
                var item = ItemTable.Of(id);
                ArmorFromItems += item.Of(StatKind.Armor);
                Heals |= item.Heals;
            }
        }

        public int ArmorFromItems { get; }
        public bool Heals { get; }
        public bool IsMage { get; }
    }

    /// <summary>What the shop recommends (docs/design/ITEMS.md, "What to buy"). It only suggests. Whoever buys calls <see cref="HeroBag.Buy"/>.</summary>
    public static class ShopAdvice
    {
        /// <summary>
        /// The next step towards the first goal that he does not have and that still fits: the largest thing on the way to it that his gold is enough for. When it
        /// is enough for nothing, the first plain part that is missing. When that has no room, he saves for the whole.
        /// </summary>
        /// <param name="goals">The items of a build, or <see cref="ItemBuild.Swapped"/>, or <see cref="BeforeTheSpec"/>.</param>
        /// <returns>Null when nothing is left to buy.</returns>
        public static NextPurchase? Next(HeroBag bag, int earnedGold, IReadOnlyList<ItemId> goals)
        {
            if (bag == null) throw new ArgumentNullException(nameof(bag));
            if (goals == null) throw new ArgumentNullException(nameof(goals));
            int gold = bag.PocketGold(earnedGold);
            foreach (var goal in goals)
            {
                if (bag.Has(goal) || bag.Fits(goal) != ShopRefusal.None) continue;
                int price = bag.PriceNow(goal);
                if (price <= gold) return new NextPurchase(goal, price, goal);

                var step = Affordable(bag, goal, gold) ?? FirstPart(bag, goal);
                return new NextPurchase(step ?? goal, bag.PriceNow(step ?? goal), goal);
            }
            return null;
        }

        /// <summary>Of what is missing for it, the first that he can pay now. A whole part before the parts of it.</summary>
        private static ItemId? Affordable(HeroBag bag, ItemId whole, int gold)
        {
            foreach (var part in bag.MissingParts(whole))
            {
                if (bag.Fits(part) == ShopRefusal.None && bag.PriceNow(part) <= gold) return part;
                if (Affordable(bag, part, gold) is ItemId smaller) return smaller;
            }
            return null;
        }

        /// <summary>What to save for: the first thing that is missing and that nothing else has to come before. Null when only putting together is left, or no slot.</summary>
        private static ItemId? FirstPart(HeroBag bag, ItemId whole)
        {
            foreach (var part in bag.MissingParts(whole))
            {
                var first = FirstPart(bag, part) ?? part;
                if (bag.Fits(first) == ShopRefusal.None) return first;
            }
            return null;
        }

        /// <summary>
        /// Until he has a spec: a part that the first items of both specs are made of, and Sandals, which every build needs. So neither purchase
        /// is wrong, whatever he chooses at 2:00.
        /// </summary>
        public static IReadOnlyList<ItemId> BeforeTheSpec(HeroStats hero)
        {
            IReadOnlyList<ItemId>? left = null;
            foreach (var build in ItemTable.Builds)
            {
                if (build.Hero != hero) continue;
                var parts = PlainParts(FirstFull(build));
                if (left == null)
                {
                    left = parts;
                    continue;
                }
                foreach (var part in left)
                    foreach (var other in parts)
                        if (part == other) return new[] { part, ItemId.Sandals };
            }
            throw new ArgumentException("No part fits both builds of this hero.", nameof(hero));
        }

        /// <summary>
<<<<<<< HEAD
        /// What the one key buys. His very first part is one that both of his specs need (<see cref="BeforeTheSpec"/>). After that it is the build of
        /// his spec, and as long as he has none, that of his left one.
=======
        /// What the one key buys: as long as nobody has a spec, the build of his left one. It begins with Sandals, which the other one needs too.
>>>>>>> origin/claude/train-3
        /// </summary>
        /// <param name="isSwapped">Whether he took the order that was suggested to him.</param>
        public static NextPurchase? NextFor(HeroStats hero, HeroBag bag, int earnedGold, bool isSwapped = false, SpecId spec = SpecId.None)
        {
            if (bag == null) throw new ArgumentNullException(nameof(bag));
<<<<<<< HEAD
            var next = Next(bag, earnedGold, isSwapped ? BuildOf(hero, spec).Swapped() : BuildOf(hero, spec).Items);
            if (bag.SpentGold != 0 || !bag.IsEmpty || !(next is NextPurchase first) || first.Item == first.Goal) return next;
            ItemId part = BeforeTheSpec(hero)[0];
            return new NextPurchase(part, ItemTable.Of(part).Price, first.Goal);
=======
            return Next(bag, earnedGold, isSwapped ? BuildOf(hero).Swapped() : BuildOf(hero).Items);
>>>>>>> origin/claude/train-3
        }

        /// <summary>The build of his spec. Before he has one, that of his left one.</summary>
        public static ItemBuild BuildOf(HeroStats hero, SpecId spec = SpecId.None)
        {
            if (spec != SpecId.None) return SpecTable.BuildOf(spec);
            foreach (var build in ItemTable.Builds)
                if (build.Hero == hero) return build;
            throw new ArgumentException("Nothing is recommended for this hero.", nameof(hero));
        }

        // The boots come before it.
        private static ItemId FirstFull(ItemBuild build)
        {
            foreach (var item in build.Items) if (ItemTable.Of(item).Kind == ItemKind.Full) return item;
            throw new ArgumentException("A build without a full item.", nameof(build));
        }

        /// <summary>All that it is made of in the end.</summary>
        private static List<ItemId> PlainParts(ItemId item)
        {
            var plain = new List<ItemId>();
            foreach (var part in ItemTable.Of(item).Parts)
                if (ItemTable.Of(part).Kind == ItemKind.Part) plain.Add(part);
                else plain.AddRange(PlainParts(part));
            return plain;
        }

        /// <summary>Whether the shop should show its small arrow: what they have calls for <see cref="ItemBuild.Swapped"/>. Never done alone.</summary>
        public static bool SuggestsSwap(ItemBuild build, IReadOnlyList<EnemyLook> enemies)
        {
            if (build == null) throw new ArgumentNullException(nameof(build));
            if (enemies == null) throw new ArgumentNullException(nameof(enemies));
            int armored = 0, healers = 0, mages = 0;
            foreach (var enemy in enemies)
            {
                if (enemy.ArmorFromItems >= ItemTable.MuchArmor) armored++;
                if (enemy.Heals) healers++;
                if (enemy.IsMage) mages++;
            }
            return build.SwapWhen switch
            {
                SwapWhen.TwoWearArmor => armored >= 2,
                SwapWhen.OneHeals => healers >= 1,
                SwapWhen.OneIsMage => mages >= 1,
                SwapWhen.OneIsMageAndNoneHeals => mages >= 1 && healers == 0,
                _ => false,
            };
        }
    }
}
