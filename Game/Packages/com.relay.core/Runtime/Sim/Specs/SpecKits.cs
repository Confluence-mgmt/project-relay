using System;
using System.Collections.Concurrent;

namespace Relay.Sim
{
    /// <summary>
    /// The buttons and the basic of a hero with a spec (docs/design/TREES.md): the plain kit with the numbers of <see cref="SpecTable"/> in the places that the
    /// spec changes. What an ability does is not in here: <see cref="SpecRules.AmountOf"/> says that. Each one is made once, and never changes.
    /// <para>Everybody who asks a hero for his <see cref="HeroState.Def"/> gets this one, so bots, tools and the client know the spec without a word about it.</para>
    /// </summary>
    public static class SpecKits
    {
        /// <summary>Behind the shield of a Warrior nothing is taken off: it stops its one hit, and then it is only in the way.</summary>
        private const int NoCoverBp = DamageFormula.FullBp - 1;

        private static readonly ConcurrentDictionary<(HeroDef, SpecId, UpgradeId), HeroDef> Made = new ConcurrentDictionary<(HeroDef, SpecId, UpgradeId), HeroDef>();

        private static readonly ConcurrentDictionary<HeroDef, HeroDef> Plain = new ConcurrentDictionary<HeroDef, HeroDef>();

        /// <param name="kit">The plain hero. One without stats has no specs and stays as he is.</param>
        public static HeroDef Of(HeroDef kit, HeroSpec spec)
        {
            if (kit == null) throw new ArgumentNullException(nameof(kit));
            if (spec.Spec == SpecId.None || kit.Stats == null) return kit;
            if (SpecTable.Of(spec.Spec).Hero != kit.Stats) throw new ArgumentException($"{spec.Spec} is no spec of {kit.Stats.Name}.", nameof(spec));
            var made = Made.GetOrAdd((kit, spec.Spec, spec.Upgrade), _ => Make(kit, spec));
            Plain.TryAdd(made, kit);
            return made;
        }

        /// <summary>The way back: the same hero as he was picked, for whoever wants to know who he is.</summary>
        public static HeroDef PlainOf(HeroDef kit) => Plain.TryGetValue(kit ?? throw new ArgumentNullException(nameof(kit)), out var plain) ? plain : kit;

        private static HeroDef Make(HeroDef kit, HeroSpec spec)
        {
            var (q, w, e, r) = (kit.Q, kit.W, kit.E, kit.R);
            switch (spec.Spec)
            {
                case SpecId.KillingBlow when q?.Strikes is StrikeDef jabs && q.Finisher is StrikeDef cross:
                    q = q.With(controlTick: SpecTable.KillingControlTick,
                        strikes: jabs.With(SpecTable.KillingFirstTick, SpecTable.KillingEveryTicks, jabs.RangeMm),
                        finisher: cross.With(SpecTable.KillingCrossTick, 0, spec.Upgrade == UpgradeId.NoEscape ? SpecTable.NoEscapeReachMm : cross.RangeMm));
                    break;
                case SpecId.Warrior when w?.Guard is GuardDef guard && guard.IsHeld:
                    w = w.With(guard: new GuardDef(guard.WindowTicks, guard.HalfAngleDegrees, isHeld: true, laterTakenBp: NoCoverBp), walkingBp: DamageFormula.FullBp);
                    break;
                case SpecId.Vanguard when w != null:
                    w = w.With(cooldownTicks: SpecTable.ShoutCooldownTicks);
                    break;
                case SpecId.Hunter when e != null:
                    e = e.With(keepsNextBasic: false);
                    break;
                case SpecId.Longbow:
                    if (q?.Shot is ShotDef thread) q = q.With(shot: thread.With(SpecTable.LongbowThreadMm));
                    if (e?.Dash is DashDef vault) e = e.With(dash: new DashDef(vault.FirstTick, vault.Ticks, SpecTable.LongbowVaultMm, vault.Hit, vault.StopsAtBodies), keepsNextBasic: false);
                    break;
                case SpecId.Flood when q?.Area is AreaDef strip && e?.Area is AreaDef glyph && r?.Area is AreaDef eclipse:
                    q = q.With(area: strip.With(SpecTable.FloodQWidthMm / 2));
                    e = spec.Upgrade == UpgradeId.Dam
                        ? new AbilityDef(e.CooldownTicks, e.ControlTick, wall: new WallDef(glyph.ReleaseTick, SpecTable.DamTicks, SpecTable.DamWidthMm, SpecTable.DamThickMm, glyph.RangeMm))
                        : e.With(area: glyph.With(SpecTable.FloodGlyphMm));
                    r = r.With(area: eclipse.With(SpecTable.FloodEclipseMm));
                    break;
                case SpecId.Lance when q?.Area is AreaDef broken && e?.Area is AreaDef ground && r?.Area is AreaDef dark:
                    bool isLong = spec.Upgrade == UpgradeId.LongLance;
                    int windup = isLong ? SpecTable.LongLanceWindupTicks : SpecTable.LanceWindupTicks;
                    q = new AbilityDef(q.CooldownTicks, windup + SpecTable.LanceRecoveryTicks, shot: new ShotDef(windup, broken.Damage, SpecTable.LanceWidthMm,
                        isLong ? SpecTable.LongLanceReachMm : SpecTable.LanceReachMm, SpecTable.LanceSpeedMm, pierces: false, executeBelowBp: 0, amount: AmountId.SableQ));
                    e = e.With(area: new AreaDef(ground.ReleaseTick, SpecTable.LanceTrapFirstTick, ground.Count, ground.EveryTicks, 0, SpecTable.LanceTrapMm, ground.RangeMm,
                        status: new HitStatus(StatusKind.Root, 0, SpecTable.LanceTrapRootTicks), isTrap: true));
                    r = r.With(area: dark.With(SpecTable.LanceEclipseMm));
                    break;
                case SpecId.HitAndRun when e?.Leap is LeapDef hit:
                    bool isPatient = spec.Upgrade == UpgradeId.Patience;
                    e = e.With(leap: hit.WithWayBack(isPatient ? SpecTable.PatienceMostTicks : SpecTable.WayBackTicks, isPatient));
                    break;
                case SpecId.Executioner when w?.Guard is GuardDef shed:
                    w = w.With(guard: new GuardDef(shed.WindowTicks, shed.HalfAngleDegrees));
                    break;
                case SpecId.Healer when e?.Beacon is BeaconDef beacon:
                    e = e.With(beacon: new BeaconDef(beacon.RiseTick, beacon.Ticks, beacon.RangeMm, spec.Upgrade == UpgradeId.FarSong ? SpecTable.FarSongMm : SpecTable.SongMm));
                    break;
                case SpecId.Battlemage:
                    // Its field heals nobody either: SpecRules.AmountOf says so.
                    if (q?.Shot is ShotDef bolt) q = q.With(shot: bolt.With(bolt.RangeMm, heals: false));
                    if (w?.Guard is GuardDef mend) w = w.With(guard: new GuardDef(mend.WindowTicks, mend.HalfAngleDegrees));
                    break;
            }
            return new HeroDef(kit.MaxHp, kit.SpeedMmPerSec, kit.RadiusMm, BasicOf(kit, spec), q, w, e, r, kit.Stats);
        }

        private static BasicAttackDef BasicOf(HeroDef kit, HeroSpec spec)
        {
            var basic = kit.Basic;
            int reach = SpecRules.ReachMm(kit.Stats!, spec);
            if (reach == basic.RangeMm && spec.Spec != SpecId.Longbow) return basic;
            // Attack speed from the sheet comes with T-112. Until then what the spec takes away is in here. Whoever asks the sheet does not read this number.
            int speed = 0;
            foreach (var bonus in SpecTable.Of(spec.Spec).Stats.Bonuses) if (bonus.Stat == StatKind.AttackSpeed) speed += bonus.Amount;
            int period = StatFormulas.BasicHundredths(100 * basic.PeriodTicks, speed) / 100;
            return new BasicAttackDef(basic.Damage, reach, period, SpecRules.WindupTicks(kit.Stats!, spec), basic.ProjectileSpeedMmPerSec);
        }
    }
}
