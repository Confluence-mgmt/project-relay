using System;

namespace Relay.Sim
{
    /// <summary>
    /// Whether a button that cannot start its cast on this very tick waits for its turn, or is refused at once. The server decides by this, and a
    /// client that wants to know what waits asks the same question, because no snapshot says it.
    /// </summary>
    public static class KeptCasts
    {
        /// <summary>
        /// The first tick on which the running cast lets this hero start another one. 0 when it does not hold him: he may leave a held block
        /// (ruling R101) and the brace after a block (ruling R72) at any time.
        /// </summary>
        public static int HeldUntil(HeroDef hero, AbilitySlot slot, int startTick, bool dashStopped)
        {
            if (!(hero.Ability(slot) is AbilityDef ability) || ability.Guard?.IsHeld == true || (dashStopped && Braces.LetsGo(ability))) return 0;
            return startTick + ability.ControlTick;
        }

        /// <summary>The first tick on which nothing but a missing charge forbids this button.</summary>
        public static int FreeAt(int heldUntil, int disabledUntil, AbilityState state) => Math.Max(Math.Max(heldUntil, disabledUntil), state.NextCastTick);

        /// <summary>
        /// Null when a press on this tick is cast at once or waits. It waits through all of his own running cast, but only through the last
        /// <see cref="CastingStage.BufferTicks"/> of a stun, a root or the ticks between two charges. It never waits for a charge that would not be there.
        /// </summary>
        /// <param name="now">The tick of the press.</param>
        /// <param name="heldUntil">See <see cref="HeldUntil"/>. A tick that is over counts as 0.</param>
        /// <param name="disabledUntil">The end of the stun, or for E also of the root, that he is in. 0 without one.</param>
        /// <param name="state">Of this button.</param>
        public static CastRefusalReason? WhyNot(int now, int heldUntil, int disabledUntil, AbilityState state)
        {
            if (disabledUntil > Math.Max(now + CastingStage.BufferTicks, heldUntil)) return CastRefusalReason.Disabled;
            int free = FreeAt(heldUntil, disabledUntil, state);
            if (heldUntil <= now && now < free - CastingStage.BufferTicks) return CastRefusalReason.NotReady;
            return HasCharge(Math.Max(now, free), state) ? (CastRefusalReason?)null : CastRefusalReason.NotReady;
        }

        /// <summary>Why something that waits already waits no longer. Null when it still does, or when its turn has come.</summary>
        /// <param name="keptThrough">The <paramref name="disabledUntil"/> of the press.</param>
        /// <param name="stunnedUntil">As <paramref name="disabledUntil"/>, without roots. A new stun ends the waiting even when it is over in time (ruling R73).</param>
        /// <param name="heldUntil">As in <see cref="WhyNot"/>.</param>
        /// <param name="disabledUntil">As in <see cref="WhyNot"/>.</param>
        /// <param name="state">As in <see cref="WhyNot"/>.</param>
        public static CastRefusalReason? WhyNoLonger(int keptThrough, int heldUntil, int stunnedUntil, int disabledUntil, AbilityState state)
        {
            if (stunnedUntil > keptThrough || disabledUntil > Math.Max(keptThrough, heldUntil)) return CastRefusalReason.Disabled;
            return HasCharge(FreeAt(heldUntil, disabledUntil, state), state) ? (CastRefusalReason?)null : CastRefusalReason.NotReady;
        }

        private static bool HasCharge(int free, AbilityState state) => state.Charges > 0 || (state.NextChargeTick != 0 && state.NextChargeTick <= free);
    }
}
