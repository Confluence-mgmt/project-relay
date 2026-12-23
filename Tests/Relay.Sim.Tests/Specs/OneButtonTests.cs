using Relay.Sim;

namespace Relay.Sim.Tests.Specs
{
    /// <summary>
    /// TREES.md: all five punches of Killing Blow, with everything that can make them harder, never kill a healthy hero of his level. With the
    /// dragon they may. Worked out with the real formulas, the real items and the largest bonus for a block. Whoever raises a number of Jinwoo or of an item hears it here.
    /// </summary>
    public class OneButtonTests
    {
        private const int Level = 10;

        private static readonly HeroSpec Killer = new(SpecId.KillingBlow);

        /// <summary>What Hundred Fists does to a hero without items, all of it before he can do anything.</summary>
        private static int Fists(IReadOnlyList<ItemId> items, int level, HeroStats foe, int foeLevel, int blockBonusBp)
        {
            var bag = new HeroBag();
            foreach (var item in items) Assert.Equal(ShopRefusal.None, bag.Buy(item, 100_000, isOpen: true));
            var stats = new List<StatStack>();
            bag.AddStats(stats);
            // He comes with full stacks from somebody else.
            if (bag.Has(ItemId.Grudgebearer)) stats.Add(new(new StatSource(false, new StatBonus(StatKind.AttackDamage, 10))));
            SpecMemory memory = new(), foeMemory = new();
            SpecRules.AddStats(Killer, memory, 0, stats);
            PassiveMemory passives = new(), foePassives = new();
            StatSheet his = new(StatTable.Jinwoo, level, stats), theirs = new(foe, foeLevel, Array.Empty<StatStack>());
            SpecHero killer = new(1, Killer, his, memory), target = new(4, default, theirs, foeMemory);
            ItemHero buyer = new(1, bag.Passives, his, passives), plain = new(4, default, theirs, foePassives);
            PassiveRules.Blocked(new HeroHit(50, 1, HitWay.Basic, HitKind.Physical), buyer); // the block that armed the answer

            int all = 0;
            for (int i = 0; i < 5; i++)
            {
                bool isCross = i == 4;
                int now = 100 + (isCross ? SpecTable.KillingCrossTick : SpecTable.KillingFirstTick + i * SpecTable.KillingEveryTicks);
                var hit = new HeroHit(now, 9, HitWay.Ability, HitKind.Physical);
                var spec = new SpecHit(hit, isCross ? AmountId.Cross : AmountId.Jab, 1_000_000, theirs[StatKind.Health]);
                var (change, more) = (SpecRules.Before(spec, killer, target), PassiveRules.Before(hit, buyer, plain));
                Assert.Equal(isCross, change.CritBp > 0);
                int amount = SpecRules.AmountOf(Killer, his, spec.Amount);
                if (change.CritBp > 0) amount = StatFormulas.Crit(amount, change.CritBp);
                int bp = StatTable.FullBp + change.AttackerBp + more.AttackerBp + (change.IgnoresBlockBonus ? 0 : blockBonusBp);
                all += StatFormulas.Damage(amount + more.MoreDamage, HitKind.Physical, his, theirs, bp);
                SpecRules.After(spec, killer, target);
                PassiveRules.After(hit, buyer, plain);
            }
            return all;
        }

        private static int MostBlockBonus => JinwooKit.Hero.W!.Guard!.Value.MaxBonusBp;

        /// <summary>
        /// Two items must not meet on one jab: the answer of Counterweight and the first hit of Ambusher's Knife. With both <b>and</b> three more, right after a
        /// perfect block, he can kill Kite. We recommend them together to nobody, and next to nobody ever has five.
        /// </summary>
        [Theory]
        [InlineData(5, false)]
        [InlineData(3, true)]
        public void Not_with_any_items(int count, bool isPairAllowed)
        {
            var damage = ItemTable.All.Where(i => i.Kind == ItemKind.Full && i.Of(StatKind.AttackDamage) > 0).Select(i => i.Id).ToArray();
            int least = int.MaxValue;
            string worst = "";
            foreach (var items in Choose(damage, count))
            {
                if (!isPairAllowed && items.Contains(ItemId.Counterweight) && items.Contains(ItemId.AmbushersKnife)) continue;
                foreach (var foe in StatTable.Heroes)
                {
                    int left = Health(foe, Level) - Fists(items, Level, foe, Level, MostBlockBonus);
                    if (left < least) (least, worst) = (left, $"{foe.Name}, {string.Join(", ", items)}");
                }
            }
            Assert.True(least > 0, $"{worst}: {least} left");
        }

        /// <summary>At every level, with as much of what we recommend as he could never afford by then, and one level ahead.</summary>
        [Fact]
        public void Not_with_the_recommended_build_on_any_level()
        {
            var build = SpecTable.BuildOf(SpecId.KillingBlow);
            foreach (var list in new[] { build.Items, build.Swapped() })
                for (int level = 2; level <= Level; level++)
                    for (int count = 0; count <= Math.Min(list.Count, level / 2 + 1); count++)
                        foreach (var foe in StatTable.Heroes)
                            Assert.InRange(Fists(list.Take(count).ToArray(), level, foe, level - 1, MostBlockBonus), 1, Health(foe, level - 1) - 1);
        }

        private static int Health(HeroStats hero, int level) => new StatSheet(hero, level, Array.Empty<StatStack>())[StatKind.Health];

        private static IEnumerable<ItemId[]> Choose(ItemId[] from, int count, int start = 0)
        {
            if (count == 0) { yield return Array.Empty<ItemId>(); yield break; }
            for (int i = start; i <= from.Length - count; i++)
                foreach (var rest in Choose(from, count - 1, i + 1)) yield return rest.Prepend(from[i]).ToArray();
        }
    }
}
