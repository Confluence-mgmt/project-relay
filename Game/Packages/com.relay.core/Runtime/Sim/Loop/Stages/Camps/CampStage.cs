namespace Relay.Sim
{
    /// <summary>The jungle. Empty until T-052: no camp ever comes.</summary>
    public sealed class CampStage : ICampStage
    {
        public void Act(WorldState world, TickData tick) { }
        public void AfterHits(WorldState world, TickData tick) { }
    }
}
