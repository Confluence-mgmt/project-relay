using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Bots
{
    // The mistakes of a hand, each alone: a bot looks at a scene that never changes, and only its orders are counted.
    public class BotHandsTests
    {
        private static MatchMap Map => TestField.Map;

        [Fact]
        public void A_click_on_someone_lands_beside_him_now_and_then()
        {
            foreach (var (skill, least, most) in new[] { (BotSkill.Beginner, 35, 65), (BotSkill.Regular, 27, 53), (BotSkill.Strong, 18, 42), (BotSkill.Exact, 0, 0) })
            {
                var world = Pair(4_000);
                var orders = Orders(world, skill, 4_800, new Hits());
                int beside = orders.Count(o => o.Wish.Kind == BotWishKind.Walk);
                Assert.InRange(100 * beside / orders.Count, least, most);
                // A step to where he clicked, never somewhere else.
                Assert.All(orders.Where(o => o.Wish.Kind == BotWishKind.Walk), o => Assert.True((o.Wish.Place - world.Heroes[3].Position).Length <= 1_700));
            }
        }

        [Fact]
        public void After_a_button_it_rests()
        {
            int Shortest(BotSkill skill)
            {
                // Everything is always ready again.
                var presses = Enumerable.Range(1, 10).SelectMany(seed => Gaps(Orders(Pair(1_800), skill, 3_000, Mode("FightMode"), (ulong)seed))).ToArray();
                Assert.NotEmpty(presses);
                return presses.Min();

                static IEnumerable<int> Gaps(List<(int Tick, BotWish Wish)> orders)
                {
                    var ticks = orders.Where(o => o.Wish.Kind == BotWishKind.Cast).Select(o => o.Tick).ToArray();
                    return ticks.Skip(1).Zip(ticks, (later, first) => later - first);
                }
            }
            Assert.InRange(Shortest(BotSkill.Beginner), 180, 300);
            Assert.InRange(Shortest(BotSkill.Regular), 120, 200);
            Assert.InRange(Shortest(BotSkill.Strong), 75, 120);
            Assert.InRange(Shortest(BotSkill.Exact), 1, 30);
        }

        [Fact]
        public void A_button_that_comes_back_is_noticed_late()
        {
            int Early(BotSkill skill)
            {
                int early = 0;
                for (ulong seed = 1; seed <= 60; seed++)
                {
                    var world = Pair(1_800);
                    int start = world.Tick, back = start + 96;
                    for (int slot = 0; slot < 4; slot++) world.Heroes[0].Abilities[slot] = new AbilityState(0, back, back);
                    var orders = Orders(world, skill, 96 + 27, Mode("FightMode"), seed, () =>
                    {
                        if (world.Tick != back) return;
                        for (int slot = 0; slot < 4; slot++) world.Heroes[0].Abilities[slot] = new AbilityState(1, 0, 0);
                    });
                    if (orders.Any(o => o.Wish.Kind == BotWishKind.Cast)) early++;
                }
                return early;
            }
            // Within a second. Both look once or twice in that time and a beginner presses in one thought of four.
            Assert.InRange(Early(BotSkill.Beginner), 0, 8);
            Assert.True(Early(BotSkill.Exact) > 50);
        }

        [Fact]
        public void A_beginner_goes_home_too_late()
        {
            foreach (var (percent, beginner) in new[] { (25, false), (15, true) })
            {
                Assert.Equal(beginner, GoesHome(BotSkill.Beginner, percent));
                Assert.True(GoesHome(BotSkill.Exact, percent));
            }

            static bool GoesHome(BotSkill skill, int percent)
            {
                var world = Pair(30_000);
                world.Heroes[0].Hp = world.Heroes[0].MaxHp * percent / 100;
                var bot = new BotPlayer(0, BotRole.UpperLane, skill, 1, "a");
                for (int i = 0; i < 60; i++, world.Tick++) bot.Think(world.Tick, TeamView.Of(world, Map, Team.Blue));
                return bot.Memory.IsGoingHome;
            }
        }

        [Fact]
        public void A_beginner_thinks_he_is_stronger_than_he_is()
        {
            // The same even fight, judged by many of them after 8 seconds, when all know that their buttons are ready. Each is wrong in his own way, and together they are wrong in one.
            double Mean(BotSkill skill)
            {
                var asks = Enumerable.Range(1, 400).Select(seed =>
                {
                    var mode = new Judges();
                    Orders(Pair(4_000), skill, 240, mode, (ulong)seed);
                    return mode.Odds;
                }).ToArray();
                return asks.Average();
            }
            double exact = Mean(BotSkill.Exact);
            Assert.InRange(Mean(BotSkill.Beginner) / exact, 1.12, 1.28);
            Assert.InRange(Mean(BotSkill.Strong) / exact, 1.04, 1.16);
        }

        private sealed class Judges : IBotMode
        {
            public int Odds { get; private set; }

            public int Desire(BotScene scene)
            {
                Odds = scene.Odds(scene.Me.Place);
                return 1;
            }

            public BotWish Act(BotScene scene) => default;
        }

        [Fact]
        public void The_map_is_forgotten_most_of_the_time_and_less_so_late()
        {
            double Share(BotSkill skill, int from)
            {
                int all = 0, has = 0;
                for (ulong seed = 1; seed <= 20; seed++)
                {
                    var world = Pair(30_000);
                    world.Tick = from;
                    var bot = new BotPlayer(0, BotRole.UpperLane, skill, seed, "a");
                    for (int i = 0; i < 9_000; i++, world.Tick++)
                    {
                        if (!bot.Looks(world.Tick)) continue;
                        bot.Think(world.Tick, TeamView.Of(world, Map, Team.Blue));
                        all++;
                        if (bot.Memory.HasPlan) has++;
                    }
                }
                return 100.0 * has / all;
            }
            Assert.InRange(Share(BotSkill.Beginner, 3_600), 1, 12);
            Assert.InRange(Share(BotSkill.Beginner, BotSkill.LateTick), 20, 40);
            Assert.InRange(Share(BotSkill.Regular, BotSkill.LateTick), 75, 95);
            Assert.Equal(100, Share(BotSkill.Exact, 3_600));
        }

        [Fact]
        public void A_long_bow_does_not_keep_her_from_the_front()
        {
            // The first minion of the others is 9 m away. She walks to where a bow of 6.5 m would stand, not to 8.5 m behind.
            foreach (var (rangeMm, behind) in new[] { (6_000, 5_500), (8_500, 6_000) })
            {
                var archer = new HeroDef(1_000, 5_400, 500, new BasicAttackDef(76, rangeMm, 26, 6, 22_000));
                var world = new WorldState(1, Enumerable.Repeat(archer, 6).ToArray());
                world.Place(TestField.Crossroads);
                world.Tick = 9_000;
                world.Heroes[0].Position = new Vec2(-20_000, 26_000);
                world.SpawnMinion(UnitKind.MeleeMinion, Team.Blue, SmithLane.Upper, new Vec2(-2_000, 26_000), Direction.From(new Vec2(1, 0)));
                world.SpawnMinion(UnitKind.MeleeMinion, Team.Red, SmithLane.Upper, new Vec2(-1_000, 26_000), Direction.From(new Vec2(-1, 0)));
                var goal = Orders(world, BotSkill.Exact, 12, Mode("LaneMode")).Last(o => o.Wish.Kind == BotWishKind.Walk).Wish.Place;
                Assert.InRange(-1_000 - goal.X, behind - 100, behind + 100);
            }
        }

        /// <summary>Two on open road, at 5:00.</summary>
        private static WorldState Pair(int apartMm)
        {
            var world = new WorldState(1, Enumerable.Repeat(JinwooKit.Hero, 6).ToArray()) { Tick = 9_000 };
            world.Heroes[0].Position = new Vec2(-10_000, 26_000);
            world.Heroes[3].Position = new Vec2(-10_000 + apartMm, 26_000);
            return world;
        }

        private static IBotMode Mode(string name) => BotPlayer.UsualModes().Single(m => m.GetType().Name == name);

        /// <summary>Nothing it orders is carried out.</summary>
        private static List<(int Tick, BotWish Wish)> Orders(WorldState world, BotSkill skill, int ticks, IBotMode mode, ulong seed = 1, Action? before = null)
        {
            var bot = new BotPlayer(0, BotRole.UpperLane, skill, seed, "a", new[] { mode });
            var orders = new List<(int, BotWish)>();
            for (int i = 0; i < ticks; i++, world.Tick++)
            {
                before?.Invoke();
                if (bot.Think(world.Tick, TeamView.Of(world, Map, Team.Blue)) is BotWish wish) orders.Add((world.Tick, wish));
            }
            return orders;
        }

        private sealed class Hits : IBotMode
        {
            public int Desire(BotScene scene) => 50;
            public BotWish Act(BotScene scene) => BotWish.Attack(4);
        }
    }
}
