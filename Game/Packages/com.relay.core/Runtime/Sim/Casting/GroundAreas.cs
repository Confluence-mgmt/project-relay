using System;

namespace Relay.Sim
{
    /// <summary>Where a <see cref="GroundArea"/> lies and what it does. When it goes is in <see cref="WorldState.CloseUnits"/>.</summary>
    public static class GroundAreas
    {
        private const int BackMm = 250;

        /// <summary>
        /// A strip begins at the hero. A circle lies where he points, at most <see cref="AreaDef.RangeMm"/> away, and always on the map. Walls do not matter:
        /// he does not throw it, it comes out of the ground.
        /// </summary>
        internal static GroundArea Place(WorldState world, HeroState hero, int castId, Vec2 aim, AreaDef def)
        {
            if (!Direction.TryFrom(aim, out Direction way)) way = hero.Facing;
            int far = def.IsStrip ? 0 : (int)Math.Min(aim.Length, def.RangeMm);
            while (far > 0 && !Crossroads.Contains(hero.Position + way.Offset(far))) far = Math.Max(far - BackMm, 0);
            return new GroundArea(hero.Team, hero.EntityId, castId, def, hero.Position + way.Offset(far), way, world.Tick);
        }

        /// <summary>The hero lets go of the one of this cast. It takes the damage he does now with it.</summary>
        internal static void Release(WorldState world, HeroState hero, int castId)
        {
            var areas = (GroundArea[])world.GroundAreas.Clone();
            for (int i = 0; i < areas.Length; i++)
            {
                if (areas[i].CastId != castId || areas[i].OwnerId != hero.EntityId) continue;
                var (damage, kind) = areas[i].Def.Damage > 0 ? hero.DamageOf(areas[i].Def.Amount, areas[i].Def.Damage) : default;
                areas[i] = areas[i].Released(damage, kind, hero.AttackerBp);
            }
            world.SetGroundAreas(areas);
        }

        /// <summary>All that work on this tick, on everyone hostile where he stands now.</summary>
        internal static void Work(WorldState world, TickData tick)
        {
            foreach (var area in world.GroundAreas)
            {
                if (!area.WorksOn(world.Tick)) continue;
                if (area.Def.Damage == 0)
                {
                    if (area.Def.IsTrap) Catch(world, tick, area);
                    else Hold(world, tick, area);
                    continue;
                }
                // From where its owner stands, for whoever holds a shield up against him.
                Vec2 source = world.FindHero(area.OwnerId)?.Position ?? area.Place;
                for (int i = 0; i < world.UnitCount; i++)
                {
                    UnitInfo target = world.UnitAt(i);
                    if (!target.IsAlive || target.IsStructure || !target.IsHostileTo(area.Team) || !area.Contains(target.Place)) continue;
                    tick.Hits.Add(new PendingHit(area.CastId, area.OwnerId, target.Id, area.Damage, area.AttackerBp, source - target.Place,
                        status: area.Def.Status ?? Riptide(world, area, target.Place), kind: area.Kind, canBeBlocked: false, campBp: area.Def.CampBp, amount: area.Def.Amount));
                }
            }
        }

        /// <summary>
        /// For a client that plays its own hero ahead of the server: he lets go of what he drew, and the fields that it knows of slow him there too, or he would run into
        /// one and be pulled back. Nobody is hurt.
        /// </summary>
        public static void PlayAhead(WorldState world, TickData tick)
        {
            foreach (var hero in world.Heroes)
                if (hero.IsAlive && hero.Cast is ActiveCast cast && hero.Def.Ability(cast.Slot)?.Area is AreaDef drawn && drawn.ReleaseTick == world.Tick - cast.StartTick)
                    Release(world, hero, cast.CastId);
            foreach (var area in world.GroundAreas)
                if (area.Def.Damage == 0 && area.Def.WorksOn(world.Tick - area.StartTick)) Hold(world, tick, area);
        }

        /// <summary>Of all who stand in it the one nearest to its middle, or the one with the lowest id. After that it is gone.</summary>
        private static void Catch(WorldState world, TickData tick, in GroundArea trap)
        {
            HeroState? caught = null;
            long nearest = 0;
            foreach (var hero in world.Heroes)
            {
                if (!hero.IsAlive || hero.Team == trap.Team || world.Tick < hero.ImmuneEndTick || !trap.Contains(hero.Position)) continue;
                long away = (hero.Position - trap.Place).LengthSquared;
                if (caught == null || away < nearest) (caught, nearest) = (hero, away);
            }
            if (caught == null) return;
            int castId = trap.CastId;
            world.SetGroundAreas(Array.FindAll(world.GroundAreas, a => a.CastId != castId));
            var status = trap.Def.Status!.Value;
            int ticks = StatFormulas.HeldTicks(status.Ticks, caught.Sheet?[StatKind.Tenacity] ?? 0);
            if (ticks == 0 || caught.ForSpecs is SpecHero he && SpecRules.IsSteady(he, world.Tick)) return;
            HeroEffects.AddStatus(caught, new Status(status.Kind, trap.OwnerId, status.AmountBp, world.Tick + ticks));
            tick.AddEvent(world, SimEventKind.StatusApplied, castId, trap.OwnerId, caught.EntityId, (int)status.Kind);
        }

        /// <summary>The Q of a Flood with this upgrade roots whoever stands in her glyph.</summary>
        private static HitStatus? Riptide(WorldState world, in GroundArea strip, Vec2 place)
        {
            if (strip.Def.Amount != AmountId.SableQ || world.FindHero(strip.OwnerId)?.Spec.Upgrade != UpgradeId.Riptide) return null;
            foreach (var glyph in world.GroundAreas)
                if (glyph.OwnerId == strip.OwnerId && glyph.Def.Damage == 0 && glyph.WorksOn(world.Tick) && glyph.Contains(place)) return new HitStatus(StatusKind.Root, 0, SpecTable.RiptideRootTicks);
            return null;
        }

        /// <summary>A field without damage is no hit. It is told once, when somebody comes in, and not on every tick.</summary>
        private static void Hold(WorldState world, TickData tick, in GroundArea area)
        {
            if (!(area.Def.Status is HitStatus status)) return;
            foreach (var hero in world.Heroes)
            {
                if (!hero.IsAlive || hero.Team == area.Team || world.Tick < hero.ImmuneEndTick || !area.Contains(hero.Position) || hero.ForSpecs is SpecHero me && SpecRules.IsSteady(me, world.Tick)) continue;
                int source = area.OwnerId;
                bool isNew = !Array.Exists(hero.Statuses, s => s.Kind == status.Kind && s.SourceId == source && s.AmountBp == status.AmountBp);
                HeroEffects.AddStatus(hero, new Status(status.Kind, source, status.AmountBp, world.Tick + status.Ticks));
                if (isNew) tick.AddEvent(world, SimEventKind.StatusApplied, area.CastId, source, hero.EntityId, (int)status.Kind);
            }
        }
    }
}
