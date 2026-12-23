using System;

namespace Relay.Sim
{
    /// <summary>How much one hit hurts (SPEC section 05).</summary>
    public static class DamageFormula
    {
        /// <summary>Multipliers are whole numbers in basis points: this is 100%.</summary>
        public const int FullBp = 10_000;

        /// <summary>
        /// Base times both multipliers, rounded down once at the very end, and at least 1. Run it once per hit.
        /// </summary>
        /// <param name="baseDamage">Above zero. Something that does no damage is not a hit.</param>
        /// <param name="attackerBp">What the attacker adds, 0 or more. <see cref="FullBp"/> changes nothing.</param>
        /// <param name="targetBp">What the target lets through, 0 or more. <see cref="FullBp"/> changes nothing.</param>
        public static int Compute(int baseDamage, int attackerBp, int targetBp)
        {
            if (baseDamage <= 0) throw new ArgumentOutOfRangeException(nameof(baseDamage));
            if (attackerBp < 0) throw new ArgumentOutOfRangeException(nameof(attackerBp));
            if (targetBp < 0) throw new ArgumentOutOfRangeException(nameof(targetBp));

            long damage = (long)baseDamage * attackerBp * targetBp / ((long)FullBp * FullBp);
            return (int)Math.Max(1, damage);
        }
    }
}
