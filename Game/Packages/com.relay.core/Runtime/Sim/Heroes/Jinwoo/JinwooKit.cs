namespace Relay.Sim
{
    /// <summary>
    /// Jinwoo's numbers before any skill tree choice (SPEC sections 08, 11, 12 and 38), in ticks, millimetres and basis points.
    /// What a match does with them is up to the stages: there is no code for him alone.
    /// </summary>
    public static class JinwooKit
    {
        /// <summary>For a real match: Dragon Kick unlocks at 01:30.</summary>
        public static readonly HeroDef Hero = WithUltimateFrom(90 * Simulation.TicksPerSecond);

        /// <summary>For tests and practice: the same hero with Dragon Kick from the start.</summary>
        public static readonly HeroDef Practice = WithUltimateFrom(0);

        // Measured on the first route (JinwooTests.First_route_times). From 3,300 to 3,900 all its times are the same.
        private const int CampBp = 3_600;

        private static HeroDef WithUltimateFrom(int unlockTick) => new HeroDef(maxHp: 1_200, speedMmPerSec: 5_500, radiusMm: 500,
            new BasicAttackDef(damage: 100, rangeMm: 2_000, periodTicks: 30, windupTicks: 6, projectileSpeedMmPerSec: 0),

            // Hundred Fists: hits on 5, 14, 23, 32 and a cross on 48. He walks freely meanwhile (ruling R33). Camps take little of it, or he
            // clears them faster than SPEC section 09 allows. It then does there about what his basics would do in the same time (ruling R59).
            q: new AbilityDef(cooldownTicks: 210, controlTick: 57,
                strikes: new StrikeDef(firstTick: 5, count: 4, everyTicks: 9, damage: 55, rangeMm: 2_800, halfAngleDegrees: 40, campBp: CampBp),
                finisher: new StrikeDef(firstTick: 48, count: 1, everyTicks: 0, damage: 200, rangeMm: 3_200, halfAngleDegrees: 40, campBp: CampBp),
                walkingBp: 10_000),

            // Perfect Counter: +10% for each 75 blocked, up to +40%, for 7 seconds.
            w: new AbilityDef(cooldownTicks: 300, controlTick: 0,
                guard: new GuardDef(windowTicks: 6, halfAngleDegrees: 60, damagePerStep: 75, bonusBpPerStep: 1_000, maxBonusBp: 4_000, buffTicks: 210)),

            // Phantom Step: control comes back right after the dash (ruling R17).
            e: new AbilityDef(cooldownTicks: 240, controlTick: 7, charges: 2, ticksBetweenCasts: 9,
                dash: new DashDef(firstTick: 0, ticks: 7, distanceMm: 4_500)),

            // Dragon Kick: slides on the ticks 6 to 23 or up to the first body (ruling R70), and finishes off whoever is left with less than 15%.
            r: new AbilityDef(cooldownTicks: 1_650, controlTick: 45,
                dash: new DashDef(firstTick: 6, ticks: 18, distanceMm: 2_000, stopsAtBodies: true),
                shot: new ShotDef(releaseTick: 27, damage: 300, widthMm: 2_500, rangeMm: 15_000, speedMmPerSec: 18_000, pierces: false, executeBelowBp: 1_500),
                unlockTick: unlockTick));
    }
}
