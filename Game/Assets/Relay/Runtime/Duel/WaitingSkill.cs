using System;
using Relay.Client;
using Relay.Protocol;
using Relay.Sim;
using OwnHero = Relay.Client.OwnHero; // the bots have one too

namespace Relay.Game
{
    /// <summary>
    /// The skill that was pressed and has not been answered yet, or that was pressed a little too early and waits for its turn. The
    /// server keeps it but does not say so, therefore this asks the same rules (<see cref="KeptCasts"/>): it waits through his own cast or
    /// the end of a stun, a click to walk or attack leaves it alone, and so does a skill that is refused. Only another skill, stop,
    /// hold, a stun or death takes it away. It is only a sign on a button. Whether the skill is cast is up to the server.
    /// </summary>
    public sealed class WaitingSkill
    {
        /// <summary>Longer than any cast of his own holds a hero (1.9 s) and the way there and back.</summary>
        public const double LongestSeconds = 3;

        private readonly Func<HeroDef> kit;
        private int readBefore, stunnedUntil, refusalsToCome;
        private double pressedAt;

        /// <param name="kit">Of the own hero. Null: Jinwoo's.</param>
        public WaitingSkill(Func<HeroDef> kit = null) => this.kit = kit ?? (() => HeroKit.Guess);

        /// <summary>Null when none waits.</summary>
        public AbilitySlot? Slot { get; private set; }

        /// <summary>Where the cursor was.</summary>
        public MapPoint Cursor { get; private set; }

        /// <summary>The player gave an order, and it goes to the server.</summary>
        /// <param name="verb">Which.</param>
        /// <param name="newest">The newest snapshot.</param>
        /// <param name="own">Knows of a cast that the server has not told about yet. Null for a client without the rules.</param>
        /// <param name="seconds">Now, from any starting point.</param>
        /// <param name="cursor">For a skill.</param>
        public void Order(Verb verb, SnapshotMessage newest, OwnHero own, double seconds, MapPoint cursor = default)
        {
            if (verb == Verb.Move || verb == Verb.AttackTarget || verb == Verb.AttackMove || verb == Verb.Recall) return;
            var pressed = AbilitySlots.Of(verb);
            if (pressed.HasValue && !IsKept(pressed.Value, newest, own))
            {
                // The server will refuse it, and then what waited before goes on waiting.
                if (Slot.HasValue) refusalsToCome++;
                return;
            }
            Slot = pressed;
            refusalsToCome = 0;
            Cursor = cursor;
            readBefore = newest.LastSequence;
            stunnedUntil = EndOf(StatusKind.Stun, newest);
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
                || refused.Reason == OrderRefusal.Busy || refused.Reason == OrderRefusal.Disabled || refused.Reason == OrderRefusal.TooMany
                || refused.Reason == OrderRefusal.NoRoom;
            if (!isSkill || refused.Sequence <= readBefore) return;
            if (refusalsToCome > 0) refusalsToCome--;
            else Slot = null;
        }

        /// <summary>Call it every frame.</summary>
        public void Update(SnapshotMessage newest, int heroId, double seconds)
        {
            if (Slot == null || newest == null) return;
            bool isDead = !Interpolation.TryFind(newest, heroId, out var hero) || hero.Hp <= 0;
            // The end of the stun in which it was pressed is what it waits for. A new one takes it away.
            bool isStunned = EndOf(StatusKind.Stun, newest) > Math.Max(newest.Tick, stunnedUntil);
            if (isDead || isStunned || seconds - pressedAt > LongestSeconds) Slot = null;
        }

        /// <summary>Whether the server starts it at once or keeps it, as far as this client can know. The rest it refuses.</summary>
        private bool IsKept(AbilitySlot slot, SnapshotMessage newest, OwnHero own)
        {
            if (newest.Own == null || kit().Ability(slot) == null) return false;
            // When the server reads it.
            int tick = Math.Max(newest.Tick, own != null && own.IsPredicting ? (int)own.Tick : 0);
            AbilityState state = newest.Own.Abilities[(int)slot];
            // Never used and still not there: it is locked, and that is not kept.
            if (state.Charges > 0 && state.NextChargeTick == 0 && state.NextCastTick > tick) return false;

            int held = 0, disabled = EndOf(StatusKind.Stun, newest);
            if (slot == AbilitySlot.E) disabled = Math.Max(disabled, EndOf(StatusKind.Root, newest));
            if (newest.Own.Cast is CastSnapshot told) held = KeptCasts.HeldUntil(kit(), told.Slot, told.StartTick);
            if (own?.Cast is OwnCast guessed) held = Math.Max(held, KeptCasts.HeldUntil(kit(), guessed.Slot, guessed.StartTick));
            return KeptCasts.WhyNot(tick, held, disabled, state) == null;
        }

        private static int EndOf(StatusKind kind, SnapshotMessage newest)
        {
            int end = 0;
            if (newest.Own == null) return end;
            foreach (var status in newest.Own.Statuses)
                if (status.Kind == kind) end = Math.Max(end, status.EndTick);
            return end;
        }
    }
}
