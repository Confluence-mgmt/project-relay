namespace Relay.Sim
{
    /// <summary>Whether the match is over, and the ring of overtime. Empty until T-054.</summary>
    public sealed class EndingStage : IEndingStage
    {
        public void Judge(WorldState world, TickData tick) { }
    }
}
