namespace Relay.Sim
{
    /// <summary>
    /// Stands in for casting and shots until T-027 connects the real stages. Nobody can cast, so nothing has to happen.
    /// </summary>
    internal sealed class NoAbilities : ICastingStage, IProjectileStage
    {
        public void StartCasts(WorldState world, TickData tick) { }
        public void MoveDashes(WorldState world, TickData tick) { }
        public void ReleaseCasts(WorldState world, TickData tick) { }
        public void FlyShots(WorldState world, TickData tick) { }
    }
}
