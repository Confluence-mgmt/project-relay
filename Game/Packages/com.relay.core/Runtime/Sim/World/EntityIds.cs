namespace Relay.Sim
{
    /// <summary>
    /// Everything that can be hit has an entity id above zero, and no id is ever given twice in a match. The id also says what it
    /// is, so nobody has to look it up. In every list the ids only go up.
    /// </summary>
    public static class EntityIds
    {
        /// <summary>Stands for "no target" in commands, orders and events.</summary>
        public const int None = 0;

        /// <summary>The hero in seat s is entity s + 1.</summary>
        public const int FirstHero = 1;

        /// <summary>The structures follow in the order of <see cref="MatchField.Structures"/>, blue before red.</summary>
        public const int FirstStructure = 11;

        /// <summary>The camps follow in the order of <see cref="MatchField.Camps"/>, west before east.</summary>
        public const int FirstCamp = 21;

        /// <summary>The source of his strikes. He is no unit: nobody can aim at him or hurt him (SPEC section 38).</summary>
        public const int Smith = 31;

        /// <summary>Minions count up from here through the whole match.</summary>
        public const int FirstMinion = 101;

        public static bool IsHero(int id) => id >= FirstHero && id < FirstHero + WorldState.SeatCount;
        public static bool IsStructure(int id) => id >= FirstStructure && id < FirstCamp;
        public static bool IsCamp(int id) => id >= FirstCamp && id < Smith;
        public static bool IsMinion(int id) => id >= FirstMinion;
    }
}
