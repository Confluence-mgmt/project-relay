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

    /// <summary>Every amount of every ability, by name, so that a typo does not compile. Sable, Vex and Mira have no names for their buttons yet.</summary>
    public enum AmountId
    {
        // Jinwoo: each of the four jabs of Hundred Fists, its last punch, Dragon Kick.
        Jab = 1,
        Cross = 2,
        Dragon = 3,

        // Braum.
        Sweep = 4,
        Shoulder = 5,
        Rampart = 6,

        // Kite: Thread on the first target and on all behind it.
        ThreadFirst = 7,
        ThreadLater = 8,
        Rail = 9,

        SableQ = 10,
        SableShield = 11,
        SableR = 12,

        // Each of the two cuts.
        VexQ = 13,
        VexLeap = 14,
        VexR = 15,

        MiraBolt = 16,
        MiraBoltHeal = 17,
        MiraHeal = 18,

        // Each second.
        MiraField = 19,
        MiraFieldHeal = 20,
    }

    /// <summary>One amount of an ability, damage, heal or shield, at level 1. "Each jab 55 +25% AD".</summary>
    public readonly struct AbilityAmount
    {
        internal AbilityAmount(AbilitySlot slot, AmountId id, int first, HitKind? hit, ScalesWith with = ScalesWith.Nothing, int shareBp = 0) =>
            (Slot, Id, First, Hit, With, ShareBp) = (slot, id, first, hit, with, shareBp);

        public AbilitySlot Slot { get; }

        public AmountId Id { get; }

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
        private readonly StatSheet?[] _sheets = new StatSheet?[StatTable.MostLevel];

        /// <param name="basicHundredths">Of a tick, between two basics at level 1.</param>
        /// <param name="windupTicks">Whole ticks of it, before the hit or the shot.</param>
        internal HeroStats(string name, StatGrowth health, StatGrowth armor, StatGrowth magicResist, StatGrowth attackDamage, int attackSpeedPerLevelBp,
            int moveSpeedMm, int rangeMm, int basicHundredths, int windupTicks, params AbilityAmount[] abilities)
        {
            Name = name;
            _growth[(int)StatKind.Health] = health;
            _growth[(int)StatKind.Armor] = armor;
            _growth[(int)StatKind.MagicResist] = magicResist;
            _growth[(int)StatKind.AttackDamage] = attackDamage;
            _growth[(int)StatKind.AttackSpeed] = new StatGrowth(0, 100 * attackSpeedPerLevelBp);
            _growth[(int)StatKind.MoveSpeed] = new StatGrowth(100 * moveSpeedMm, 0);
            RangeMm = rangeMm;
            BasicHundredths = basicHundredths;
            WindupTicks = windupTicks;
            Abilities = abilities;
        }

        public string Name { get; }

        /// <summary>Of a basic. No level and no item changes it.</summary>
        public int RangeMm { get; }

        /// <summary>Of a tick, between two basics without any attack speed. Half a tick is possible: <see cref="AttackPace"/>.</summary>
        public int BasicHundredths { get; }

        public int WindupTicks { get; }
        public IReadOnlyList<AbilityAmount> Abilities { get; }

        public StatGrowth Of(StatKind stat) => _growth[(int)stat];

        /// <summary>His sheet at this level with nothing else. Made once: two threads that both make it make the same.</summary>
        public StatSheet At(int level) => _sheets[LevelRules.Checked(level) - 1] ??= new StatSheet(this, level, Array.Empty<StatStack>());

        /// <summary>Throws for an ability of another hero.</summary>
        public AbilityAmount Ability(AmountId id)
        {
            for (int i = 0; i < Abilities.Count; i++) // foreach over an interface makes a new object each time
                if (Abilities[i].Id == id) return Abilities[i];
            throw new ArgumentException($"{Name} has no {id}.", nameof(id));
        }
    }
}
