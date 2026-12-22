using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>What one player has chosen. A node of the upgrade tier holds both choices.</summary>
    public readonly struct SeatChoices
    {
        internal SeatChoices(ChoiceNode? picked, ChoiceNode? active)
        {
            Picked = picked;
            Active = active;
        }

        /// <summary>Final, by the player or by the clock. Null before the first choice.</summary>
        public ChoiceNode? Picked { get; }

        /// <summary>What the hero plays with now. Behind <see cref="Picked"/> while a cast is still running. Null is the plain hero.</summary>
        public ChoiceNode? Active { get; }

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add(Picked.HasValue);
            Picked?.WriteTo(hasher);
            hasher.Add(Active.HasValue);
            Active?.WriteTo(hasher);
        }
    }

    /// <summary>
    /// The skill choices of all six players during a match (SPEC section 15). The default value is right for tick 0.
    /// Nothing in it ever changes, so a plain copy is a save: every call gives back the next state.
    /// <para>Call in this order on every tick: <see cref="Advance"/> once, <see cref="Pick"/> for each pick that came in,
    /// <see cref="Apply"/> for each seat after its running cast could end and before it may begin a new one.
    /// Dead heroes are no exception to any of it.</para>
    /// </summary>
    public readonly struct ChoiceState
    {
        public const int SeatCount = 6;

        /// <summary>The seat of an event that is for all.</summary>
        public const int NoSeat = -1;

        private static readonly ChoiceTier[] Tiers = { ChoiceTier.Branch, ChoiceTier.Upgrade };

        /// <summary>Null while nobody has anything. Never written to once it is in a state.</summary>
        private readonly SeatChoices[]? _seats;

        private ChoiceState(SeatChoices[] seats) => _seats = seats;

        public SeatChoices Of(int seat)
        {
            CheckSeat(seat);
            return _seats == null ? default : _seats[seat];
        }

        /// <summary>The choice this player can make on this tick, null when there is none.</summary>
        public ChoiceTier? Offer(int tick, int seat)
        {
            CheckTick(tick);
            foreach (var tier in Tiers)
                if (tick >= ChoiceClock.OpenTick(tier) && tick < ChoiceClock.DeadlineTick(tier) && !Has(seat, tier)) return tier;
            return null;
        }

        /// <summary>The clock: a choice opens, and at the deadline whoever has not picked gets the left one, lowest seat first.</summary>
        public ChoiceTurn Advance(int tick)
        {
            CheckTick(tick);
            var events = new List<ChoiceEvent>();
            var next = this;
            foreach (var tier in Tiers)
            {
                if (tick == ChoiceClock.OpenTick(tier)) events.Add(new ChoiceEvent(tier));
                if (tick < ChoiceClock.DeadlineTick(tier)) continue;
                for (int seat = 0; seat < SeatCount; seat++)
                {
                    if (next.Has(seat, tier)) continue;
                    // The branch comes first in the list, so it is there when the upgrade needs it.
                    var node = tier == ChoiceTier.Branch
                        ? new ChoiceNode(ChoiceSide.Left)
                        : new ChoiceNode(next.Of(seat).Picked!.Value.Branch, ChoiceSide.Left);
                    next = next.With(seat, new SeatChoices(node, next.Of(seat).Active));
                    events.Add(new ChoiceEvent(ChoiceEventKind.Defaulted, seat, node));
                }
            }
            return new ChoiceTurn(next, events);
        }

        /// <summary>A player's pick, read on this tick. In one tick the first call wins. A refused one changes nothing.</summary>
        public ChoiceTurn Pick(int tick, int seat, ChoiceNode node)
        {
            CheckTick(tick);
            CheckSeat(seat);
            var refusal = RefusalOf(tick, seat, node);
            if (refusal != ChoiceRefusal.None) return new ChoiceTurn(this, Array.Empty<ChoiceEvent>(), refusal);
            return new ChoiceTurn(With(seat, new SeatChoices(node, Of(seat).Active)),
                new[] { new ChoiceEvent(ChoiceEventKind.Picked, seat, node) });
        }

        /// <summary>Puts what this player has picked into effect, unless a cast is in the way.</summary>
        /// <param name="isCasting">The hero is in a cast or its recovery. False on the tick on which it gives control back.</param>
        public ChoiceTurn Apply(int seat, bool isCasting)
        {
            var mine = Of(seat);
            if (isCasting || !(mine.Picked is ChoiceNode picked) || mine.Active == picked)
                return new ChoiceTurn(this, Array.Empty<ChoiceEvent>());
            return new ChoiceTurn(With(seat, new SeatChoices(picked, picked)),
                new[] { new ChoiceEvent(ChoiceEventKind.Applied, seat, picked) });
        }

        /// <summary>Field order is fixed: the seats from 0 to 5, for each what is picked, then what is in effect.</summary>
        public void WriteTo(StateHasher hasher)
        {
            hasher.AddLength(SeatCount);
            for (int seat = 0; seat < SeatCount; seat++) Of(seat).WriteTo(hasher);
        }

        private ChoiceRefusal RefusalOf(int tick, int seat, ChoiceNode node)
        {
            if (!node.IsKnown) return ChoiceRefusal.UnknownNode;
            if (tick < ChoiceClock.OpenTick(node.Tier)) return ChoiceRefusal.TooEarly;
            if (tick >= ChoiceClock.DeadlineTick(node.Tier)) return ChoiceRefusal.TooLate;
            if (Has(seat, node.Tier)) return ChoiceRefusal.AlreadyPicked;
            if (node.Tier == ChoiceTier.Upgrade && Of(seat).Picked?.Branch != node.Branch) return ChoiceRefusal.OtherBranch;
            return ChoiceRefusal.None;
        }

        private bool Has(int seat, ChoiceTier tier) => Of(seat).Picked is ChoiceNode picked && picked.Tier >= tier;

        private ChoiceState With(int seat, SeatChoices choices)
        {
            var seats = new SeatChoices[SeatCount];
            _seats?.CopyTo(seats, 0);
            seats[seat] = choices;
            return new ChoiceState(seats);
        }

        private static void CheckTick(int tick)
        {
            if (tick < 0) throw new ArgumentOutOfRangeException(nameof(tick));
        }

        private static void CheckSeat(int seat)
        {
            if (seat < 0 || seat >= SeatCount) throw new ArgumentOutOfRangeException(nameof(seat));
        }
    }
}
