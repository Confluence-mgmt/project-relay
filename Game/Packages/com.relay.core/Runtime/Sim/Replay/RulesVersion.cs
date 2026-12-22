namespace Relay.Sim
{
    /// <summary>The name of the rules this code plays by. A replay from other rules is incompatible (SPEC section 24).</summary>
    public static class RulesVersion
    {
        /// <summary>
        /// Change this with every change after which an old match would play out differently, or its checksums would:
        /// a rule, a number, a field of the state. The pinned checksums in SimulationTests
        /// and JinwooTests change at the same moments.
        /// If it is forgotten, old replays are reported as different instead of incompatible.
        /// </summary>
<<<<<<< HEAD
        public const string Current = "relay-1.13";
=======
        public const string Current = "relay-1.14";
>>>>>>> origin/claude/T-059-full-match-network
    }
}
