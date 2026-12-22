using Relay.Protocol;
using Relay.Sim;

namespace Relay.Game
{
    /// <summary>
    /// The skill that was pressed a little too early and waits for its turn. The server keeps it (rulings R20 and R38) but does not say
    /// so, therefore this follows the same rules: a click to walk or attack leaves it alone, only another skill, stop, hold, a stun
    /// or death takes it away. It is only a sign on a button. Whether the skill is cast is up to the server.
    /// </summary>
    public sealed class WaitingSkill
    {
        /// <summary>The server never keeps one for longer than four ticks. The rest is the way there and back.</summary>
        public const double LongestSeconds = 1;

        private int readBefore;
        private double pressedAt;

        /// <summary>Null when none waits.</summary>
        public AbilitySlot? Slot { get; private set; }

        /// <summary>Where the cursor was.</summary>
        public MapPoint Cursor { get; private set; }

        /// <summary>The player gave an order, and it goes to the server.</summary>
        /// <param name="verb">Which.</param>
        /// <param name="lastSequence"><see cref="SnapshotMessage.LastSequence"/> of the newest snapshot.</param>
        /// <param name="seconds">Now, from any starting point.</param>
        /// <param name="cursor">For a skill.</param>
        public void Order(Verb verb, int lastSequence, double seconds, MapPoint cursor = default)
        {
            if (verb == Verb.Move || verb == Verb.AttackTarget) return;
            Slot = AbilitySlots.Of(verb);
            Cursor = cursor;
            readBefore = lastSequence;
            pressedAt = seconds;
        }

        /// <summary>The server said that the own hero has cast this.</summary>
        public void Started(AbilitySlot slot)
        {
            if (Slot == slot) Slot = null;
        }

        /// <summary>The server refused an order.</summary>
        public void Refused(OrderRefusedMessage refused)
        {
            // One it had read before the button was pressed was about something else, and so are refused clicks.
            bool isSkill = refused.Reason == OrderRefusal.NoAbility || refused.Reason == OrderRefusal.NotReady
                || refused.Reason == OrderRefusal.Busy || refused.Reason == OrderRefusal.Disabled || refused.Reason == OrderRefusal.TooMany;
            if (isSkill && refused.Sequence > readBefore) Slot = null;
        }

        /// <summary>Call it every frame.</summary>
        public void Update(SnapshotMessage newest, int heroId, double seconds)
        {
            if (Slot == null || newest == null) return;
            bool isDead = !Interpolation.TryFind(newest, heroId, out var hero) || hero.Hp <= 0;
            bool isStunned = false;
            if (newest.Own != null)
                foreach (var status in newest.Own.Statuses) isStunned |= status.Kind == StatusKind.Stun && status.EndTick > newest.Tick;
            if (isDead || isStunned || seconds - pressedAt > LongestSeconds) Slot = null;
        }
    }
}
