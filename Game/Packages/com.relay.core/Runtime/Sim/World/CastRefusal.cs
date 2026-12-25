namespace Relay.Sim
{
    /// <summary>
    /// A cast that stage 1 accepted but the hero cannot do. The player is told, and it costs nothing.
    /// It is not a <see cref="CommandRejection"/>: the command is also in <see cref="TickData.Commands"/>, and a replay
    /// stores everything in both of those lists.
    /// </summary>
    public readonly struct CastRefusal
    {
        public CastRefusal(int seat, int sequence, CastRefusalReason reason)
        {
            Seat = seat;
            Sequence = sequence;
            Reason = reason;
        }

        public int Seat { get; }
        public int Sequence { get; }
        public CastRefusalReason Reason { get; }
    }

    public enum CastRefusalReason
    {
        /// <summary>The hero has nothing on this button.</summary>
        NoAbility = 1,

        /// <summary>No charge left, too soon after the last one, or not unlocked yet. The ability's state says from when on.</summary>
        NotReady = 2,

        /// <summary>Another cast locks the hero, a basic is winding up, or this tick already had a cast.</summary>
        Busy = 3,

        /// <summary>Stunned, or rooted for E.</summary>
        Disabled = 4,

        /// <summary>A wall cannot stand there: a gate, a core, a fountain or the middle of the pit is in the way.</summary>
        NoRoom = 5,

        /// <summary>A leap without someone marked, or he is too far away or not seen. The player gets one answer for all three.</summary>
        NoMark = 6,

        /// <summary>There was no leap a moment ago that could be repeated.</summary>
        NoTrail = 7,
    }
}
