using System;

namespace Relay.Sim
{
    /// <summary>
    /// The leap to a marked hero (<see cref="LeapDef"/>). It takes the same time whatever the distance, so whoever is marked always has the same moment to
    /// block it. It follows him, but no faster than its whole distance in its whole time: from far away a dash still gets out of it.
    /// </summary>
    internal static class Leaps
    {
        /// <summary>Someone is marked, his team sees him, and he is near enough. For the player all of this is one and the same answer.</summary>
        public static bool TryAim(WorldState world, TickData tick, HeroState hero, DashDef dash, out HeroState target)
        {
            target = hero;
            if (!(hero.Mark is HeroMark mark) || !(world.FindHero(mark.TargetId) is HeroState marked) || !IsSeen(world, tick, hero, marked)) return false;
            target = marked;
            return Ranges.InRange(hero.Position, marked.Position, dash.DistanceMm);
        }

        public static void Start(HeroState hero, HeroState target, DashDef dash, LeapDef leap, int now) =>
            hero.Trail = new LeapTrail(target.EntityId, hero.Position, hero.Position, target.Position, now + dash.FirstTick + dash.Ticks + leap.TrailTicks);

        /// <summary>Everyone in a leap turns to where his target is now. Before anyone moves, so that no seat is first.</summary>
        public static void Follow(WorldState world, TickData tick)
        {
            foreach (var hero in world.Heroes)
            {
                if (!hero.IsAlive || !(hero.Cast is ActiveCast cast) || cast.DashStopped || !(hero.Trail is LeapTrail trail)) continue;
                AbilityDef ability = CastingStage.DefOf(hero, cast);
                if (!ability.Leap.HasValue || ability.Dash?.MovesOn(world.Tick - cast.StartTick) != true) continue;
                if (world.FindHero(trail.TargetId) is HeroState target && IsSeen(world, tick, hero, target)) hero.Trail = trail = trail.Toward(target.Position);
                if (!Direction.TryFrom(trail.Goal - hero.Position, out Direction way)) continue;
                hero.Facing = way;
                hero.Cast = cast.Toward(way);
            }
        }

        /// <summary>An even share of what is left, up to where the two would touch.</summary>
        public static Vec2 StepOn(WorldState world, HeroState hero, DashDef dash, int castTick)
        {
            if (!dash.MovesOn(castTick) || !(hero.Trail is LeapTrail trail) || !Direction.TryFrom(trail.Goal - hero.Position, out Direction way)) return default;
            int touching = hero.Def.RadiusMm + (world.FindHero(trail.TargetId)?.Def.RadiusMm ?? 0);
            long squared = (trail.Goal - hero.Position).LengthSquared, length = IntMath.Sqrt(squared);
            long gap = (length * length < squared ? length + 1 : length) - touching; // so that a rounded length never ends in him
            if (gap <= 0) return default;
            int left = dash.LastTick - castTick + 1;
            return way.Offset((int)Math.Min((gap + left - 1) / left, dash.DistanceMm / dash.Ticks));
        }

        /// <summary>After everyone has moved: remembers how far it came, and on the last tick hits the marked one, if he is still near.</summary>
        public static void Land(WorldState world, TickData tick, HeroState hero, ActiveCast cast, DashDef dash, LeapDef leap, int castTick)
        {
            if (!dash.MovesOn(castTick) || !(hero.Trail is LeapTrail trail)) return;
            hero.Trail = trail.UpTo(hero.Position);
            if (castTick != dash.LastTick) return;
            CastingStage.AddEvent(world, tick, SimEventKind.CastReleased, hero, cast.CastId, cast.Slot);
            if (leap.WayBackTicks > 0) Beacons.MarkWayBack(world, hero, trail.From, leap);
            if (!(world.FindHero(trail.TargetId) is HeroState target) || !target.IsAlive || !Ranges.InRange(hero.Position, target.Position, leap.ReachMm)) return;
            var (damage, kind) = hero.DamageOf(leap.Amount, leap.Damage);
            tick.Hits.Add(new PendingHit(cast.CastId, hero.EntityId, target.EntityId, damage, hero.AttackerBp, hero.Position - target.Position, kind: kind, amount: leap.Amount));
        }

        internal static bool IsSeen(WorldState world, TickData tick, HeroState hero, HeroState target) =>
            target.IsAlive && TeamSight.Sees(world, tick.Sight, hero.Team, target.Position, Vision.IsRevealed(target.BrushRevealEndTick, world.Tick));
    }
}
