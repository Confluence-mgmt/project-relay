namespace Relay.Sim
{
    /// <summary>
    /// What a player wants (SPEC section 21). It never says what happened: the server works that out.
    /// The values are untrusted until stage 1 has accepted them.
    /// </summary>
    public readonly struct Command
    {
        public Command(int seat, int sequence, int clientTick, Verb verb, int targetId, int aimXMm, int aimYMm)
        {
            Seat = seat;
            Sequence = sequence;
            ClientTick = clientTick;
            Verb = verb;
            TargetId = targetId;
            AimXMm = aimXMm;
            AimYMm = aimYMm;
        }

        /// <summary>0 to 5. Filled in by the server from the connection, never taken from the client.</summary>
        public int Seat { get; }

        /// <summary>Counts up per seat. The first command is 1.</summary>
        public int Sequence { get; }

        /// <summary>For diagnosis only. No rule may use it.</summary>
        public int ClientTick { get; }

        public Verb Verb { get; }

        /// <summary>Entity id for <see cref="Verb.AttackTarget"/>, the road for <see cref="Verb.PingLane"/>, otherwise <see cref="EntityIds.None"/>.</summary>
        public int TargetId { get; }

        /// <summary>
        /// With <see cref="AimYMm"/>, the point to walk to for <see cref="Verb.Move"/>.
        /// For the cast verbs the way from the hero to the cursor, not a point on the map. Any value is valid,
        /// and zero means where the hero already faces. Unused by the other verbs.
        /// </summary>
        public int AimXMm { get; }

        public int AimYMm { get; }
    }

    /// <summary>The numbers go into replays and over the wire. Add new ones at the end. 0 is not a verb.</summary>
    public enum Verb
    {
        Move = 1,
        AttackTarget = 2,
        Stop = 3,
        Hold = 4,

        // The four buttons, see AbilitySlots.Of.
        CastQ = 5,
        CastW = 6,
        CastE = 7,
        CastR = 8,

        /// <summary>Home, after standing still for a while (<see cref="RecallStage"/>). Only in a match with a <see cref="MatchField"/>.</summary>
        Recall = 9,

        // For the Smith. Nobody walks or casts because of these, so they do not go to the other stages: see TickData.SmithOrders.

        /// <summary>F went down. Next to the kneeling Smith the hero stands still and claims him.</summary>
        Claim = 10,

        /// <summary>F came up. It ends the claim.</summary>
        LetGo = 11,

        /// <summary>Says where the rams of a claim should go. The road is in <see cref="Command.TargetId"/>, as a <see cref="SmithLane"/>.</summary>
        PingLane = 12,
    }

    /// <summary>A command and the tick the server gave it when it arrived. Replays store these.</summary>
    public readonly struct StampedCommand
    {
        public StampedCommand(int acceptedTick, Command command)
        {
            AcceptedTick = acceptedTick;
            Command = command;
        }

        public int AcceptedTick { get; }
        public Command Command { get; }
    }
}
