namespace Relay.Sim
{
    /// <summary>
    /// Who gets marked by a strike with <see cref="StrikeDef.MarkTicks"/>: of all enemy heroes whom a cast has hit and who did not block it, the nearest one of
    /// its first hit, or the one with the lowest id. A hero marks one at a time, so an older mark is gone.
    /// </summary>
    internal static class Marks
    {
        /// <summary>After all hits of a tick, so that no order of them matters.</summary>
        public static void Settle(WorldState world, TickData tick)
        {
            foreach (var hero in world.Heroes)
            {
                PendingHit? nearest = null;
                foreach (var hit in tick.Marking)
                {
                    if (hit.SourceId != hero.EntityId || hero.Mark?.CastId == hit.CastId || world.FindHero(hit.TargetId)?.IsAlive != true) continue;
                    if (nearest is PendingHit other && (other.ToSource.LengthSquared, other.TargetId).CompareTo((hit.ToSource.LengthSquared, hit.TargetId)) <= 0) continue;
                    nearest = hit;
                }
                if (nearest is PendingHit first && hero.IsAlive)
                {
                    hero.Mark = new HeroMark(first.TargetId, first.CastId, world.Tick + first.MarkTicks);
                    tick.AddEvent(world, SimEventKind.Marked, first.CastId, hero.EntityId, first.TargetId, first.MarkTicks);
                }
                if (hero.Mark is HeroMark mark && world.FindHero(mark.TargetId)?.IsAlive != true) hero.Mark = null;
            }
        }
    }
}
