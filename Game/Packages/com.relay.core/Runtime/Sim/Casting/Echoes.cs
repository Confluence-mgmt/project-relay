using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>The afterimage of a leap (<see cref="EchoDef"/>).</summary>
    public static class Echoes
    {
        /// <summary>The leap is his until the afterimage strikes, however little or much of its time was left. After that it is used up.</summary>
        internal static void Start(HeroState hero, EchoDef echo, int now) => hero.Trail = hero.Trail!.Value.Until(now + echo.LandTick + 1);

        internal static void Land(WorldState world, TickData tick, HeroState hero, ActiveCast cast, EchoDef echo)
        {
            if (!(hero.Trail is LeapTrail trail)) return;
            var (damage, kind) = hero.DamageOf(echo.Amount, echo.Damage);
            for (int i = 0; i < world.UnitCount; i++)
            {
                UnitInfo target = world.UnitAt(i);
                if (!target.IsAlive || target.IsStructure || !target.IsHostileTo(hero.Team) || !Touches(trail.From, trail.To, echo.WidthMm, target.Place, target.RadiusMm)) continue;
                tick.Hits.Add(new PendingHit(cast.CastId, hero.EntityId, target.Id, damage, hero.AttackerBp, trail.From - target.Place, kind: kind, canBeBlocked: false, amount: echo.Amount));
            }
            CastingStage.AddEvent(world, tick, SimEventKind.CastReleased, hero, cast.CastId, cast.Slot);
        }

        /// <summary>All that lie on the ground now, one for each hero at most. Whoever sees one can walk out of it.</summary>
        public static IEnumerable<GroundStrip> Of(WorldState world)
        {
            foreach (var hero in world.Heroes)
                if (hero.IsAlive && hero.Trail is LeapTrail trail && hero.Cast is ActiveCast cast && CastingStage.DefOf(hero, cast).Echo is EchoDef echo && cast.StartTick + echo.LandTick >= world.Tick)
                    yield return new GroundStrip(hero.Team, trail.From, trail.To, echo.WidthMm, cast.StartTick, cast.StartTick + echo.LandTick);
        }

        /// <summary>Whether a body on this place is hit by the strip between the two places. It is round at both ends, like the hero who left it.</summary>
        public static bool Touches(Vec2 from, Vec2 to, int widthMm, Vec2 place, int radiusMm)
        {
            Vec2 way = to - from, there = place - from;
            long along = Vec2.Dot(there, way), length = way.LengthSquared, reach = widthMm / 2 + radiusMm;
            if (along <= 0 || length == 0) return there.LengthSquared <= reach * reach;
            if (along >= length) return (place - to).LengthSquared <= reach * reach;
            long aside = Math.Abs((long)way.X * there.Y - (long)way.Y * there.X); // times the length of the way
            return aside <= IntMath.Sqrt(length * reach * reach);
        }
    }

    /// <summary>A strip on the ground on which something will strike in a moment, round at both ends (<see cref="Echoes.Touches"/>).</summary>
    public readonly struct GroundStrip
    {
        public GroundStrip(Team team, Vec2 from, Vec2 to, int widthMm, int startTick, int landTick) =>
            (Team, From, To, WidthMm, StartTick, LandTick) = (team, from, to, widthMm, startTick, landTick);

        /// <summary>Of its owner. It hurts the other one.</summary>
        public Team Team { get; }

        public Vec2 From { get; }
        public Vec2 To { get; }

        /// <summary>The full width.</summary>
        public int WidthMm { get; }

        /// <summary>From here on it can be seen.</summary>
        public int StartTick { get; }

        /// <summary>It strikes on this tick.</summary>
        public int LandTick { get; }
    }
}
