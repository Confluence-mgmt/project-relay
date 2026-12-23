namespace Relay.Sim
{
    /// <summary>
    /// Kite's numbers before any skill tree choice (SPEC sections 08, 11, 14, 37 and 38), in ticks, millimetres and basis points. Like
    /// the other heroes, Kite is nothing but numbers.
    /// </summary>
    public static class KiteKit
    {
        /// <summary>For a real match: Rail comes with level 3.</summary>
        public static readonly HeroDef Hero = WithUltimateFrom(StatTable.UltimateLevel);

        /// <summary>For tests and practice: the same hero with Rail from the start.</summary>
        public static readonly HeroDef Practice = WithUltimateFrom(1);

        private static HeroDef WithUltimateFrom(int level) => HeroDef.With(StatTable.Kite, radiusMm: 500, projectileSpeedMmPerSec: 22_000,

            // Thread: through everyone in the way, minions and camps too. The first one takes the most.
            q: new AbilityDef(cooldownTicks: 180, controlTick: 12,
                shot: new ShotDef(releaseTick: 6, damage: 145, widthMm: 1_000, rangeMm: 10_000, speedMmPerSec: 20_000, pierces: true, executeBelowBp: 0,
                    laterDamage: 95, hitsMinionsAndCamps: true, amount: AmountId.ThreadFirst, laterAmount: AmountId.ThreadLater)),

            // Turn: half a second of spinning, in which the first hit from any side slides off her, and only one (docs/design/GUARD.md, lines 6 to 8). If a hero
            // dealt it she is 25% faster for a second. She walks as always and shoots nobody, and her body looks where she pointed until it is over.
            w: new AbilityDef(cooldownTicks: 330, controlTick: 15, walkingBp: 10_000,
                guard: new GuardDef(windowTicks: 15, halfAngleDegrees: 180, haste: new HasteDef(bonusBp: 2_500, ticks: 30))),

            // Vault: then the usual recovery of 5 ticks. The next basic may start up to 2 s after the landing with 1 m more.
            e: new AbilityDef(cooldownTicks: 300, controlTick: 13,
                dash: new DashDef(firstTick: 0, ticks: 8, distanceMm: 3_800),
                nextBasic: new NextBasicDef(ticks: 8 + 60, moreRangeMm: 1_000)),

            // Rail: 0.8 s of aiming, during which everyone sees the line. It ends at the first enemy, whoever that is.
            r: new AbilityDef(cooldownTicks: 1_500, controlTick: 30,
                shot: new ShotDef(releaseTick: 24, damage: 310, widthMm: 1_000, rangeMm: 14_000, speedMmPerSec: 20_000, pierces: false, executeBelowBp: 0,
                    hitsMinionsAndCamps: true, amount: AmountId.Rail),
                fromLevel: level));
    }
}
