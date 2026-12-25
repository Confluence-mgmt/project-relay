namespace Relay.Sim
{
    /// <summary>
    /// Flies the shots and finds whom they touch. What a hit then does is up to <see cref="ICombatStage.ResolveHits"/>.
    /// The rules are in Stages.cs.
    /// </summary>
    public sealed class ProjectileStage : IProjectileStage
    {
        public void FlyShots(WorldState world, TickData tick)
        {
            FlyStraight(world, tick);
            foreach (var shot in world.FollowingShots) Follow(world, tick, shot);
        }

        private static void Follow(WorldState world, TickData tick, FollowingShot shot)
        {
            if (!world.TryFind(shot.TargetId, out UnitInfo target) || !target.IsAlive
                || !TeamSight.Sees(world, tick.Sight, shot.OwnerTeam, target, fallenHeroId: shot.OwnerId))
            {
                GiveUp(world, tick, shot);
                return;
            }

            Vec2 from = shot.Position, start = tick.SweptFrom(target);
            Vec2 next = shot.NextPlace(target.Place);
            bool isLeaving = IsLeavingItsStructure(world, shot, from);
            bool hits = Touches(tick, target, start, from, FollowingShot.Whole(next), isLeaving, out ImpactTime time, out bool isStopped);
            // It would fly past the place where the target ends up, but does not: it waits there.
            if (!hits && shot.Reaches(target.Place))
                hits = Touches(tick, target, start, from, target.Place, isLeaving, out time, out isStopped);

            if (hits)
            {
                tick.Hits.Add(new PendingHit(shot.CastId, shot.OwnerId, target.Id, shot.Damage, shot.AttackerBp, from - start, time,
                    canBeBlocked: shot.CanBeBlocked, way: HitWay.Basic, distanceSquared: shot.DistanceSquared, isSecond: shot.IsSecond));
                world.RemoveFollowingShot(shot.Id);
            }
            else if (isStopped || world.Tick + 1 >= shot.StartTick + FollowingShot.LifeTicks) GiveUp(world, tick, shot);
            else shot.FlyTo(next);
        }

        /// <summary>True when a shot on this way touches the target, who moves too, before terrain stops it or at that very moment.</summary>
        private static bool Touches(TickData tick, in UnitInfo target, Vec2 start, Vec2 from, Vec2 to, bool isLeaving, out ImpactTime time, out bool isStopped)
        {
            isStopped = tick.Terrain.StopsShot(from, to, out ImpactTime wall) && !isLeaving;
            // What a standing gate or core is made of is terrain too, but whoever aims at it has arrived there.
            if (isStopped && target.IsStructure && IsAt(target, Along(from, to, wall))) isStopped = false;
            return Sweep.TryHit(from, to - (target.Place - start), start, target.RadiusMm, out time) && !(isStopped && time > wall);
        }

        /// <summary>
        /// True while the shot of a gate or core begins its tick within it. It starts at the center (SPEC section 38), and its own walls do
        /// not stop it. Around each structure is more open ground than a shot flies in a tick, so no other wall is skipped.
        /// </summary>
        private static bool IsLeavingItsStructure(WorldState world, FollowingShot shot, Vec2 from) =>
            EntityIds.IsStructure(shot.OwnerId) && world.TryFind(shot.OwnerId, out UnitInfo owner) && IsAt(owner, from);

        /// <summary>Its ground is made of squares, and their corners reach a little further than its radius.</summary>
        private static bool IsAt(in UnitInfo structure, Vec2 place) => Ranges.InRange(structure.Place, place, structure.RadiusMm + NavGrid.CellMm);

        private static Vec2 Along(Vec2 from, Vec2 to, ImpactTime time) => from + new Vec2(
            (int)IntMath.DivRound(((long)to.X - from.X) * time.Numerator, ImpactTime.Denominator),
            (int)IntMath.DivRound(((long)to.Y - from.Y) * time.Numerator, ImpactTime.Denominator));

        private static void GiveUp(WorldState world, TickData tick, FollowingShot shot)
        {
            tick.AddEvent(world, SimEventKind.Miss, shot.CastId, shot.OwnerId, shot.TargetId);
            world.RemoveFollowingShot(shot.Id);
        }

        private static void FlyStraight(WorldState world, TickData tick)
        {
            // Removing a shot makes a new array, so this loop still sees every shot once.
            foreach (var shot in world.Projectiles)
            {
                Vec2 from = shot.PositionAt(world.Tick), to = shot.PositionAt(world.Tick + 1);
                ImpactTime? wall = tick.Terrain.StopsShot(from, to, out ImpactTime wallTime) ? wallTime : (ImpactTime?)null;
                bool isOver = wall.HasValue || shot.DistanceAt(world.Tick + 1) >= shot.Shot.RangeMm;

                HealingShots.Touch(world, tick, shot, from, to, wall);

                // One target per turn, earliest first. The shot remembers each, so the next turn finds the one after it.
                while (NextTouched(world, tick, shot, from, to, wall, out ImpactTime time) is UnitInfo target)
                {
                    var (damage, kind) = shot.HitIds.Length == 0 ? shot.First : shot.Later;
                    tick.Hits.Add(new PendingHit(shot.CastId, shot.OwnerId, target.Id, damage, shot.AttackerBp,
                        (-shot.Direction).Offset(1000), time, shot.Shot.ExecuteBelowBp,
                        kind: kind, canBeBlocked: shot.CanBeBlocked, campBp: shot.Shot.CampBp, wave: shot.Wave, amount: shot.HitIds.Length == 0 ? shot.Shot.Amount : shot.Shot.LaterAmount,
                        isSecond: Lances.IsSecond(world.FindHero(shot.OwnerId), shot.CastId)));
                    shot.RememberHit(target.Id);
                    if (shot.Shot.Pierces) continue;
                    isOver = true;
                    break;
                }

                if (isOver) world.RemoveProjectile(shot.Id);
            }
        }

        /// <summary>The first target it touches on this tick, not later than the wall, that it has not hit yet. Null when there is none.</summary>
        private static UnitInfo? NextTouched(WorldState world, TickData tick, Projectile shot, Vec2 from, Vec2 to, ImpactTime? wall, out ImpactTime first)
        {
            UnitInfo? found = null;
            first = default;
            long nearest = 0;
            // In order of entity id, heroes first, and only an earlier touch replaces the one found, so the lowest id wins a tie. But not in a shot for both
            // teams, or it would always be blue: whoever stands next to it when the tick begins is touched at once, and of those it takes the nearest.
            int count = shot.Shot.HitsMinionsAndCamps ? world.UnitCount : world.Heroes.Length;
            for (int i = 0; i < count; i++)
            {
                UnitInfo unit = world.UnitAt(i);
                // A camp is nobody's, so it is hostile to all.
                if (!unit.IsAlive || unit.IsStructure || (shot.TargetTeam.HasValue && unit.Team.HasValue && unit.Team != shot.TargetTeam)
                    || System.Array.IndexOf(shot.HitIds, unit.Id) >= 0) continue;

                // As seen from the unit, which then stands still, the shot also makes the unit's own move backwards.
                Vec2 start = tick.SweptFrom(unit);
                Vec2 move = unit.Place - start;
                if (!Sweep.TryHit(from, to - move, start, shot.Shot.WidthMm / 2 + unit.RadiusMm, out ImpactTime time)) continue;
                if (time > wall) continue; // false without a wall
                long distance = (start - from).LengthSquared;
                if (found.HasValue && (time > first || (time == first && (shot.TargetTeam.HasValue || distance >= nearest)))) continue;
                found = unit;
                first = time;
                nearest = distance;
            }
            return found;
        }
    }
}
