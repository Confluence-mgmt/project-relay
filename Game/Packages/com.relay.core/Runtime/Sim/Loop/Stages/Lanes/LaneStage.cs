namespace Relay.Sim
{
    /// <summary>Waves, minions, gates and cores. Empty until T-051: whatever stands on the roads only stands there.</summary>
    public sealed class LaneStage : ILaneStage
    {
        public void SpawnWaves(WorldState world, TickData tick) { }
        public void Act(WorldState world, TickData tick) { }
        public void AfterHits(WorldState world, TickData tick) { }
    }
}
