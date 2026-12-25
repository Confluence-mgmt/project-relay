using System;

namespace Relay.Sim
{
    /// <summary>The fixed numbers of one hero (SPEC section 11). Never changes during a match, so states may share it.</summary>
    public sealed class HeroDef
    {
        /// <summary>Test values, without abilities. The real roster arrives as content in Phase 2.</summary>
        public static readonly HeroDef Jinwoo = new HeroDef(1200, 5500, 500, new BasicAttackDef(100, 2000, 30, 6, 0));

        public HeroDef(int maxHp, int speedMmPerSec, int radiusMm, BasicAttackDef basic,
            AbilityDef? q = null, AbilityDef? w = null, AbilityDef? e = null, AbilityDef? r = null, HeroStats? stats = null)
        {
            if (maxHp <= 0) throw new ArgumentOutOfRangeException(nameof(maxHp));
            if (speedMmPerSec <= 0) throw new ArgumentOutOfRangeException(nameof(speedMmPerSec));
            if (radiusMm <= 0) throw new ArgumentOutOfRangeException(nameof(radiusMm));
            MaxHp = maxHp;
            SpeedMmPerSec = speedMmPerSec;
            RadiusMm = radiusMm;
            Basic = basic ?? throw new ArgumentNullException(nameof(basic));
            Q = q;
            W = w;
            E = e;
            R = r;
            Stats = stats;
            if (stats != null) CheckAgainst(stats);
        }

        /// <summary>A hero with stats. What he has at level 1 comes from them, and nobody has to write it twice.</summary>
        public static HeroDef With(HeroStats stats, int radiusMm, int projectileSpeedMmPerSec, AbilityDef? q = null, AbilityDef? w = null, AbilityDef? e = null, AbilityDef? r = null)
        {
            if (stats == null) throw new ArgumentNullException(nameof(stats));
            var first = stats.At(1);
            return new HeroDef(first[StatKind.Health], first[StatKind.MoveSpeed], radiusMm,
                new BasicAttackDef(first.Basic, stats.RangeMm, stats.BasicHundredths / 100, stats.WindupTicks, projectileSpeedMmPerSec), q, w, e, r, stats);
        }

        /// <summary>Two places say what a button does at level 1. They must not disagree, or a tooltip would lie.</summary>
        private void CheckAgainst(HeroStats stats)
        {
            var first = stats.At(1);
            if (MaxHp != first[StatKind.Health] || SpeedMmPerSec != first[StatKind.MoveSpeed] || Basic.Damage != first.Basic) throw new ArgumentException("Not the hero of these stats.", nameof(stats));
            for (int slot = 0; slot < AbilitySlots.Count; slot++)
            {
                if (!(Ability((AbilitySlot)slot) is AbilityDef ability)) continue;
                if (ability.Strikes is StrikeDef strikes) Check(strikes.Amount, strikes.Damage);
                if (ability.Finisher is StrikeDef finisher) Check(finisher.Amount, finisher.Damage);
                if (ability.Dash?.Hit is DashHitDef hit) Check(hit.Amount, hit.Damage);
                if (ability.Leap is LeapDef leap) Check(leap.Amount, leap.Damage);
                if (ability.Echo is EchoDef echo) Check(echo.Amount, echo.Damage);
                if (ability.Wall is WallDef wall && wall.Damage > 0) Check(wall.Amount, wall.Damage);
                if (ability.Guard is GuardDef guard && guard.Heal > 0) CheckHeal(guard.HealAmount, guard.Heal);
                if (ability.Resonance is ResonanceDef field)
                {
                    Check(field.Amount, field.Damage);
                    CheckHeal(field.HealAmount, field.Heal);
                }
                if (!(ability.Shot is ShotDef shot)) continue;
                Check(shot.Amount, shot.Damage);
                Check(shot.LaterAmount, shot.LaterDamage);
                if (shot.Heal > 0) CheckHeal(shot.HealAmount, shot.Heal);
            }

            void CheckHeal(AmountId id, int heal)
            {
                var amount = stats.Ability(id);
                if (amount.First != heal || amount.Hit.HasValue) throw new ArgumentException($"{id} is {amount.First} in the stats and {heal} here.", nameof(stats));
            }

            void Check(AmountId id, int damage)
            {
                var amount = stats.Ability(id); // throws for one that he does not have
                if (amount.First != damage || !amount.Hit.HasValue) throw new ArgumentException($"{id} is {amount.First} in the stats and {damage} here.", nameof(stats));
            }
        }

        /// <summary>At level 1. <see cref="HeroState.MaxHp"/> is what counts in a match.</summary>
        public int MaxHp { get; }

        /// <summary>
        /// What he gains with levels, and his armor. Null for a hero of a test: he never gets stronger, has no armor, and everything he does is physical.
        /// </summary>
        public HeroStats? Stats { get; }

        // What follows from a sheet, in one place: the rules, the bots, the client and the tools must all mean the same. Without stats it is what stands here.

        /// <summary>From one basic to the next, in hundredths of a tick, with this much attack speed. <see cref="AttackPace"/> makes ticks of it.</summary>
        public int BasicHundredthsWith(StatSheet? sheet) =>
            sheet == null ? 100 * Basic.PeriodTicks : StatFormulas.BasicHundredths(sheet.Hero.BasicHundredths, sheet[StatKind.AttackSpeed]);

        /// <summary>
        /// From the start of a basic to its release. How long it is without attack speed stands in <see cref="Basic"/>, because a spec may bend a heavier bow.
        /// The period does not come from there: what a spec does to it is attack speed, and that is on the sheet already.
        /// </summary>
        public int WindupTicksWith(StatSheet? sheet) =>
            sheet == null ? Basic.WindupTicks : StatFormulas.WindupTicks(Basic.WindupTicks, sheet[StatKind.AttackSpeed]);

        /// <summary>In the unit of <see cref="SpeedMmPerSec"/>, before every bonus and slow of the moment.</summary>
        public int SpeedWith(StatSheet? sheet) => sheet?[StatKind.MoveSpeed] ?? SpeedMmPerSec;

        /// <summary>How long a charge of this button takes to come back, when that begins now.</summary>
        public static int CooldownTicksWith(AbilityDef ability, StatSheet? sheet) => StatFormulas.CooldownTicks(ability.CooldownTicks, sheet?[StatKind.Haste] ?? 0);

        /// <summary>At level 1. At 30 ticks a second this is also the speed in thirtieths of a millimetre per tick (ruling R9).</summary>
        public int SpeedMmPerSec { get; }

        public int RadiusMm { get; }
        public BasicAttackDef Basic { get; }

        // Null when the hero has nothing on that button.
        public AbilityDef? Q { get; }
        public AbilityDef? W { get; }
        public AbilityDef? E { get; }
        public AbilityDef? R { get; }

        public AbilityDef? Ability(AbilitySlot slot) => slot switch
        {
            AbilitySlot.Q => Q,
            AbilitySlot.W => W,
            AbilitySlot.E => E,
            AbilitySlot.R => R,
            _ => throw new ArgumentOutOfRangeException(nameof(slot)),
        };

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(MaxHp);
            hasher.Add(SpeedMmPerSec);
            hasher.Add(RadiusMm);
            Basic.WriteTo(hasher);
            for (int slot = 0; slot < AbilitySlots.Count; slot++)
            {
                var ability = Ability((AbilitySlot)slot);
                hasher.Add(ability != null);
                ability?.WriteTo(hasher);
            }
            hasher.Add(StatTable.NumberOf(Stats));
        }
    }
}
