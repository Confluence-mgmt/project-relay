namespace Relay.Sim
{
    /// <summary>What was hit or killed, as far as gold and experience care.</summary>
    public enum UnitKind
    {
        Hero = 1,
        MeleeMinion = 2,
        RangedMinion = 3,

        /// <summary>From a normal wave or from the boss.</summary>
        SiegeRam = 4,

        Camp = 5,
        Boss = 6,
        Gate = 7,
        Core = 8,
    }
}
