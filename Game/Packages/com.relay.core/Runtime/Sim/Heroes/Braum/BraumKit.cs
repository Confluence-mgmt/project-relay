namespace Relay.Sim
{
    /// <summary>
    /// Braum's numbers before any skill tree choice (SPEC sections 11, 14 and 38), in ticks, millimetres and basis points. Like Jinwoo he
    /// is nothing but numbers.
    /// </summary>
    public static class BraumKit
    {
        /// <summary>For the match. The ultimate opens at 1:30, as everyone's.</summary>
        public static readonly HeroDef Hero = WithUltimateFrom(90 * Simulation.TicksPerSecond);

        /// <summary>For tests and practice: the same hero with Rampart from the start.</summary>
        public static readonly HeroDef Practice = WithUltimateFrom(0);

        private static HeroDef WithUltimateFrom(int unlockTick) => new HeroDef(maxHp: 1_500, speedMmPerSec: 5_000, radiusMm: 500,
            // The shield bash.
            new BasicAttackDef(damage: 92, rangeMm: 2_200, periodTicks: 33, windupTicks: 9, projectileSpeedMmPerSec: 0),

            // Sweep: 110 degrees, and 25% slower for 1.2 seconds. Camps take 180%, or he would be far slower in the jungle than the others (ruling R82).
            q: new AbilityDef(cooldownTicks: 180, controlTick: 12,
                strikes: new StrikeDef(firstTick: 6, count: 1, everyTicks: 0, damage: 155, rangeMm: 3_200, halfAngleDegrees: 55,
                    status: new HitStatus(StatusKind.Slow, amountBp: 2_500, ticks: 36), campBp: 18_000)),

            // Brace: the shield goes up for 2 s and stays where he pointed. It stops the first hit from the front, and half of every later one.
            // No bonus for it: he is the wall and not the counter. The button again, an attack or another ability takes it down (ruling R116).
            w: new AbilityDef(cooldownTicks: 300, controlTick: 60, ticksBetweenCasts: 8, walkingBp: 5_000,
                guard: new GuardDef(windowTicks: 60, halfAngleDegrees: 60, isHeld: true, laterTakenBp: 5_000)),

            // Shoulder: 3 ticks in which it can be seen coming (ruling R71), then half a second of stun for the first hero in the way, and the
            // usual recovery of 5 ticks after the contact or after the whole way.
            e: new AbilityDef(cooldownTicks: 360, controlTick: 17,
                dash: new DashDef(firstTick: 3, ticks: 9, distanceMm: 4_000, hit: new DashHitDef(damage: 100, status: new HitStatus(StatusKind.Stun, 0, ticks: 15)))),

            // Rampart: 0.55 s after the press, rounded up, and then the usual recovery of 5 ticks.
            r: new AbilityDef(cooldownTicks: 1_650, controlTick: 22,
                wall: new WallDef(riseTick: 17, ticks: 75, lengthMm: 5_000, widthMm: 500, rangeMm: 6_000, damage: 170, hurtsWithinMm: 1_000),
                unlockTick: unlockTick));
    }
}
