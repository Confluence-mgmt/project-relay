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
        private const int ClosestShotMm = 2_500, AsideMm = 1_600, StrikeAfterDashTicks = 3 * Simulation.TicksPerSecond, OftenTicks = 15 * Simulation.TicksPerSecond;

        /// <summary>About what this hero does in this time to someone with this defence. Not every basic lands.</summary>
        public static long DamageIn(in SeenHero hero, BotDefence against, int ticks, Func<AbilitySlot, bool> isReady)
        {
            long damage = against.Left((long)hero.BasicDamage * ticks * 100 / hero.BasicHundredths * 3 / 4, HitKind.Physical);
            for (int slot = 0; slot < AbilitySlots.Count; slot++)
                if (hero.Def.Ability((AbilitySlot)slot) is AbilityDef ability && isReady((AbilitySlot)slot)) damage += DamageOf(hero, ability, against) * 3 / 4;
            return damage;
        }

        /// <summary>Everything one cast of this hero can do to one target.</summary>
        public static long DamageOf(in SeenHero hero, AbilityDef ability, BotDefence against)
        {
            long sum = 0;
            if (ability.Strikes is StrikeDef strikes) sum += Part(hero, strikes.Amount, strikes.Damage) * strikes.Count;
            if (ability.Finisher is StrikeDef finisher) sum += Part(hero, finisher.Amount, finisher.Damage);
            if (ability.Shot is ShotDef shot) sum += Part(hero, shot.Amount, shot.Damage);
            if (ability.Dash?.Hit is DashHitDef hit) sum += Part(hero, hit.Amount, hit.Damage);
            if (ability.Leap is LeapDef leap) sum += Part(hero, leap.Amount, leap.Damage);
            if (ability.Echo is EchoDef echo) sum += Part(hero, echo.Amount, echo.Damage);
            if (ability.Wall is WallDef wall && wall.Damage > 0) sum += Part(hero, wall.Amount, wall.Damage);
            // Nobody stays in it for all of them.
            if (ability.Resonance is ResonanceDef field) sum += Part(hero, field.Amount, field.Damage) * Math.Max(1, field.Pulses - 1);
            return sum;

            long Part(in SeenHero hero, AmountId id, int first)
            {
                var (damage, kind) = hero.DamageOf(id, first);
                return against.Left(damage, kind);
            }
        }

        /// <summary>A basic against a minion of now. All kinds of them grow alike.</summary>
        public static int LastHitDamage(in SeenHero hero, int tick) =>
            StatFormulas.Damage(hero.BasicDamage, DamageFormula.FullBp, DamageFormula.FullBp, UnitGrowth.ExtraHealthPercent(UnitKind.MeleeMinion, tick));

        /// <summary>A button against a foe who is fought now. Null for none.</summary>
        internal static BotWish? Against(BotScene scene, in SeenHero foe, bool isChase)
        {
            if (!MayPress(scene, out bool isOnlySecond) || IsBehindArms(scene, foe)) return null;
            var me = scene.Me;
            if (!isOnlySecond && BotMystic.Against(scene, foe) is BotWish mystic) return mystic;
            int distance = scene.DistanceTo(foe.Place);
            if (CanShout(scene, distance)) return Cast(scene, AbilitySlot.W, foe.Place - me.Place);
            for (int i = AbilitySlots.Count - 1; i >= 0; i--)
            {
                var slot = (AbilitySlot)i;
                if (!scene.CanPress(slot) || !(me.Def.Ability(slot) is AbilityDef ability) || isOnlySecond && !IsSecond(scene, ability)) continue;
                if (ability.Wall is WallDef wall && BotWalls.Behind(scene, foe, wall) is Vec2 shut) return Cast(scene, slot, shut);
                if (ability.Echo is EchoDef echo)
                {
                    // Where he will be when it strikes, if he goes on like that. A button for a whole minute is not for the air.
                    var trail = scene.Own.Trail!.Value;
                    if (!Echoes.Touches(trail.From, trail.To, echo.WidthMm, scene.Memory.Ahead(foe.Index, echo.LandTick), foe.Def.RadiusMm)) continue;
                    return Cast(scene, slot, foe.Place - me.Place);
                }
                if (ability.Shot is ShotDef shot)
                {
                    bool finishes = foe.Hp <= DamageOf(me, ability, new BotDefence(foe)) + foe.MaxHp * (long)shot.ExecuteBelowBp / DamageFormula.FullBp;
                    if (distance > shot.RangeMm * 2 / 3) continue;
                    // One that comes back soon is for every occasion. The big one waits until it can decide something.
                    if (ability.CooldownTicks > OftenTicks && !finishes && (distance < ClosestShotMm || foe.Hp * 100L > foe.MaxHp * 65L)) continue;
                    if (shot.HitsMinionsAndCamps && !shot.Pierces && IsCovered(scene, foe.Place, shot.WidthMm)) continue;
                    int flight = shot.ReleaseTick + (int)((long)distance * Simulation.TicksPerSecond / shot.SpeedMmPerSec);
                    return Cast(scene, slot, scene.Memory.Ahead(foe.Index, flight) - me.Place);
                }
                if (ability.Strikes is StrikeDef strikes)
                {
                    if (distance > strikes.RangeMm - 300) continue;
                    return Cast(scene, slot, foe.Place - me.Place);
                }
                if (ability.Leap.HasValue)
                {
                    if (scene.Own.MarkedId != foe.Id || !isChase && scene.DangerAt(foe.Place, minionsHelp: false).HasValue) continue;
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
                    scene.Memory.StrikeUntil = scene.Tick + StrikeAfterDashTicks;
                    return Cast(scene, slot, foe.Place - me.Place);
                }
            }
            return null;
        }

        /// <summary>A Vanguard makes everybody near him look at him. Not at the edge: until he shouts, they may take a step.</summary>
        private static bool CanShout(BotScene scene, int distance) =>
            scene.Me.Spec.Spec == SpecId.Vanguard && scene.CanPress(AbilitySlot.W)
            && distance < (scene.Me.Spec.Upgrade == UpgradeId.WarCry ? SpecTable.WarCryRadiusMm : SpecTable.ShoutRadiusMm) - 500;

        /// <summary>He is about to shout. If he took his arms down now, nobody would hear him.</summary>
        internal static bool IsAboutToShout(BotScene scene) =>
            scene.Me.Spec.Spec == SpecId.Vanguard && scene.Me.Cast is SeenCast cast && cast.Slot == AbilitySlot.W && scene.Tick - cast.StartTick <= SpecTable.ShoutTick;

        /// <summary>One of their minions stands in the way of a shot.</summary>
        private static bool IsCovered(BotScene scene, Vec2 target, int widthMm)
        {
            Vec2 way = target - scene.Me.Place;
            long length = Math.Max(1, way.Length);
            foreach (var minion in scene.View.Minions)
            {
                if (minion.IsOwn) continue;
                Vec2 there = minion.Place - scene.Me.Place;
                long along = Vec2.Dot(there, way) / length, aside = Math.Abs((long)way.X * there.Y - (long)way.Y * there.X) / length;
                if (along > 0 && along < length && aside < widthMm / 2 + LaneNumbers.Of(minion.Kind).RadiusMm) return true;
            }
            return false;
        }

        /// <summary>A strike or a piercing shot against minions or a camp, when it reaches at least this many.</summary>
        internal static BotWish? AgainstUnits(BotScene scene, Vec2 target, Func<Vec2, int, int> countWithin, int least)
        {
            if (!MayPress(scene)) return null;
            for (int i = 0; i < AbilitySlots.Count; i++)
            {
                var slot = (AbilitySlot)i;
                if (!scene.CanPress(slot) || !(scene.Me.Def.Ability(slot) is AbilityDef ability)) continue;
                // A shot that goes through them does the same as a strike. A big one is too good for them.
                int range = ability.Strikes?.RangeMm - 300
                    ?? (ability.Shot is ShotDef shot && shot.HitsMinionsAndCamps && ability.CooldownTicks <= OftenTicks ? shot.RangeMm * 2 / 3 : 0);
                if (scene.DistanceTo(target) > range || countWithin(target, 2_000) < least) continue;
                return Cast(scene, slot, target - scene.Me.Place);
            }
            return null;
        }

        /// <summary>To get away from someone: a dash, or a wall in front of him.</summary>
        internal static BotWish? GetAway(BotScene scene, Vec2 to, bool isStraight = false) =>
            (scene.JumpPlace.HasValue && MayPress(scene) ? BotMystic.JumpAway(scene) : null) ?? Escape(scene, to, isStraight) ?? (MayPress(scene) && BotWalls.Before(scene) is (AbilitySlot wall, Vec2 aim) ? Cast(scene, wall, aim) : null);

        /// <summary>A dash to get away, along the walk it is on when it goes there already.</summary>
        internal static BotWish? Escape(BotScene scene, Vec2 to, bool isStraight = false)
        {
            if (!MayPress(scene)) return null;
            for (int i = 0; i < AbilitySlots.Count; i++)
            {
                var slot = (AbilitySlot)i;
                if (!scene.CanPress(slot) || !(scene.Me.Def.Ability(slot) is AbilityDef ability) || !ability.Dash.HasValue || ability.Shot.HasValue || ability.Leap.HasValue) continue;
                return Cast(scene, slot, (isStraight ? to : scene.Own.NextTurn ?? to) - scene.Me.Place);
            }
            return null;
        }

        /// <summary>He holds a block up (ruling R101). Everyone can see that.</summary>
        internal static bool IsBlocking(in SeenHero hero) => hero.Cast is SeenCast cast && hero.Def.Ability(cast.Slot)?.Guard?.IsHeld == true;

        /// <summary>From here everything on this foe would be parried and make him stronger. Beginners do not think of it.</summary>
        internal static bool IsBehindArms(BotScene scene, in SeenHero foe) =>
            scene.HasSense && IsBlocking(foe) && Direction.TryFrom(foe.Cast!.Value.Aim, out var front)
            && Angles.WithinHalfAngle(front, scene.Me.Place - foe.Place, foe.Def.Ability(foe.Cast.Value.Slot)!.Guard!.Value.HalfAngleDegrees);

        /// <summary>Around him to his back, or for an archer a few steps away until the arms come down.</summary>
        internal static BotWish AroundArms(BotScene scene, in SeenHero foe)
        {
            Direction.TryFrom(foe.Cast!.Value.Aim, out var front);
            Vec2 way = scene.Me.Place - foe.Place;
            if (scene.IsRanged) return BotWish.Walk(scene.Me.Place + (Direction.TryFrom(way, out var away) ? away : front).Offset(AsideMm));
            // To the side it is already on.
            bool isLeft = (long)front.X * way.Y - (long)front.Y * way.X >= 0;
            var side = Direction.From(isLeft ? new Vec2(-front.Y, front.X) : new Vec2(front.Y, -front.X));
            return BotWish.Walk(foe.Place + side.Offset(AsideMm) + (-front).Offset(AsideMm / 2));
        }

        /// <summary>The button with a guard, when it can be pressed.</summary>
        internal static AbilitySlot? Guard(BotScene scene)
        {
            for (int i = 0; i < AbilitySlots.Count; i++)
                if (scene.CanPress((AbilitySlot)i) && scene.Me.Def.Ability((AbilitySlot)i)?.Guard != null) return (AbilitySlot)i;
            return null;
        }

        // A basic that is winding up refuses every cast but a guard, and so does a running cast.
        internal static bool MayPress(BotScene scene) => MayPress(scene, out bool isOnlySecond) && !isOnlySecond;

        /// <param name="isOnlySecond">It still rests after the last button, and thinks only of one that belongs to it.</param>
        private static bool MayPress(BotScene scene, out bool isOnlySecond)
        {
            isOnlySecond = scene.Tick < scene.Memory.NextPressTick;
            if (scene.Own.IsWindingUp || scene.Own.IsBusy || isOnlySecond && (scene.Tick < scene.Memory.NextChainTick || !HasSecond(scene))) return false;
            return scene.Memory.Happens(scene.Skill.PressPercent);
        }

        private static bool HasSecond(BotScene scene)
        {
            for (int i = 0; i < AbilitySlots.Count; i++)
                if (scene.CanPress((AbilitySlot)i) && scene.Me.Def.Ability((AbilitySlot)i) is AbilityDef ability && IsSecond(scene, ability)) return true;
            return false;
        }

        /// <summary>A button that is only there because of the last one, or the strike for which it has dashed up to him. The rules say whether there is a mark or a trail (<see cref="BotScene.CanPress"/>).</summary>
        private static bool IsSecond(BotScene scene, AbilityDef ability) => ability.IsSecondOfPair || ability.Strikes.HasValue && scene.Tick < scene.Memory.StrikeUntil;

        internal static BotWish Cast(BotScene scene, AbilitySlot slot, Vec2 aim)
        {
            scene.Memory.NextPressTick = scene.Tick + scene.Skill.RestTicks;
            scene.Memory.NextChainTick = scene.Tick + scene.Skill.ChainTicks;
            return BotWish.Cast(new BotAttack(slot, Miss(scene, aim)));
        }

        /// <summary>The same way, a little off to a side.</summary>
        private static Vec2 Miss(BotScene scene, Vec2 aim)
        {
            int degrees = scene.Memory.Error(scene.Skill.AimErrorDegrees);
            if (degrees == 0 || !Direction.TryFrom(aim, out var way)) return aim;
            long sin = Angles.Sin(Math.Abs(degrees)) * (degrees < 0 ? -1 : 1), cos = Angles.Cos(Math.Abs(degrees)), one = Angles.Sin(90);
            return new Vec2((int)((way.X * cos - way.Y * sin) / one), (int)((way.X * sin + way.Y * cos) / one));
        }
    }

    /// <summary>The armor and magic resist that a bot reckons with: of one hero, or about those of several.</summary>
    public readonly struct BotDefence
    {
        private readonly int _armor, _magicResist;

        public BotDefence(in SeenHero hero) => (_armor, _magicResist) = (hero.ResistTo(HitKind.Physical), hero.ResistTo(HitKind.Magic));

        private BotDefence(int armor, int magicResist) => (_armor, _magicResist) = (armor, magicResist);

        /// <summary>In the middle of all of them. None for nobody.</summary>
        public static BotDefence Of(System.Collections.Generic.IReadOnlyList<SeenHero> heroes)
        {
            int armor = 0, magicResist = 0;
            foreach (var hero in heroes)
            {
                armor += hero.ResistTo(HitKind.Physical);
                magicResist += hero.ResistTo(HitKind.Magic);
            }
            return heroes.Count == 0 ? default : new BotDefence(armor / heroes.Count, magicResist / heroes.Count);
        }

        public long Left(long damage, HitKind kind) => damage * 100 / (100 + (kind == HitKind.Physical ? _armor : kind == HitKind.Magic ? _magicResist : 0));
    }
}
