using System;

namespace Relay.Sim
{
    /// <summary>
    /// Heroes grow, so the units do too (docs/design/STATS.md, "Minions, camps, gates and the Smith"), in steps of a full minute.
    /// <para>Unit against unit nothing changes. So a unit keeps its health, and only the hit of a hero meets more of it: 4% more health is the
    /// same as 4 points of armor. Give <see cref="ExtraHealthPercent"/> to <see cref="StatFormulas.Damage(int,int,int,int)"/> as the resist,
    /// after penetration, which does not touch it.</para>
    /// </summary>
    public static class UnitGrowth
    {
        /// <summary>For minions, rams and camps. Gates have armor instead, so that their marks at 75, 50 and 25% stay.</summary>
        public static int ExtraHealthPercent(UnitKind kind, int tick) => Minutes(tick) * (kind switch
        {
            UnitKind.MeleeMinion => StatTable.MinionHealthPerMinute,
            UnitKind.RangedMinion => StatTable.MinionHealthPerMinute,
            UnitKind.SiegeRam => StatTable.MinionHealthPerMinute,
            UnitKind.Camp => StatTable.CampHealthPerMinute,
            UnitKind.Gate => 0,
            UnitKind.Core => 0,
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        });

        /// <summary>Of a gate or core. Real armor: penetration and lethality count.</summary>
        public static int GateArmor(int tick, int perMinute = StatTable.GateArmorPerMinute) => Minutes(tick) * perMinute;

        /// <summary>What counts of it against this one: only heroes meet it, and minions hit a gate as hard as ever.</summary>
        public static int GateArmorAgainst(int sourceId, int tick, int perMinute = StatTable.GateArmorPerMinute) => EntityIds.IsHero(sourceId) ? GateArmor(tick, perMinute) : 0;

        /// <summary>What a unit does to a hero before the hero's defence. Rounded down.</summary>
        public static int DamageToHero(UnitKind kind, int firstDamage, int tick)
        {
            if (firstDamage <= 0 || firstDamage > StatTable.Most) throw new ArgumentOutOfRangeException(nameof(firstDamage));
            int perMinute = kind switch
            {
                UnitKind.MeleeMinion => StatTable.MinionDamagePerMinute,
                UnitKind.RangedMinion => StatTable.MinionDamagePerMinute,
                UnitKind.SiegeRam => StatTable.MinionDamagePerMinute,
                UnitKind.Camp => StatTable.CampDamagePerMinute,
                UnitKind.Gate => StatTable.GateDamagePerMinute,
                UnitKind.Core => StatTable.GateDamagePerMinute,
                _ => throw new ArgumentOutOfRangeException(nameof(kind)),
            };
            return (int)Math.Min(StatTable.Most, firstDamage * (100L + (long)Minutes(tick) * perMinute) / 100);
        }

        private static int Minutes(int tick) => tick < 0 ? throw new ArgumentOutOfRangeException(nameof(tick)) : tick / (60 * Simulation.TicksPerSecond);
    }
}
