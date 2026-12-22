namespace Relay.Sim
{
    /// <summary>Gold, ranks, fountains, death and return. Empty until T-053.</summary>
    public sealed class EconomyStage : IEconomyStage
    {
        public void ReturnHeroes(WorldState world, TickData tick) { }
        public void RunFountains(WorldState world, TickData tick) { }
        public void Settle(WorldState world, TickData tick) { }
    }
}
