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

        private static HeroDef WithUltimateFrom(int unlockTick) => new HeroDef(maxHp: 1_200, speedMmPerSec: 5_500, radiusMm: 500,
            new BasicAttackDef(damage: 100, rangeMm: 2_000, periodTicks: 30, windupTicks: 6, projectileSpeedMmPerSec: 0),

            // Hundred Fists: hits on 5, 14, 23, 32 and a cross on 48. He walks freely meanwhile (ruling R33).
            q: new AbilityDef(cooldownTicks: 210, controlTick: 57,
                strikes: new StrikeDef(firstTick: 5, count: 4, everyTicks: 9, damage: 55, rangeMm: 2_800, halfAngleDegrees: 40),
                finisher: new StrikeDef(firstTick: 48, count: 1, everyTicks: 0, damage: 200, rangeMm: 3_200, halfAngleDegrees: 40),
                walkingBp: 10_000),

            // Perfect Counter, a boxer's block (ruling R101): both arms up for 2.5 seconds, all from the front is blocked. +10% for each 75 blocked, up to
            // +40%, for 7 seconds after the last one. He steps slowly, any way he wants, with his front to where he pressed. The button again takes them down.
            w: new AbilityDef(cooldownTicks: 300, controlTick: 75, ticksBetweenCasts: 8, walkingBp: 5_000,
                guard: new GuardDef(windowTicks: 75, halfAngleDegrees: 60, damagePerStep: 75, bonusBpPerStep: 1_000, maxBonusBp: 4_000, buffTicks: 210,
                    isHeld: true)),

            // Phantom Step: control comes back right after the dash (ruling R17).
            e: new AbilityDef(cooldownTicks: 240, controlTick: 7, charges: 2, ticksBetweenCasts: 9,
                dash: new DashDef(firstTick: 0, ticks: 7, distanceMm: 4_500)),

            // Dragon Kick: a leap of 0.4 seconds, on the ticks 3 to 11 or up to the first body (ruling R70), and the dragon finishes off whoever is left with less than 15%.
            r: new AbilityDef(cooldownTicks: 1_650, controlTick: 24,
                dash: new DashDef(firstTick: 3, ticks: 9, distanceMm: 2_000, stopsAtBodies: true),
                shot: new ShotDef(releaseTick: 12, damage: 300, widthMm: 2_000, rangeMm: 15_000, speedMmPerSec: 18_000, pierces: false, executeBelowBp: 1_500),
                unlockTick: unlockTick));
    }
}
