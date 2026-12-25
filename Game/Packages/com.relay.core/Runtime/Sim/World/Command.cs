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

        /// <summary>Entity id for <see cref="Verb.AttackTarget"/>, otherwise <see cref="EntityIds.None"/>.</summary>
        public int TargetId { get; }

        /// <summary>
        /// With <see cref="AimYMm"/>, the point to walk to for <see cref="Verb.Move"/> and <see cref="Verb.AttackMove"/>.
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

        // For the Smith (SPEC section 10). They take the place of no order, so the intake turns them into SmithOrders. Only in a match with a MatchField.

        /// <summary>F went down, see <see cref="SmithOrderKind.Claim"/>.</summary>
        Claim = 10,

        /// <summary>F came up, see <see cref="SmithOrderKind.LetGo"/>.</summary>
        LetGo = 11,

        /// <summary>The rams of the claim should go this way. The target is the number of the <see cref="SmithLane"/>.</summary>
        PingLane = 12,

        // For the shop (docs/design/ITEMS.md). They take the place of no order either, so the intake turns them into ShopOrders. Only in a match with a MatchField.

        /// <summary>The target is the number of the <see cref="ItemId"/>.</summary>
        Buy = 13,

        /// <summary>The target is the slot, from 0 on.</summary>
        Sell = 14,

        /// <summary>Takes back the last purchase or sale.</summary>
        UndoTrade = 15,

        /// <summary>The next step of what is recommended for this hero (<see cref="ShopAdvice.NextFor"/>). The target is 1 when he took the suggested swap, else 0.</summary>
        BuyNext = 16,

        /// <summary>Walk to the aim and attack whoever is on the way (SPEC section 04). An enemy within <see cref="Targets.PickMm"/> of the aim is the first.</summary>
        AttackMove = 17,

        /// <summary>No order, but a setting: whether he attacks by himself while he stands idle. The target is 1 for yes and 0 for no.</summary>
        HitBack = 18,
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
