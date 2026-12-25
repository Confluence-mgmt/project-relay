namespace Relay.Sim
{
    public enum BotWishKind
    {
        /// <summary>Do nothing. Also the wish of a dead bot.</summary>
        Stand = 0,

        /// <summary>To <see cref="BotWish.Place"/>. The map knows the way.</summary>
        Walk = 1,

        /// <summary>Basic attacks on <see cref="BotWish.TargetId"/>, and the walk into reach.</summary>
        Attack = 2,

        /// <summary><see cref="BotWish.Slot"/> toward <see cref="BotWish.Aim"/>, once.</summary>
        Cast = 3,

        /// <summary>Claim the Smith.</summary>
        Claim = 4,

        /// <summary>Stand still until it is home. Bots of a whole match only.</summary>
        Recall = 5,

        /// <summary>Show the others the road for the rams: <see cref="BotWish.TargetId"/> is the number of the <see cref="SmithLane"/>. Bots of a whole match only.</summary>
        Ping = 6,
    }

    /// <summary>What a bot wants. Like the command of a player it never says what happens. Unused fields are zero.</summary>
    public readonly struct BotWish
    {
        private BotWish(BotWishKind kind, int targetId = EntityIds.None, Vec2 place = default, AbilitySlot slot = default, Vec2 aim = default)
        {
            Kind = kind;
            TargetId = targetId;
            Place = place;
            Slot = slot;
            Aim = aim;
        }

        public BotWishKind Kind { get; }
        public int TargetId { get; }
        public Vec2 Place { get; }
        public AbilitySlot Slot { get; }

        /// <summary>The way from the hero to the cursor, as in <see cref="Command"/>.</summary>
        public Vec2 Aim { get; }

        public static BotWish Walk(Vec2 place) => new BotWish(BotWishKind.Walk, place: place);
        public static BotWish Attack(int targetId) => new BotWish(BotWishKind.Attack, targetId);
        internal static BotWish Cast(BotAttack attack) => new BotWish(BotWishKind.Cast, slot: attack.Slot, aim: attack.Aim);
        internal static BotWish Recall() => new BotWish(BotWishKind.Recall);
        internal static BotWish Claim() => new BotWish(BotWishKind.Claim);
        internal static BotWish Ping(SmithLane lane) => new BotWish(BotWishKind.Ping, (int)lane);

        internal void WriteTo(StateHasher hasher)
        {
            hasher.Add((int)Kind);
            hasher.Add(TargetId);
            hasher.Add(Place.X);
            hasher.Add(Place.Y);
            hasher.Add((int)Slot);
            hasher.Add(Aim.X);
            hasher.Add(Aim.Y);
        }
    }
}
