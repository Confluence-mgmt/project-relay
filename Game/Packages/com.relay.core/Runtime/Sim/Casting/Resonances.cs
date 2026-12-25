using System;

namespace Relay.Sim
{
    /// <summary>Where a field lies and what its beats do (SPEC sections 15 and 38).</summary>
    public static class Resonances
    {
        /// <summary>Where he points, at most as far as it reaches. It lies on any ground, also over walls: it counts who stands in it, and nothing else.</summary>
        internal static Resonance Place(WorldState world, HeroState hero, int castId, Vec2 aim, ResonanceDef def)
        {
            if (!Direction.TryFrom(aim, out Direction way)) way = hero.Facing;
            Vec2 place = Crossroads.OntoMap(hero.Position + way.Offset((int)Math.Min(aim.Length, def.RangeMm)));
            return new Resonance(hero.Team, hero.EntityId, castId, place, world.Tick + def.StartTick, def.EveryTicks, def.Pulses, def.RadiusMm, hero.AttackerBp,
                hero.DamageOf(def.Amount, def.Damage), hero.HealOf(def.HealAmount, def.Heal));
        }

        /// <summary>Its middle and four places on its edge: whoever sees one of them sees the field.</summary>
        public static Vec2[] PointsOf(in Resonance field) => new[] { field.Place, Edge(field, 1, 0), Edge(field, -1, 0), Edge(field, 0, 1), Edge(field, 0, -1) };

        private static Vec2 Edge(in Resonance field, int x, int y) => Crossroads.OntoMap(field.Place + new Vec2(x * field.RadiusMm, y * field.RadiusMm));

        /// <summary>The beats of this tick, against where everybody stands now.</summary>
        internal static void Beat(WorldState world, TickData tick)
        {
            foreach (var field in world.Resonances)
            {
                if (!field.BeatsOn(world.Tick)) continue;
                for (int i = 0; i < world.UnitCount; i++)
                {
                    UnitInfo unit = world.UnitAt(i);
                    if (!unit.IsAlive || unit.IsStructure || !Ranges.InRange(field.Place, unit.Place, field.RadiusMm)) continue;
                    if (unit.IsHostileTo(field.Team))
                        tick.Hits.Add(new PendingHit(field.CastId, field.OwnerId, unit.Id, field.Hit.Damage, field.AttackerBp, field.Place - unit.Place, kind: field.Hit.Kind, canBeBlocked: false,
                            amount: world.FindHero(field.OwnerId)?.Kit.R?.Resonance?.Amount ?? default));
                    else if (unit.IsHero) tick.Heals.Add(new PendingHeal(field.CastId, field.OwnerId, unit.Id, field.Heal));
                }
            }
        }
    }
}
