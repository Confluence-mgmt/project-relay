using System;

namespace Relay.Sim
{
    /// <summary>What happens to a running cooldown when a choice gives its button another one (SPEC section 15).</summary>
    public static class CooldownCarry
    {
        /// <summary>
        /// The part of the cooldown that is still to come stays the same part of the new one, rounded up to a whole tick.
        /// The casts left and the wait between two casts stay as they are. With several charges missing only the running
        /// one is carried, because the ones after it have not begun.
        /// </summary>
        /// <param name="tick">The tick on which the choice takes effect. A charge that is due by then stays due.</param>
        public static AbilityState Carry(AbilityState state, int tick, int oldCooldown, int newCooldown)
        {
            if (tick < 0) throw new ArgumentOutOfRangeException(nameof(tick));
            if (oldCooldown <= 0) throw new ArgumentOutOfRangeException(nameof(oldCooldown));
            if (newCooldown <= 0) throw new ArgumentOutOfRangeException(nameof(newCooldown));
            if (state.NextChargeTick <= tick) return state; // also 0: nothing runs

            long left = state.NextChargeTick - tick;
            int carried = (int)((left * newCooldown + oldCooldown - 1) / oldCooldown);
            return new AbilityState(state.Charges, tick + carried, state.NextCastTick);
        }
    }
}
