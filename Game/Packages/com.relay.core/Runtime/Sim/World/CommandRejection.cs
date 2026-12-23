namespace Relay.Sim
{
    /// <summary>A command that stage 1 refused, and why. The player is told.</summary>
    public readonly struct CommandRejection
    {
        public CommandRejection(int seat, int sequence, RejectReason reason)
        {
            Seat = seat;
            Sequence = sequence;
            Reason = reason;
        }

        public int Seat { get; }
        public int Sequence { get; }
        public RejectReason Reason { get; }
    }

    public enum RejectReason
    {
        /// <summary>The verb is not one of <see cref="Verb"/>.</summary>
        UnknownVerb = 1,

        /// <summary>An attack without a target, or on an entity that does not exist.</summary>
        MissingTarget = 2,

        /// <summary>An attack on the player's own team, own hero included.</summary>
        TargetIsAlly = 3,

        /// <summary>A move to a point outside <see cref="Crossroads.Contains"/>.</summary>
        AimOutsideMap = 4,

        /// <summary>Too many commands from this seat (SPEC section 22).</summary>
        RateLimited = 5,

        /// <summary>A ping of a lane that is not one of <see cref="SmithLane"/>.</summary>
        UnknownLane = 6,

        /// <summary>A choice that is not one of the four of <see cref="Verb.Choose"/>.</summary>
        UnknownChoice = 7,
    }
}
