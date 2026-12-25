namespace Relay.Sim
{
    /// <summary>
    /// Sable's numbers before any skill tree choice (SPEC sections 11, 15 and 38), in ticks, millimetres and basis points. Like the other heroes, Sable is nothing but
    /// numbers. She draws on the ground, and no guard stops what comes out of it: whoever sees the mark walks off it.
    /// </summary>
    public static class SableKit
    {
        /// <summary>For the match. The ultimate comes with level 3, as everyone's.</summary>
        public static readonly HeroDef Hero = WithUltimateFrom(StatTable.UltimateLevel);

        /// <summary>For tests and practice: the same hero with Eclipse from the start.</summary>
        public static readonly HeroDef Practice = WithUltimateFrom(1);

        private static HeroDef WithUltimateFrom(int level) => HeroDef.With(StatTable.Sable, radiusMm: 500, projectileSpeedMmPerSec: 18_000,

            // Fracture: a strip of 8 m by 1.6 m from her feet, which breaks 0.55 s after the press, rounded up. She stands only for the usual windup of 6 ticks and
            // recovery of 5.
            q: new AbilityDef(cooldownTicks: 180, controlTick: 12,
                area: new AreaDef(releaseTick: 6, firstTick: 17, count: 1, everyTicks: 0, lengthMm: 8_000, radiusMm: 800, rangeMm: 0, damage: 165, amount: AmountId.SableQ)),

            // Ward: a block of a hero's hit brings a shield for 2 s.
            w: new AbilityDef(cooldownTicks: 360, controlTick: 0,
                guard: new GuardDef(windowTicks: 6, halfAngleDegrees: 60, shield: new ShieldDef(amount: 90, ticks: 60, AmountId.SableShield))),

            // Glyph: 3 s of ground that makes slow. The slow ends as soon as he is out.
            e: new AbilityDef(cooldownTicks: 330, controlTick: 12,
                area: new AreaDef(releaseTick: 6, firstTick: 6, count: 90, everyTicks: 1, lengthMm: 0, radiusMm: 2_500, rangeMm: 7_000,
                    status: new HitStatus(StatusKind.Slow, amountBp: 3_000, ticks: 2))),

            // Eclipse: 0.9 s of warning, then everyone in it is hurt and stunned for 0.6 s.
            r: new AbilityDef(cooldownTicks: 1_800, controlTick: 12,
                area: new AreaDef(releaseTick: 6, firstTick: 27, count: 1, everyTicks: 0, lengthMm: 0, radiusMm: 4_000, rangeMm: 9_000, damage: 260,
                    status: new HitStatus(StatusKind.Stun, 0, ticks: 18), amount: AmountId.SableR),
                fromLevel: level));
    }
}
