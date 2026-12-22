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
            // Removing a shot makes a new array, so this loop still sees every shot once.
            foreach (var shot in world.Projectiles)
            {
                Vec2 from = shot.PositionAt(world.Tick), to = shot.PositionAt(world.Tick + 1);
                ImpactTime? wall = tick.Terrain.StopsShot(from, to, out ImpactTime wallTime) ? wallTime : (ImpactTime?)null;
                bool isOver = wall.HasValue || shot.DistanceAt(world.Tick + 1) >= shot.Shot.RangeMm;

                // One target per turn, earliest first. The shot remembers each, so the next turn finds the one after it.
                while (NextTouched(world, tick, shot, from, to, wall, out ImpactTime time) is HeroState target)
                {
                    tick.Hits.Add(new PendingHit(shot.CastId, shot.OwnerId, target.EntityId, shot.Shot.Damage, shot.AttackerBp,
                        (-shot.Direction).Offset(1000), time, shot.Shot.ExecuteBelowBp));
                    shot.RememberHit(target.EntityId);
                    if (shot.Shot.Pierces) continue;
                    isOver = true;
                    break;
                }

                if (isOver) world.RemoveProjectile(shot.Id);
            }
        }

        /// <summary>The first hero it touches on this tick, not later than the wall, that it has not hit yet. Null when there is none.</summary>
        private static HeroState? NextTouched(WorldState world, TickData tick, Projectile shot, Vec2 from, Vec2 to, ImpactTime? wall, out ImpactTime first)
        {
            HeroState? found = null;
            first = default;
            // In order of entity id, and only an earlier touch replaces the one found, so the lowest id wins a tie.
            foreach (var hero in world.Heroes)
            {
                if (!hero.IsAlive || hero.Team != shot.TargetTeam || System.Array.IndexOf(shot.HitIds, hero.EntityId) >= 0) continue;

                // As seen from the hero, who then stands still, the shot also makes the hero's own move backwards.
                Vec2 start = tick.StartPositions[hero.Seat];
                Vec2 heroMove = hero.Position - start;
                if (!Sweep.TryHit(from, to - heroMove, start, shot.Shot.WidthMm / 2 + hero.Def.RadiusMm, out ImpactTime time)) continue;
                if (time > wall || (found != null && time >= first)) continue; // without a wall the first part is false
                found = hero;
                first = time;
            }
            return found;
        }
    }
}
