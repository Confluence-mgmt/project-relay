namespace Relay.Sim
{
    /// <summary>
    /// A block that is held (<see cref="GuardDef.IsHeld"/>, ruling R101). It is up as long as its cast runs, so the cast says all there is to know, also to a
    /// client that predicts itself.
    /// </summary>
    internal static class Blocks
    {
        /// <summary>He takes his arms down before the time is over, or a stun does.</summary>
        public static void End(WorldState world, TickData tick, HeroState hero)
        {
            ActiveCast cast = hero.Cast!.Value;
            hero.Cast = null;
            hero.Guard = null;
            CastingStage.AddEvent(world, tick, SimEventKind.CastCancelled, hero, cast.CastId, cast.Slot);
        }
    }
}
