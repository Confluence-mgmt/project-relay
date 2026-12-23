namespace Relay.Sim
{
    /// <summary>Everything the shop sells. The numbers go into the state and later into replays and messages, so they never change.</summary>
    public enum ItemId
    {
        None = 0,

        // ---- parts ----
        IronSpike = 1,
        GlowShard = 2,
        HeartStone = 3,
        PlateScrap = 4,
        WovenCharm = 5,

        /// <summary>The part of all boots. It stands where the boots stand.</summary>
        Sandals = 6,
        GlassBead = 7,
        SandGlass = 8,
        LeechTooth = 9,
        FineNeedle = 10,
        QuickString = 11,

        // ---- made of parts, and a part themselves ----
        StoneMaul = 12,
        GreatHeart = 13,
        RingCoat = 14,
        WardedCloak = 15,
        SwornHammer = 16,
        RedAxe = 17,
        TallCandle = 18,
        AshPage = 19,
        TwinString = 20,

        // ---- boots ----
        IronSoles = 21,
        StillSoles = 22,
        QuickSoles = 23,
        ClearSoles = 24,

        // ---- full items ----
        Grudgebearer = 31,
        Counterweight = 32,
        UnfallenSash = 33,
        NettleMail = 34,
        Hushcloak = 35,
        Slowheart = 36,
        OathBanner = 37,
        Stormstring = 38,
        DeadEye = 39,
        RedThread = 40,
        Giantfeller = 41,
        AmbushersKnife = 42,
        NightstepCloak = 43,
        Rustfang = 44,
        Cinderbook = 45,
        HollowStar = 46,
        Frostglass = 47,
        AshVeil = 48,
        KindLantern = 49,
        Pactstone = 50,
    }

    public enum ItemKind
    {
        Part = 1,
        Boots = 2,
        Full = 3,

        /// <summary>Made of parts, and a part itself.</summary>
        Middle = 4,
    }

    /// <summary>Where a full item stands in the shop.</summary>
    public enum ItemRole
    {
        /// <summary>Parts and boots.</summary>
        None = 0,
        Fighter = 1,
        Tank = 2,
        Marksman = 3,
        Assassin = 4,
        Mage = 5,
        Support = 6,
    }

    /// <summary>What an item does besides its stats. What each one means is in <see cref="PassiveRules"/>, its numbers in <see cref="ItemTable"/>.</summary>
    public enum ItemPassive
    {
        None = 0,
        Grudge = 1,
        Answer = 2,
        Unfallen = 3,
        Sting = 4,
        Hush = 5,
        SlowBlood = 6,
        Oath = 7,
        Storm = 8,
        DeadEye = 9,
        Overflow = 10,
        Giantfeller = 11,
        Ambush = 12,
        Nightstep = 13,
        Rust = 14,
        Cinders = 15,
        Frost = 16,
        Ash = 17,
        Kindness = 18,
        Pact = 19,
    }

    /// <summary>The passives a hero has now. Each one is there or not, so there is no order in which they could be asked.</summary>
    public readonly struct PassiveSet
    {
        private readonly int _bits;

        private PassiveSet(int bits) => _bits = bits;

        public bool Has(ItemPassive passive) => passive != ItemPassive.None && (_bits & 1 << (int)passive) != 0;

        public PassiveSet With(ItemPassive passive) => passive == ItemPassive.None ? this : new PassiveSet(_bits | 1 << (int)passive);
    }
}
