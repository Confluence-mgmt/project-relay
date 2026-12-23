using System;
using Relay.Client;
using Relay.Protocol;
using Relay.Sim;
using OwnHero = Relay.Client.OwnHero; // the bots have one too

namespace Relay.Game
{
    /// <summary>
    /// The skill that was pressed and has not been answered yet, or that was pressed a little too early and waits for its turn. The
    /// server keeps it (rulings R20, R38 and R73) but does not say so, therefore this follows the same rules: only one that can start
    /// within <see cref="CastingStage.BufferTicks"/> is kept, a click to walk or attack leaves it alone, and only another skill, stop,
    /// hold, a stun or death takes it away. It is only a sign on a button. Whether the skill is cast is up to the server.
    /// </summary>
    public sealed class WaitingSkill
    {
        /// <summary>The server never keeps one for longer than four ticks. The rest is the way there and back.</summary>
        public const double LongestSeconds = 1;

        private readonly Func<HeroDef> kit;
        private int readBefore, stunnedUntil;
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
            if (verb == Verb.Move || verb == Verb.AttackTarget || verb == Verb.Recall) return;
            Slot = AbilitySlots.Of(verb) is AbilitySlot slot && IsKept(slot, newest, own) ? slot : (AbilitySlot?)null;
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
                || refused.Reason == OrderRefusal.Busy || refused.Reason == OrderRefusal.Disabled || refused.Reason == OrderRefusal.TooMany;
            if (isSkill && refused.Sequence > readBefore) Slot = null;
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

            int free = Math.Max(state.NextCastTick, EndOf(StatusKind.Stun, newest));
            if (slot == AbilitySlot.E) free = Math.Max(free, EndOf(StatusKind.Root, newest));
            if (newest.Own.Cast is CastSnapshot told) free = Math.Max(free, EndOf(told.Slot, told.StartTick));
            if (own?.Cast is OwnCast guessed) free = Math.Max(free, EndOf(guessed.Slot, guessed.StartTick));
            // A charge that is not back when its turn comes is not waited for.
            if (state.Charges == 0 && state.NextChargeTick > Math.Max(free, tick)) return false;
            return tick >= free - CastingStage.BufferTicks;
        }

        private int EndOf(AbilitySlot slot, int startTick) => startTick + (kit().Ability(slot)?.ControlTick ?? 0);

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
