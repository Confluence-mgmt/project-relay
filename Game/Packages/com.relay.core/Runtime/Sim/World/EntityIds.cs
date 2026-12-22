namespace Relay.Sim
{
    /// <summary>Everything that can be hit has an entity id above zero. The hero in seat s is entity s + 1.</summary>
    public static class EntityIds
    {
        /// <summary>Stands for "no target" in commands, orders and events.</summary>
        public const int None = 0;
    }
}
