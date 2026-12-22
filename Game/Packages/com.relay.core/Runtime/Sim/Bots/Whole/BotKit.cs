using System;

namespace Relay.Sim
{
    /// <summary>
    /// How a bot uses the buttons of any hero. It never asks who the hero is: it reads from the <see cref="AbilityDef"/> what a button does.
    /// A strike is for what is near, a shot for who is far, a dash to get in or away, a guard against a blow that is coming. A new hero
    /// made of these parts can be played at once.
    /// </summary>
    public static class BotKit
    {
        private const int ClosestShotMm = 2_500;

        /// <summary>About what this hero does to another one in this time. Not every basic lands.</summary>
        public static long DamageIn(in SeenHero hero, int ticks, Func<AbilitySlot, bool> isReady)
        {
            var basic = hero.Def.Basic;
            long damage = (long)basic.Damage * ticks / basic.PeriodTicks * 3 / 4;
            for (int slot = 0; slot < AbilitySlots.Count; slot++)
                if (hero.Def.Ability((AbilitySlot)slot) is AbilityDef ability && isReady((AbilitySlot)slot)) damage += DamageOf(ability) * 3 / 4;
            return damage * (100 + 2 * hero.Rank) / 100;
        }

        /// <summary>Everything one cast can do to one target.</summary>
        public static int DamageOf(AbilityDef ability) =>
            (ability.Strikes is StrikeDef strikes ? strikes.Damage * strikes.Count : 0) + (ability.Finisher?.Damage ?? 0) + (ability.Shot?.Damage ?? 0)
            + (ability.Dash?.Hit?.Damage ?? 0);

        /// <summary>A basic against a minion.</summary>
        public static int LastHitDamage(in SeenHero hero) =>
            DamageFormula.Compute(hero.Def.Basic.Damage, RankRules.AttackerBp(hero.Rank, 0, UnitKind.MeleeMinion), DamageFormula.FullBp);

        /// <summary>A button against a foe who is fought now. Null for none.</summary>
        internal static BotWish? Against(BotScene scene, in SeenHero foe, bool isChase)
        {
            if (!MayPress(scene)) return null;
            var me = scene.Me;
            int distance = scene.DistanceTo(foe.Place);
            for (int i = AbilitySlots.Count - 1; i >= 0; i--)
            {
                var slot = (AbilitySlot)i;
                if (!scene.CanPress(slot) || !(me.Def.Ability(slot) is AbilityDef ability)) continue;
                if (ability.Shot is ShotDef shot)
                {
                    bool finishes = foe.Hp <= DamageOf(ability) + foe.MaxHp * (long)shot.ExecuteBelowBp / DamageFormula.FullBp;
                    if (distance > shot.RangeMm * 2 / 3 || !finishes && (distance < ClosestShotMm || foe.Hp * 100L > foe.MaxHp * 65L)) continue;
                    int flight = shot.ReleaseTick + (int)((long)distance * Simulation.TicksPerSecond / shot.SpeedMmPerSec);
                    return Cast(scene, slot, scene.Memory.Ahead(foe.Index, flight) - me.Place);
                }
                if (ability.Strikes is StrikeDef strikes)
                {
                    if (distance > strikes.RangeMm - 300) continue;
                    return Cast(scene, slot, foe.Place - me.Place);
                }
                if (ability.Dash is DashDef dash)
                {
                    int reach = me.Def.Basic.RangeMm;
                    // One that hurts who it runs into is a weapon, whatever the distance. It ends at him, so it cannot go too far.
                    if (dash.Hit.HasValue)
                    {
                        if (distance > dash.DistanceMm || !isChase && scene.DangerAt(foe.Place, minionsHelp: false).HasValue) continue;
                        return Cast(scene, slot, scene.Memory.Ahead(foe.Index, dash.FirstTick) - me.Place);
                    }
                    if (scene.IsRanged || !isChase || distance < reach + 1_000 || distance > reach + dash.DistanceMm) continue;
                    if (scene.DangerAt(foe.Place, minionsHelp: false).HasValue) continue;
                    return Cast(scene, slot, foe.Place - me.Place);
                }
            }
            return null;
        }

        /// <summary>A strike against minions or a camp, when it reaches at least this many.</summary>
        internal static BotWish? AgainstUnits(BotScene scene, Vec2 target, Func<Vec2, int, int> countWithin, int least)
        {
            if (!MayPress(scene)) return null;
            for (int i = 0; i < AbilitySlots.Count; i++)
            {
                var slot = (AbilitySlot)i;
                if (!scene.CanPress(slot) || !(scene.Me.Def.Ability(slot)?.Strikes is StrikeDef strikes)) continue;
                if (scene.DistanceTo(target) > strikes.RangeMm - 300 || countWithin(target, 2_000) < least) continue;
                return Cast(scene, slot, target - scene.Me.Place);
            }
            return null;
        }

        /// <summary>A dash along the way it is going, to get away.</summary>
        internal static BotWish? Escape(BotScene scene, Vec2 to)
        {
            if (!MayPress(scene)) return null;
            for (int i = 0; i < AbilitySlots.Count; i++)
            {
                var slot = (AbilitySlot)i;
                if (!scene.CanPress(slot) || !(scene.Me.Def.Ability(slot) is AbilityDef ability) || !ability.Dash.HasValue || ability.Shot.HasValue) continue;
                return Cast(scene, slot, (scene.Own.NextTurn ?? to) - scene.Me.Place);
            }
            return null;
        }

        /// <summary>The button with a guard, when it can be pressed.</summary>
        internal static AbilitySlot? Guard(BotScene scene)
        {
            for (int i = 0; i < AbilitySlots.Count; i++)
                if (scene.CanPress((AbilitySlot)i) && scene.Me.Def.Ability((AbilitySlot)i)?.Guard != null) return (AbilitySlot)i;
            return null;
        }

        // A basic that is winding up refuses every cast but a guard, and so does a running cast.
        private static bool MayPress(BotScene scene) =>
            !scene.Own.IsWindingUp && !scene.Own.IsBusy && scene.Memory.Happens(scene.Skill.PressPercent);

        private static BotWish Cast(BotScene scene, AbilitySlot slot, Vec2 aim) => BotWish.Cast(new BotAttack(slot, Miss(scene, aim)));

        /// <summary>The same way, a little off to a side.</summary>
        private static Vec2 Miss(BotScene scene, Vec2 aim)
        {
            int degrees = scene.Memory.Error(scene.Skill.AimErrorDegrees);
            if (degrees == 0 || !Direction.TryFrom(aim, out var way)) return aim;
            long sin = Angles.Sin(Math.Abs(degrees)) * (degrees < 0 ? -1 : 1), cos = Angles.Cos(Math.Abs(degrees)), one = Angles.Sin(90);
            return new Vec2((int)((way.X * cos - way.Y * sin) / one), (int)((way.X * sin + way.Y * cos) / one));
        }
    }
}
