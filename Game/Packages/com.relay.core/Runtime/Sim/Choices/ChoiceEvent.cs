using System.Collections.Generic;

namespace Relay.Sim
{
    public enum ChoiceEventKind
    {
        /// <summary>A choice opens for all six at once. Has the tier only.</summary>
        Opened = 1,

        /// <summary>A player picked. Has the seat and the node, which is final.</summary>
        Picked = 2,

        /// <summary>The time was up without a pick. Has the seat and the node, which is final.</summary>
        Defaulted = 3,

        /// <summary>
        /// From here on the hero plays with this node. Has the seat and the node. This is the moment to carry running cooldowns
        /// over with <see cref="CooldownCarry"/>.
        /// </summary>
        Applied = 4,
    }

    /// <summary>Why a pick changed nothing. The first in this list that holds is the answer.</summary>
    public enum ChoiceRefusal
    {
        /// <summary>It was accepted.</summary>
        None = 0,

        /// <summary>There is no such place in any tree.</summary>
        UnknownNode = 1,

        TooEarly = 2,

        /// <summary>The deadline has come. This is also the answer to a pick that is sent again after it.</summary>
        TooLate = 3,

        /// <summary>This player has made this choice, with the same node or another one.</summary>
        AlreadyPicked = 4,

        /// <summary>The upgrade belongs to the branch this player does not have.</summary>
        OtherBranch = 5,
    }

    /// <summary>A pick that changed nothing, for the player who made it.</summary>
    public readonly struct ChoiceRefused
    {
        public ChoiceRefused(int seat, int sequence, ChoiceRefusal reason) => (Seat, Sequence, Reason) = (seat, sequence, reason);

        public int Seat { get; }

        /// <summary><see cref="Command.Sequence"/> of the pick.</summary>
        public int Sequence { get; }

        public ChoiceRefusal Reason { get; }
    }

    /// <summary>Something that happened. Each kind says what it has.</summary>
    public readonly struct ChoiceEvent
    {
        internal ChoiceEvent(ChoiceTier opened)
        {
            Kind = ChoiceEventKind.Opened;
            Seat = ChoiceState.NoSeat;
            Tier = opened;
            Node = null;
        }

        internal ChoiceEvent(ChoiceEventKind kind, int seat, ChoiceNode node)
        {
            Kind = kind;
            Seat = seat;
            Tier = node.Tier;
            Node = node;
        }

        public ChoiceEventKind Kind { get; }

        /// <summary><see cref="ChoiceState.NoSeat"/> when it is for all.</summary>
        public int Seat { get; }

        public ChoiceTier Tier { get; }
        public ChoiceNode? Node { get; }
    }

    /// <summary>What one call gives back.</summary>
    public readonly struct ChoiceTurn
    {
        internal ChoiceTurn(ChoiceState next, IReadOnlyList<ChoiceEvent> events, ChoiceRefusal refusal = ChoiceRefusal.None)
        {
            Next = next;
            Events = events;
            Refusal = refusal;
        }

        /// <summary>Keep this one.</summary>
        public ChoiceState Next { get; }

        /// <summary>In the order they happened.</summary>
        public IReadOnlyList<ChoiceEvent> Events { get; }

        /// <summary>The answer to a pick. None for every other call.</summary>
        public ChoiceRefusal Refusal { get; }
    }
}
