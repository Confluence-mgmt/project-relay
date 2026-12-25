using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Bots
{
    /// <summary>The bots use the shop as people do (docs/design/ITEMS.md, "Bots").</summary>
    public class BotShoppingTests
    {
        private static (Simulation Match, MatchBots Bots) Six(BotSkill skill)
        {
            var kits = new[] { BraumKit.Hero, JinwooKit.Hero, KiteKit.Hero };
            return (new Simulation(4, kits.Concat(new[] { BraumKit.Hero, VexKit.Hero, KiteKit.Hero }).ToArray(), TestField.Map),
                new MatchBots(TestField.Map, Enumerable.Range(0, 6).Select(seat => new BotPlayer(seat, MatchBots.RoleOf(seat), skill, 4, $"bot {seat}")).ToArray()));
        }

        private static TickData Step((Simulation Match, MatchBots Bots) six) => six.Match.Step(six.Bots.Think(six.Match.World));

        /// <summary>The first part at 0:00, and nothing that the shop refuses. Six minutes later everybody has bought more, and nobody carries much around.</summary>
        [Fact]
        public void They_buy_what_is_recommended()
        {
            var six = Six(BotSkill.Regular);
            var world = six.Match.World;
            while (world.Tick < 60) Step(six);
            Assert.All(world.Heroes, h => Assert.Equal(new[] { ShopAdvice.BeforeTheSpec(h.Def.Stats!)[0] }, h.Bag.Slots.Where(i => i != ItemId.None)));
            while (world.Tick < 6 * 1_800) Assert.Empty(Step(six).ShopRefusals);
            int dearest = ItemTable.All.Max(i => i.Price);
            Assert.All(world.Heroes, h =>
            {
                // Before 2:15 he buys for his left spec, after that for the one he took.
                Assert.NotEqual(SpecId.None, h.Spec.Spec);
                var build = ShopAdvice.BuildOf(h.Def.Stats!).Items.Concat(ShopAdvice.BuildOf(h.Def.Stats!, h.Spec.Spec).Items).ToArray();
                Assert.All(h.Bag.Slots.Where(i => i != ItemId.None), i => Assert.True(build.Contains(i) || build.Any(b => IsIn(b, i)), $"seat {h.Seat} has {i}"));
                Assert.True(h.Bag.SpentGold > ItemTable.StartGold, $"seat {h.Seat} has spent {h.Bag.SpentGold}");
                Assert.InRange(h.Bag.PocketGold(world.EconomyMemory.GoldOf(h.Seat)), 0, dearest);
            });

            static bool IsIn(ItemId whole, ItemId part) => ItemTable.Of(whole).Parts.Any(p => p == part || IsIn(p, part));
        }

        /// <summary>With enough gold and nobody near he goes home for it, as long as he is no beginner. With a foe beside him he stays.</summary>
        [Fact]
        public void Goes_home_for_gold()
        {
            bool Recalls(BotSkill skill, int gold, bool isFoeNear)
            {
                var kits = Enumerable.Repeat(KiteKit.Hero, 6).ToArray();
                var match = new Simulation(new WorldState(4, kits), new StageSet { Lanes = new IdleStages(), Camps = new IdleStages(), Smith = new IdleStages() }, TestField.Map);
                var world = match.World;
                world.Heroes[2].Position = new Vec2(-20_000, -26_000);
                var bots = new MatchBots(TestField.Map, new[] { new BotPlayer(2, BotRole.LowerLane, skill, 4, "one") });
                for (int tick = 0; tick < 100; tick++)
                {
                    // Now and not sooner: he needs a moment to notice who is there.
                    if (tick == 40) typeof(EconomyState).GetMethod("AddGold", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(world.EconomyMemory, new object[] { 2, gold });
                    if (isFoeNear) world.Heroes[5].Position = world.Heroes[2].Position + new Vec2(5_000, 0); // he does not let go
                    match.Step(bots.Think(world));
                    if (world.Heroes[2].RecallStartTick.HasValue) return true;
                }
                return false;
            }
            Assert.True(Recalls(BotSkill.Regular, 20_000, false));
            Assert.False(Recalls(BotSkill.Regular, 0, false));
            Assert.False(Recalls(BotSkill.Regular, 20_000, true));
            Assert.False(Recalls(BotSkill.Beginner, 20_000, false));
        }
    }
}
