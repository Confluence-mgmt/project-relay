namespace Relay.Sim
{
    /// <summary>A command for the shop that the intake has let through. The rules of the shop decide what comes of it.</summary>
    public readonly struct ShopOrder
    {
        public ShopOrder(int seat, int sequence, Verb verb, int number) => (Seat, Sequence, Verb, Number) = (seat, sequence, verb, number);

        public int Seat { get; }

        /// <summary>Of the command, so that a refusal can name it.</summary>
        public int Sequence { get; }

        public Verb Verb { get; }

        /// <summary>The item, the slot, or whether the swap was taken.</summary>
        public int Number { get; }

        /// <summary>Whether a command is for the shop. Then its target is nobody.</summary>
        public static bool Is(Verb verb) => verb >= Verb.Buy && verb <= Verb.BuyNext;
    }

    /// <summary>The shop did not do it. Only for the player who asked.</summary>
    public readonly struct ShopRefused
    {
        public ShopRefused(int seat, int sequence, ShopRefusal reason) => (Seat, Sequence, Reason) = (seat, sequence, reason);

        public int Seat { get; }
        public int Sequence { get; }
        public ShopRefusal Reason { get; }
    }
}
