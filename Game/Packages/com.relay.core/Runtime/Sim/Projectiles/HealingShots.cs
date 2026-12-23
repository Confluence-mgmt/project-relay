namespace Relay.Sim
{
    /// <summary>A shot that also heals the first friend it touches (<see cref="ShotDef.Heal"/>). It passes him and flies on.</summary>
    internal static class HealingShots
    {
        /// <param name="wall">When it ends at a wall on this tick. Null: it does not.</param>
        public static void Touch(WorldState world, TickData tick, Projectile shot, Vec2 from, Vec2 to, ImpactTime? wall)
        {
            if (shot.Heal == 0 || shot.HasHealed || !(world.FindHero(shot.OwnerId) is HeroState owner)) return;
            HeroState? found = null;
            ImpactTime first = default;
            foreach (var friend in world.Heroes)
            {
                if (friend == owner || friend.Team != owner.Team || !friend.IsAlive) continue;
                Vec2 start = tick.SweptFrom(friend), move = friend.Position - start;
                if (!Sweep.TryHit(from, to - move, start, shot.Shot.WidthMm / 2 + friend.Def.RadiusMm, out ImpactTime time) || time > wall || found != null && time >= first) continue;
                (found, first) = (friend, time);
            }
            if (found == null) return;
            shot.RememberHeal();
            tick.Heals.Add(new PendingHeal(shot.CastId, shot.OwnerId, found.EntityId, shot.Heal));
        }
    }
}
