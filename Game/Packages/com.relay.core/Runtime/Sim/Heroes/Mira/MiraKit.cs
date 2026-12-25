namespace Relay.Sim
{
    /// <summary>
    /// Mira's numbers before any skill tree choice (SPEC sections 11, 15, 37 and 38), in ticks, millimetres and basis points. She fights from the middle distance and keeps her
    /// friends alive, but she never heals more than a fight costs: docs/design/STATS.md.
    /// </summary>
    public static class MiraKit
    {
        /// <summary>For the match. The ultimate comes with level 3, as everyone's.</summary>
        public static readonly HeroDef Hero = WithUltimateFrom(StatTable.UltimateLevel);

        /// <summary>For tests and practice: the same hero with Resonance from the start.</summary>
        public static readonly HeroDef Practice = WithUltimateFrom(1);

        private static HeroDef WithUltimateFrom(int level) => HeroDef.With(StatTable.Mira, radiusMm: 500, projectileSpeedMmPerSec: 19_000,

            // Pulse: a bolt through everyone. It hurts each enemy once and heals the first friend it meets.
            q: new AbilityDef(cooldownTicks: 150, controlTick: 12,
                shot: new ShotDef(releaseTick: 6, damage: 140, widthMm: 1_000, rangeMm: 8_000, speedMmPerSec: 20_000, pierces: true, executeBelowBp: 0,
                    hitsMinionsAndCamps: true, amount: AmountId.MiraBolt, heal: 45, healAmount: AmountId.MiraBoltHeal)),

            // Mend: a block heals her. As with the others only the blow of a hero, or of the Smith, is worth it.
            w: new AbilityDef(cooldownTicks: 330, controlTick: 0,
                guard: new GuardDef(windowTicks: 6, halfAngleDegrees: 60, heal: 70, healAmount: AmountId.MiraHeal)),

            // Beacon: the usual windup and recovery. For 4 s the same button takes her there, once.
            e: new AbilityDef(cooldownTicks: 360, controlTick: 12, beacon: new BeaconDef(riseTick: 6, ticks: 120, rangeMm: 5_000)),

            // Resonance: three beats, one second apart. The first comes a second after everyone has seen the field.
            r: new AbilityDef(cooldownTicks: 1_800, controlTick: 12,
                resonance: new ResonanceDef(startTick: 6, everyTicks: 30, pulses: 3, radiusMm: 3_000, rangeMm: 7_000, damage: 75, heal: 45, AmountId.MiraField, AmountId.MiraFieldHeal),
                fromLevel: level));
    }
}
