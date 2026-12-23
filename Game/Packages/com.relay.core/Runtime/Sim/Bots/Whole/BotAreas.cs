using System;

namespace Relay.Sim
{
    /// <summary>How the bots use buttons that do something to a place on the ground (<see cref="AreaDef"/>), and how they get off one that is meant for them.</summary>
    internal static class BotAreas
    {
        private const int WeakPercent = 65, OftenTicks = 15 * Simulation.TicksPerSecond, NearMm = 4_000, HuntedMm = 6_000, InsideMm = 300, OutMm = 1_500;

        /// <summary>Where to point it at a foe, from the bot. Null when it would do nothing or is worth more later.</summary>
        public static Vec2? At(BotScene scene, in SeenHero foe, AbilityDef ability, AreaDef area, bool isChase)
        {
            Vec2 there = scene.Memory.Ahead(foe.Index, area.FirstTick);
            Vec2 aim = there - scene.Me.Place;
            if (aim.Length > Reach(area)) return null;
            if (area.Damage == 0) return isChase || scene.DistanceTo(foe.Place) < NearMm ? aim : (Vec2?)null;
            // The big one waits for a foe that it can decide something about, or for two at once.
            if (ability.CooldownTicks <= OftenTicks || foe.Hp * 100L <= foe.MaxHp * (long)WeakPercent) return aim;
            int caught = 0;
            foreach (var other in scene.Foes)
                if (Ranges.InRange(there, scene.Memory.Ahead(other.Index, area.FirstTick), area.RadiusMm)) caught++;
            return caught >= 2 ? aim : (Vec2?)null;
        }

        /// <summary>How far away someone may be. One that is not too good for minions gets this too.</summary>
        public static int Reach(AreaDef area) => (area.IsStrip ? area.LengthMm : area.RangeMm + area.RadiusMm / 2) - InsideMm;

        /// <summary>For minions and camps: 0 for one that is too good for them or does nothing to them.</summary>
        public static int ReachForUnits(AbilityDef ability) =>
            ability.Area is AreaDef area && area.Damage > 0 && ability.CooldownTicks <= OftenTicks ? Reach(area) : 0;

        /// <summary>The button and where to point to slow whoever is after it. Null when nobody is or it has no such button.</summary>
        public static (AbilitySlot Slot, Vec2 Aim)? Before(BotScene scene)
        {
            if (!(scene.NearestFoe(HuntedMm) is SeenHero foe)) return null;
            for (int i = 0; i < AbilitySlots.Count; i++)
                if (scene.CanPress((AbilitySlot)i) && scene.Me.Def.Ability((AbilitySlot)i)?.Area is AreaDef area && area.Damage == 0)
                    return ((AbilitySlot)i, scene.Memory.Ahead(foe.Index, area.FirstTick) - scene.Me.Place);
            return null;
        }

        /// <summary>
        /// Off the ground that is about to hurt it, the shortest way, and not back onto it before it has. It is thrown for once for each of them. Who could not get out in
        /// time does not try, unless a dash can.
        /// </summary>
        public static BotWish? Leave(BotScene scene)
        {
            var memory = scene.Memory;
            foreach (var area in scene.View.Areas)
            {
                int left = area.StartTick + area.Def.LastTick - scene.Tick;
                if (area.Team == scene.View.Team || area.Def.Damage == 0 || left <= 0 || scene.Tick - area.StartTick < scene.Skill.ReactionTicks) continue;
                bool isInside = area.Contains(scene.Me.Place);
                if (isInside && area.CastId > memory.AnsweredAreaId)
                {
                    memory.AnsweredAreaId = area.CastId;
                    memory.LeavesArea = memory.Happens(scene.Skill.GuardPercent);
                }
                if (area.CastId != memory.AnsweredAreaId || !memory.LeavesArea) continue;

                var (way, deep) = WayOut(area, scene.Me.Place);
                Vec2 goal = scene.Me.Place + way.Offset(deep + OutMm);
                if (!isInside)
                {
                    // As far away as it could come back before it thinks again.
                    if (deep < -OutMm - scene.Me.Def.SpeedMmPerSec * scene.Skill.ThinkTicks / Simulation.TicksPerSecond) continue;
                    return scene.Own.Goal.HasValue ? BotWish.Walk(scene.Me.Place + way.Offset(InsideMm)) : default; // or it stands still
                }
                if ((long)deep * Simulation.TicksPerSecond > (long)left * scene.Me.Def.SpeedMmPerSec) return BotKit.Escape(scene, goal, isStraight: true);
                return BotWish.Walk(goal);
            }
            return null;
        }

        /// <summary>How deep he is in it: below zero for outside.</summary>
        private static (Direction Way, int DeepMm) WayOut(in GroundArea area, Vec2 place)
        {
            Vec2 off = place - area.Place;
            if (!area.Def.IsStrip) return Direction.TryFrom(off, out var away) ? (away, area.Def.RadiusMm - (int)off.Length) : (area.Aim, area.Def.RadiusMm);
            long aside = ((long)area.Aim.X * off.Y - (long)area.Aim.Y * off.X) / Direction.Scale;
            var side = Direction.From(aside >= 0 ? new Vec2(-area.Aim.Y, area.Aim.X) : new Vec2(area.Aim.Y, -area.Aim.X));
            return (side, area.Def.RadiusMm - (int)Math.Abs(aside));
        }
    }
}
