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

        /// <summary>
        /// Every hero as he is before his choice, and with each of his specs: some of them have less health. Without Vex the Executioner: Vex has no kit, and the
        /// number of -12% health was never measured. T-122 left it open on purpose, and the ticket that builds Vex must close it.
        /// </summary>
        private static readonly (HeroStats Hero, SpecId Spec)[] Foes = StatTable.Heroes.Select(h => (h, SpecId.None))
            .Concat(SpecTable.All.Where(s => s.Id != SpecId.Executioner).Select(s => (s.Hero, s.Id))).ToArray();

        /// <summary>What Hundred Fists does to a hero without items, all of it before he can do anything.</summary>
        private static int Fists(IReadOnlyList<ItemId> items, int level, StatSheet theirs, int blockBonusBp)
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
            StatSheet his = new(StatTable.Jinwoo, level, stats);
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
                int plainBp = StatTable.FullBp + change.AttackerBp + more.AttackerBp, bp = plainBp + (change.IgnoresBlockBonus ? 0 : blockBonusBp);
                all += more.IsMoreApart
                    ? StatFormulas.Damage(amount, HitKind.Physical, his, theirs, bp) + StatFormulas.Damage(more.MoreDamage, HitKind.Physical, his, theirs, plainBp)
                    : StatFormulas.Damage(amount + more.MoreDamage, HitKind.Physical, his, theirs, bp);
                SpecRules.After(spec, killer, target);
                PassiveRules.After(hit, buyer, plain);
            }
            return all;
        }

        private static int MostBlockBonus => JinwooKit.Hero.W!.Guard!.Value.MaxBonusBp;

        /// <summary>Not even with Counterweight and Ambusher's Knife together, right after a perfect block (T-122).</summary>
        [Theory]
        [InlineData(4, 210)]
        [InlineData(5, 252)]
        public void Not_with_any_items(int count, int sets)
        {
            var damage = ItemTable.All.Where(i => i.Kind == ItemKind.Full && i.Of(StatKind.AttackDamage) > 0).Select(i => i.Id).ToArray();
            var all = Choose(damage, count).ToArray();
            Assert.Equal(sets, all.Length);
            int least = int.MaxValue;
            string worst = "";
            foreach (var (hero, spec) in Foes)
            {
                var foe = Bare(hero, spec, Level);
                foreach (var items in all)
                {
                    int left = foe[StatKind.Health] - Fists(items, Level, foe, MostBlockBonus);
                    if (left < least) (least, worst) = (left, $"{hero.Name} {spec}, {string.Join(", ", items)}");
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
                    foreach (var (hero, spec) in Foes)
                    {
                        var foe = Bare(hero, spec, level - 1);
                        for (int count = 0; count <= Math.Min(list.Count, level / 2 + 1); count++)
                            Assert.InRange(Fists(list.Take(count).ToArray(), level, foe, MostBlockBonus), 1, foe[StatKind.Health] - 1);
                    }
        }

        private static StatSheet Bare(HeroStats hero, SpecId spec, int level) =>
            new(hero, level, spec == SpecId.None ? Array.Empty<StatStack>() : new StatStack[] { new(SpecTable.Of(spec).Stats) });

        private static IEnumerable<ItemId[]> Choose(ItemId[] from, int count, int start = 0)
        {
            if (count == 0) { yield return Array.Empty<ItemId>(); yield break; }
            for (int i = start; i <= from.Length - count; i++)
                foreach (var rest in Choose(from, count - 1, i + 1)) yield return rest.Prepend(from[i]).ToArray();
        }
    }
}
