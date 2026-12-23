using System;

namespace Relay.Sim
{
    /// <summary>What a fountain does to one unit on one tick. At most one of the two is above zero.</summary>
    public readonly struct FountainPulse
    {
        internal FountainPulse(int heal, int damage)
        {
            Heal = heal;
            Damage = damage;
        }

        /// <summary>HP it gets, never past its maximum.</summary>
        public int Heal { get; }

        /// <summary>No guard stops it. Shields take it first, as always.</summary>
        public int Damage { get; }
    }

    /// <summary>
    /// The fountain of a team (SPEC section 07): 20% of maximum HP a second for its own, 500 damage a second for enemies,
    /// in halves. It has no state, and it goes on in overtime (SPEC section 38).
    /// </summary>
    public static class FountainRules
    {
        public const int RadiusMm = 4_000;

        private const int PeriodTicks = Simulation.TicksPerSecond / 2;
        private const int HealPercent = 10, Damage = 250;

        /// <summary>False on a tick on which no fountain does anything to anyone.</summary>
        public static bool ActsOn(int tick) => tick % PeriodTicks == 0;

        /// <summary>Everyone inside gets it on the same ticks: 0, 15, 30 and so on.</summary>
        /// <param name="center">The middle of the fountain.</param>
        /// <param name="unit">Structures and the dead get nothing.</param>
        public static FountainPulse At(int tick, Team owner, Vec2 center, in LaneUnit unit, int hp, int maxHp)
        {
            if (tick < 0) throw new ArgumentOutOfRangeException(nameof(tick));
            if (owner != Team.Blue && owner != Team.Red) throw new ArgumentOutOfRangeException(nameof(owner));
            if (maxHp <= 0) throw new ArgumentOutOfRangeException(nameof(maxHp));
            if (hp < 0 || hp > maxHp || unit.IsAlive != hp > 0) throw new ArgumentOutOfRangeException(nameof(hp));

            if (!ActsOn(tick) || !unit.IsAlive || LaneNumbers.IsStructure(unit.Kind)
                || !Ranges.InRange(center, unit.Place, RadiusMm)) return default;
            if (unit.Team != owner) return new FountainPulse(0, Damage);
            return new FountainPulse((int)Math.Min(maxHp - hp, (long)maxHp * HealPercent / 100), 0);
        }
    }
}
