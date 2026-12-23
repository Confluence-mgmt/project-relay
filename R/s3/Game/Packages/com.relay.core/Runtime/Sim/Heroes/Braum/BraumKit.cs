namespace Relay.Sim
{
    /// <summary>
    /// Braum's numbers before any skill tree choice (SPEC sections 11, 14 and 38), in ticks, millimetres and basis points. Like Jinwoo he
    /// is nothing but numbers. His ultimate, Rampart, is still missing.
    /// </summary>
    public static class BraumKit
    {
        public static readonly HeroDef Hero = new HeroDef(maxHp: 1_500, speedMmPerSec: 5_000, radiusMm: 500,
            // The shield bash.
            new BasicAttackDef(damage: 92, rangeMm: 2_200, periodTicks: 33, windupTicks: 9, projectileSpeedMmPerSec: 0),

            // Sweep: 110 degrees, and 25% slower for 1.2 seconds. Camps take 180%, or he would be far slower in the jungle than the others (ruling R82).
            q: new AbilityDef(cooldownTicks: 180, controlTick: 12,
                strikes: new StrikeDef(firstTick: 6, count: 1, everyTicks: 0, damage: 155, rangeMm: 3_200, halfAngleDegrees: 55,
                    status: new HitStatus(StatusKind.Slow, amountBp: 2_500, ticks: 36), campBp: 18_000)),

            // Brace: a block brings no bonus, but lets him act at once (ruling R72). Behind the shield he takes 35% less on the ticks 6 to 29.
            w: new AbilityDef(cooldownTicks: 300, controlTick: 30, walkingBp: 5_000,
                guard: new GuardDef(windowTicks: 6, halfAngleDegrees: 60, brace: new BraceDef(ticks: 24, takenBp: 6_500))),

            // Shoulder: 3 ticks in which it can be seen coming (ruling R71), then half a second of stun for the first hero in the way, and the
            // usual recovery of 5 ticks after the contact or after the whole way.
            e: new AbilityDef(cooldownTicks: 360, controlTick: 17,
                dash: new DashDef(firstTick: 3, ticks: 9, distanceMm: 4_000, hit: new DashHitDef(damage: 100, status: new HitStatus(StatusKind.Stun, 0, ticks: 15)))));
    }
}
