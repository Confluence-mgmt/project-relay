using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// All the stats of a hero at one moment: his level, items, stacks and spec put together. It is made anew when one of them changes, and
    /// never changes itself.
    /// <para>First everything of one kind is added up, then the shares are, then each stat is worked out in one go and rounded <b>down once</b>.
    /// So it cannot matter in which order things were bought or stacked.</para>
    /// </summary>
    public sealed class StatSheet
    {
        private const int Hundred = 100;

        private readonly int[] _total = new int[StatTable.StatCount];
        private readonly int[] _bonus = new int[StatTable.StatCount];
        private readonly int[] _fromItems = new int[StatTable.StatCount];

        /// <param name="level">1 to <see cref="StatTable.MostLevel"/>.</param>
        /// <param name="sources">Items, stacks and specs in any order.</param>
        public StatSheet(HeroStats hero, int level, IReadOnlyList<StatStack> sources)
        {
            Hero = hero ?? throw new ArgumentNullException(nameof(hero));
            Level = LevelRules.Checked(level);
            if (sources == null) throw new ArgumentNullException(nameof(sources));

            var sums = new Sums[StatTable.StatCount];
            for (int i = 0; i < sources.Count; i++)
            {
                var stack = sources[i];
                if (stack.Source == null) throw new ArgumentException("A stack has no source.", nameof(sources));
                foreach (var bonus in stack.Source.Bonuses) sums[(int)bonus.Stat].Add(bonus, stack.Source.IsItem, stack.Count);
            }
            for (int i = 0; i < _total.Length; i++)
            {
                var stat = (StatKind)i;
                long level100 = hero.Of(stat).HundredthsAt(level);
                _total[i] = Limited(stat, sums[i].Total(level100));
                _bonus[i] = Math.Max(0, _total[i] - Limited(stat, level100 / Hundred));
                _fromItems[i] = (int)Math.Max(0, Math.Min(StatTable.Most, sums[i].FromItems));
            }
        }

        public HeroStats Hero { get; }
        public int Level { get; }

        public int this[StatKind stat] => _total[(int)stat];

        /// <summary>What does not come from the level: items, stacks and specs. The AD that abilities gain from.</summary>
        public int Bonus(StatKind stat) => _bonus[(int)stat];

        /// <summary>What comes from items alone, with what the spec makes of it.</summary>
        public int FromItems(StatKind stat) => _fromItems[(int)stat];

        /// <summary>The damage of a basic before the target's defence: all of the AD.</summary>
        public int Basic => Math.Max(1, this[StatKind.AttackDamage]);

        /// <summary>What an ability does, heals or shields before the target's defence. Rounded down once.</summary>
        public int AmountOf(AbilityAmount ability)
        {
            int stat = ability.With switch
            {
                ScalesWith.Nothing => 0,
                ScalesWith.BonusAttackDamage => Bonus(StatKind.AttackDamage),
                ScalesWith.AbilityPower => this[StatKind.AbilityPower],
                ScalesWith.HealthFromItems => FromItems(StatKind.Health),
                _ => throw new ArgumentOutOfRangeException(nameof(ability)),
            };
            return StatFormulas.BeforeDefence(ability.First, LevelRules.AbilityBp(Level, ability.Slot == AbilitySlot.R), stat, ability.ShareBp);
        }

        // Lowest and highest value of each stat. The shares of 100% are real ends: more than all of the armor cannot be ignored.
        private static int Limited(StatKind stat, long value)
        {
            long least = 0, most = StatTable.Most;
            switch (stat)
            {
                case StatKind.Health: least = 1; break;
                case StatKind.AttackSpeed: least = StatTable.LeastAttackSpeedBp; break;
                case StatKind.CritChance:
                case StatKind.ArmorPenetration:
                case StatKind.MagicPenetration:
                case StatKind.Tenacity: most = StatTable.FullBp; break;
            }
            return (int)Math.Max(least, Math.Min(most, value));
        }

        /// <summary>Everything that was found for one stat. Only sums, so the order is gone.</summary>
        private struct Sums
        {
            private long _items, _others, _ofLevelBp, _ofItemsBp, _ofAllBp;

            public void Add(StatBonus bonus, bool isItem, int count)
            {
                // Twice a whole number is a long at most, so only a list of billions of sources could be too much, and that one throws.
                long amount = checked((long)bonus.Amount * count);
                switch (bonus.Kind)
                {
                    case StatBonusKind.OfLevel: _ofLevelBp = checked(_ofLevelBp + amount); break;
                    case StatBonusKind.OfItems: _ofItemsBp = checked(_ofItemsBp + amount); break;
                    case StatBonusKind.OfAll: _ofAllBp = checked(_ofAllBp + amount); break;
                    default:
                        if (isItem) _items = checked(_items + amount);
                        else _others = checked(_others + amount);
                        break;
                }
            }

            public readonly long FromItems => Down(Amount(_items) * Share(_ofItemsBp), StatTable.FullBp);

            /// <summary>At most 3.4 * 10^18, a third of what a long holds.</summary>
            public readonly long Total(long level100)
            {
                long parts = level100 * Share(_ofLevelBp) + Hundred * Amount(_items) * Share(_ofItemsBp) + Hundred * Amount(_others) * StatTable.FullBp;
                return Down(parts * Share(_ofAllBp), (long)Hundred * StatTable.FullBp * StatTable.FullBp);
            }

            private static long Amount(long sum) => Math.Max(-StatTable.Most, Math.Min(StatTable.Most, sum));

            private static long Share(long moreBp) => Math.Max(0, Math.Min(StatTable.MostBp, StatTable.FullBp + Math.Min(moreBp, StatTable.MostBp)));

            // Down also below zero, where a division alone goes up.
            private static long Down(long value, long divisor) => value / divisor - (value % divisor < 0 ? 1 : 0);
        }
    }
}
