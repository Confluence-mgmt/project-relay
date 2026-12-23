using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>A stat at level 1 and what each level adds, both in hundredths, so that a quarter of a point is possible.</summary>
    public readonly struct StatGrowth
    {
        public StatGrowth(int firstHundredths, int perLevelHundredths)
        {
            if (firstHundredths < 0 || firstHundredths > 100 * StatTable.Most) throw new ArgumentOutOfRangeException(nameof(firstHundredths));
            if (perLevelHundredths < 0 || perLevelHundredths > StatTable.Most) throw new ArgumentOutOfRangeException(nameof(perLevelHundredths));
            FirstHundredths = firstHundredths;
            PerLevelHundredths = perLevelHundredths;
        }

        public int FirstHundredths { get; }
        public int PerLevelHundredths { get; }

        /// <summary>A straight line, not League's curve. Still in hundredths: only the finished sheet is rounded.</summary>
        public int HundredthsAt(int level) => FirstHundredths + (LevelRules.Checked(level) - 1) * PerLevelHundredths;
    }

    /// <summary>What a button gains from the sheet of its hero.</summary>
    public enum ScalesWith
    {
        Nothing = 0,

        /// <summary>Attack damage that does not come from the level: items, stacks and specs.</summary>
        BonusAttackDamage = 1,

        /// <summary>All ability power. None comes from a level.</summary>
        AbilityPower = 2,

        /// <summary>Health from items alone.</summary>
        HealthFromItems = 3,
    }

    /// <summary>One amount of an ability, damage, heal or shield, at level 1. "Each jab 55 +25% AD".</summary>
    public readonly struct AbilityAmount
    {
        internal AbilityAmount(AbilitySlot slot, string name, int first, HitKind? hit, ScalesWith with = ScalesWith.Nothing, int shareBp = 0) =>
            (Slot, Name, First, Hit, With, ShareBp) = (slot, name, first, hit, with, shareBp);

        public AbilitySlot Slot { get; }

        /// <summary>For the code that looks it up, one word. Not for players.</summary>
        public string Name { get; }

        public int First { get; }

        /// <summary>Null for a heal or a shield.</summary>
        public HitKind? Hit { get; }

        public ScalesWith With { get; }
        public int ShareBp { get; }
    }

    /// <summary>The stats of one hero without items: a line of the table in STATS.md.</summary>
    public sealed class HeroStats
    {
        private readonly StatGrowth[] _growth = new StatGrowth[StatTable.StatCount];

        /// <param name="basicTicks">Between two basics at level 1.</param>
        /// <param name="windupTicks">Of those, before the hit or the shot.</param>
        internal HeroStats(string name, StatGrowth health, StatGrowth armor, StatGrowth magicResist, StatGrowth attackDamage, int attackSpeedPerLevelBp,
            int moveSpeedMm, int basicTicks, int windupTicks, params AbilityAmount[] abilities)
        {
            Name = name;
            _growth[(int)StatKind.Health] = health;
            _growth[(int)StatKind.Armor] = armor;
            _growth[(int)StatKind.MagicResist] = magicResist;
            _growth[(int)StatKind.AttackDamage] = attackDamage;
            _growth[(int)StatKind.AttackSpeed] = new StatGrowth(0, 100 * attackSpeedPerLevelBp);
            _growth[(int)StatKind.MoveSpeed] = new StatGrowth(100 * moveSpeedMm, 0);
            BasicTicks = basicTicks;
            WindupTicks = windupTicks;
            Abilities = abilities;
        }

        public string Name { get; }
        public int BasicTicks { get; }
        public int WindupTicks { get; }
        public IReadOnlyList<AbilityAmount> Abilities { get; }

        public StatGrowth Of(StatKind stat) => _growth[(int)stat];

        public AbilityAmount Ability(string name)
        {
            foreach (var amount in Abilities) if (amount.Name == name) return amount;
            throw new ArgumentException($"{Name} has no {name}.", nameof(name));
        }
    }
}
