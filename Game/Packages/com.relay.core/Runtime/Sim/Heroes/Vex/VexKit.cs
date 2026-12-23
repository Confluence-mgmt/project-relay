namespace Relay.Sim
{
    /// <summary>
    /// Vex's numbers before any skill tree choice (SPEC sections 11, 15, 37 and 38), in ticks, millimetres and basis points. Like the
    /// other heroes, Vex is nothing but numbers.
    /// </summary>
    public static class VexKit
    {
        /// <summary>For a real match: Afterimage comes with level 3.</summary>
        public static readonly HeroDef Hero = WithUltimateFrom(StatTable.UltimateLevel);

        /// <summary>For tests and practice: the same hero with Afterimage from the start.</summary>
        public static readonly HeroDef Practice = WithUltimateFrom(1);

        private static HeroDef WithUltimateFrom(int level) => HeroDef.With(StatTable.Vex, radiusMm: 500, projectileSpeedMmPerSec: 0,

            // Twin Cut: two cuts, and the first hero who does not block one is marked for 4 seconds. He walks freely meanwhile, as Jinwoo does in his fists
            // (ruling R33): held in place, the second cut would never reach anyone who walks.
            q: new AbilityDef(cooldownTicks: 150, controlTick: 20,
                strikes: new StrikeDef(firstTick: 5, count: 2, everyTicks: 9, damage: 90, rangeMm: 2_500, halfAngleDegrees: 45, amount: AmountId.VexQ, markTicks: 120),
                walkingBp: 10_000),

            // Shed: one hit from the front, and whoever blocks a hero is rid of every slow.
            w: new AbilityDef(cooldownTicks: 270, controlTick: 0,
                guard: new GuardDef(windowTicks: 6, halfAngleDegrees: 60, freesFromSlows: true)),

            // Lunge: to the marked one, always in 8 ticks. Control comes back right after it, as after Phantom Step (ruling R17).
            e: new AbilityDef(cooldownTicks: 270, controlTick: 8,
                dash: new DashDef(firstTick: 0, ticks: 8, distanceMm: 6_000),
                leap: new LeapDef(damage: 100, reachMm: 2_000, trailTicks: 90, amount: AmountId.VexLeap)),

            // Afterimage: 0.55 s after the press, rounded up, his shadow makes the last Lunge again. He walks meanwhile, and is free as
            // soon as it strikes.
            r: new AbilityDef(cooldownTicks: 1_350, controlTick: 18,
                echo: new EchoDef(landTick: 17, widthMm: 1_500, damage: 260, amount: AmountId.VexR),
                fromLevel: level, walkingBp: 10_000));
    }
}
