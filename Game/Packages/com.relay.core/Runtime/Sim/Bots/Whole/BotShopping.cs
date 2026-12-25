namespace Relay.Sim
{
    /// <summary>
    /// How the bots use the shop (docs/design/ITEMS.md, "Bots"): the one key, with the same order as people. They buy whenever it is open for them, and who is no
    /// beginner also goes home for it.
    /// </summary>
    public static class BotShopping
    {
        /// <summary>A trip costs most of a wave, so it has to bring this share of what comes next.</summary>
        private const int TripPercent = 75;

        /// <summary>True when the one key would buy something on this tick.</summary>
        public static bool CanBuy(WorldState world, MatchField? field, HeroState hero) =>
            field != null && HeroBag.IsOpen(hero.IsAlive, hero.Position, field.Fountain(hero.Team)) && Next(world, hero) is NextPurchase next && next.Price <= Gold(world, hero);

        /// <summary>Whether what he has in his pocket is worth the way.</summary>
        public static bool IsWorthATrip(WorldState world, HeroState hero) =>
            Next(world, hero) is NextPurchase next && next.Price <= Gold(world, hero) && Gold(world, hero) * 100L >= ItemTable.Of(next.Goal).Price * (long)TripPercent;

        private static NextPurchase? Next(WorldState world, HeroState hero) =>
            hero.Def.Stats is HeroStats stats ? ShopAdvice.NextFor(stats, hero.Bag, world.EconomyMemory.GoldOf(hero.Seat), spec: hero.Spec.Spec) : null;

        private static int Gold(WorldState world, HeroState hero) => hero.Bag.PocketGold(world.EconomyMemory.GoldOf(hero.Seat));
    }
}
