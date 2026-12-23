namespace Relay.Sim
{
    /// <summary>The four buttons. The number is the place in <see cref="HeroState.Abilities"/>, and it goes into events.</summary>
    public enum AbilitySlot
    {
        Q = 0,
        W = 1,
        E = 2,
        R = 3,
    }

    public static class AbilitySlots
    {
        public const int Count = 4;

        /// <summary>The button a cast verb presses. Null for every other verb, known or not.</summary>
        public static AbilitySlot? Of(Verb verb) => verb switch
        {
            Verb.CastQ => AbilitySlot.Q,
            Verb.CastW => AbilitySlot.W,
            Verb.CastE => AbilitySlot.E,
            Verb.CastR => AbilitySlot.R,
            _ => null,
        };
    }
}
