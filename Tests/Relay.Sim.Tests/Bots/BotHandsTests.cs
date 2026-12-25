using Relay.Sim.Tests.World;
using Xunit.Abstractions;

namespace Relay.Sim.Tests.Bots
{
    // The mistakes of a hand, each alone: a bot looks at a scene that never changes, and only its orders are counted.
    public class BotHandsTests
    {
        private static MatchMap Map => TestField.Map;

        private readonly ITestOutputHelper _output;

        public BotHandsTests(ITestOutputHelper output) => _output = output;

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
        public void The_second_button_of_a_pair_does_not_wait_for_the_rest()
        {
            // Vex marks somebody with Q for 4 seconds, and only then E does anything. The same for R within 3 seconds after E. Everybody knows that they belong together, but a
            // beginner is slow about it and often too late.
            foreach (var (skill, soonest, least, most, leastEchoes) in new[] { (BotSkill.Beginner, 45, 50, 85, 35), (BotSkill.Regular, 30, 65, 95, 50), (BotSkill.Strong, 15, 90, 100, 85), (BotSkill.Exact, 1, 100, 100, 100) })
            {
                int leaps = 0, echoes = 0, sharpest = int.MaxValue;
                for (ulong seed = 1; seed <= 100; seed++)
                {
                    var world = Pair(1_800, VexKit.Practice);
                    var hero = world.Heroes[0];
                    world.Heroes[3].Hp = world.Heroes[3].MaxHp * 6 / 10; // so that it is a good fight all the time
                    var bot = new BotPlayer(0, BotRole.UpperLane, skill, seed, "a", new[] { Mode("FightMode") });
                    int last = 0;
                    for (int i = 0; i < 1_500; i++, world.Tick++)
                    {
                        hero.Expire(world.Tick);
                        if (!(bot.Think(world.Tick, TeamView.Of(world, Map, Team.Blue)) is BotWish wish) || wish.Kind != BotWishKind.Cast || wish.Slot == AbilitySlot.W) continue;
                        hero.Abilities[(int)wish.Slot] = new AbilityState(0, 90_000, 90_000);
                        if (wish.Slot == AbilitySlot.Q) hero.Mark = new HeroMark(4, 1, world.Tick + 125);
                        else sharpest = Math.Min(sharpest, world.Tick - last);
                        if (wish.Slot == AbilitySlot.E)
                        {
                            leaps++;
                            hero.Trail = new LeapTrail(4, hero.Position, world.Heroes[3].Position, world.Heroes[3].Position, world.Tick + 98);
                        }
                        if (wish.Slot == AbilitySlot.R)
                        {
                            echoes++;
                            // The next one is nobody's second button, so he rests as after any other.
                            hero.Abilities[(int)AbilitySlot.Q] = new AbilityState(1, 0, 0);
                            int rested = world.Tick + skill.RestTicks;
                            for (world.Tick++; world.Tick < rested; world.Tick++)
                                Assert.NotEqual(BotWishKind.Cast, bot.Think(world.Tick, TeamView.Of(world, Map, Team.Blue))?.Kind);
                            break;
                        }
                        last = world.Tick;
                    }
                }
                _output.WriteLine($"{skill}: of 100 marks {leaps} leaps, then {echoes} afterimages, the soonest after {sharpest} ticks");
                Assert.InRange(leaps, least, most);
                Assert.InRange(100 * echoes / leaps, leastEchoes, 100);
                Assert.True(sharpest >= soonest, $"{skill} after {sharpest}");
            }
        }

        [Fact]
        public void Whoever_dashes_in_strikes_when_he_is_there()
        {
            // Jinwoo steps up to somebody nearly dead and has his fists ready. That is what the step was for. In the 2.5 s after it a beginner seldom gets there.
            foreach (var (skill, soonest, least, most) in new[] { (BotSkill.Beginner, 45, 4, 25), (BotSkill.Regular, 30, 14, 45), (BotSkill.Strong, 15, 50, 85) })
            {
                int dashes = 0, strikes = 0, sharpest = int.MaxValue;
                for (ulong seed = 1; seed <= 100; seed++)
                {
                    var world = Pair(4_500);
                    var hero = world.Heroes[0];
                    world.Heroes[3].Hp = 150;
                    foreach (var slot in new[] { AbilitySlot.Q, AbilitySlot.W, AbilitySlot.R }) hero.Abilities[(int)slot] = new AbilityState(0, 90_000, 90_000);
                    var bot = new BotPlayer(0, BotRole.UpperLane, skill, seed, "a", new[] { Mode("FightMode") });
                    int dashed = -1;
                    for (int i = 0; i < 900 && (dashed < 0 || world.Tick < dashed + 75); i++, world.Tick++)
                    {
                        if (!(bot.Think(world.Tick, TeamView.Of(world, Map, Team.Blue)) is BotWish wish) || wish.Kind != BotWishKind.Cast) continue;
                        if (wish.Slot == AbilitySlot.E && dashed < 0)
                        {
                            dashes++;
                            dashed = world.Tick;
                            hero.Position = world.Heroes[3].Position - new Vec2(1_500, 0);
                            hero.Abilities[(int)AbilitySlot.E] = new AbilityState(0, 90_000, 90_000);
                            hero.Abilities[(int)AbilitySlot.Q] = new AbilityState(1, 0, 0);
                        }
                        else if (wish.Slot == AbilitySlot.Q)
                        {
                            strikes++;
                            sharpest = Math.Min(sharpest, world.Tick - dashed);
                            break;
                        }
                    }
                }
                _output.WriteLine($"{skill}: {dashes} dashes, then {strikes} times the fists, the soonest after {sharpest} ticks");
                Assert.True(dashes >= 60);
                Assert.InRange(100 * strikes / dashes, least, most);
                Assert.True(sharpest >= soonest, $"{skill} after {sharpest}");
            }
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

        [Fact]
        public void An_even_fight_looks_even_to_every_hero()
        {
            // Two of the same hero. Whoever forgets that his second button comes with the first one thinks he always loses, and never begins.
            foreach (var hero in new[] { JinwooKit.Practice, BraumKit.Practice, KiteKit.Practice, VexKit.Practice })
            {
                double odds = Enumerable.Range(1, 60).Average(seed =>
                {
                    var mode = new Judges();
                    Orders(Pair(4_000, hero), BotSkill.Exact, 60, mode, (ulong)seed);
                    return mode.Odds;
                });
                _output.WriteLine($"{hero.Stats!.Name}: {odds:0}");
                Assert.InRange(odds, 94, 106);
            }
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
            Assert.InRange(Share(BotSkill.Strong, 3_600), 8, 24); // seldom, and not never
            Assert.Equal(100, Share(BotSkill.Strong, BotSkill.LateTick));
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

        [Fact]
        public void A_plan_lasts_half_a_minute_and_good_sense_ten_seconds()
        {
            // Thrown anew at every look he would turn round all the time.
            IEnumerable<int> Lasts(BotSkill skill, Func<BotMemory, bool> what)
            {
                for (ulong seed = 1; seed <= 10; seed++)
                {
                    var world = Pair(30_000);
                    world.Tick = BotSkill.LateTick;
                    var bot = new BotPlayer(0, BotRole.UpperLane, skill, seed, "a");
                    int since = world.Tick;
                    bool was = false;
                    for (int i = 0; i < 9_000; i++, world.Tick++)
                    {
                        if (!bot.Looks(world.Tick)) continue;
                        bot.Think(world.Tick, TeamView.Of(world, Map, Team.Blue));
                        if (i > 0 && what(bot.Memory) != was) yield return world.Tick - since;
                        if (what(bot.Memory) != was) since = world.Tick;
                        was = what(bot.Memory);
                    }
                }
            }
            Assert.InRange(Lasts(BotSkill.Beginner, m => m.HasPlan).Min(), 900, 930);
            Assert.InRange(Lasts(BotSkill.Regular, m => m.HasSense).Min(), 300, 330);
        }

        [Fact]
        public void Sense_comes_with_the_level_and_not_with_the_plan()
        {
            // Of 100 looks at someone behind his arms, how many a bot answers with going around him. At 5:00 nobody but Exact has much of a plan.
            foreach (var (skill, least, most) in new[] { (BotSkill.Beginner, 0, 15), (BotSkill.Regular, 25, 55), (BotSkill.Strong, 80, 100), (BotSkill.Exact, 100, 100) })
            {
                int around = 0, chases = 0;
                for (ulong seed = 1; seed <= 100; seed++)
                {
                    var world = Pair(1_800);
                    world.Heroes[3].Hp /= 2;
                    world.Heroes[3].Cast = new ActiveCast(9, AbilitySlot.W, world.Tick + 60, Direction.From(new Vec2(-1, 0)));
                    var mode = Mode("FightMode");
                    var asks = new Asks(mode);
                    Orders(world, skill, 90, asks, seed);
                    if (asks.Last.Kind == BotWishKind.Walk) around++;

                    // He runs, as fast as the bot behind him, and no button is ready.
                    world = Pair(4_500);
                    world.Heroes[3].Hp = 60;
                    for (int slot = 0; slot < 4; slot++) world.Heroes[0].Abilities[slot] = new AbilityState(0, 90_000, 90_000);
                    asks = new Asks(mode);
                    Orders(world, skill, 90, asks, seed, () =>
                    {
                        world.Heroes[0].Position += new Vec2(180, 0);
                        world.Heroes[3].Position += new Vec2(180, 0);
                    });
                    if (asks.Desire > 0) chases++;
                }
                _output.WriteLine($"{skill}: around a block {around}, still behind him {chases} of 100");
                Assert.InRange(around, least, most);
                Assert.InRange(100 - chases, least, most);
            }
        }

        [Fact]
        public void Strong_leaves_a_gate_while_he_can()
        {
            // 36% HP, 3 m from their gate, no wave: three more shots and he is dead. Far from the gate 36% is enough for everybody.
            int Leaves(BotSkill skill, int x, int percent)
            {
                int leaves = 0;
                for (ulong seed = 1; seed <= 50; seed++)
                {
                    var world = OnTheMap();
                    world.Heroes[0].Position = new Vec2(x, 26_000);
                    world.Heroes[0].Hp = world.Heroes[0].MaxHp * percent / 100;
                    var bot = new BotPlayer(0, BotRole.UpperLane, skill, seed, "a");
                    for (int i = 0; i < 30; i++, world.Tick++) bot.Think(world.Tick, TeamView.Of(world, Map, Team.Blue));
                    if (bot.Memory.IsGoingHome) leaves++;
                }
                return leaves;
            }
            Assert.InRange(Leaves(BotSkill.Strong, 43_000, 36), 40, 50);
            Assert.InRange(Leaves(BotSkill.Beginner, 43_000, 36), 0, 8);
            Assert.Equal(0, Leaves(BotSkill.Strong, 43_000, 90));
            Assert.Equal(0, Leaves(BotSkill.Strong, 20_000, 36));
        }

        [Fact]
        public void Nobody_with_sense_follows_a_foe_under_his_gate()
        {
            // He stands 6 m before his gate, nearly dead. With a wave there he is fair game. Late, when all go in to end the match, it is the same.
            foreach (var (mode, tick) in new[] { ("FightMode", 9_000), ("AssaultMode", 17_000) })
                foreach (bool hasWave in new[] { false, true })
                {
                    var world = OnTheMap();
                    world.Tick = tick;
                    world.Heroes[0].Position = new Vec2(37_500, 26_000);
                    // Three against one, so the fight itself looks good.
                    world.Heroes[1].Position = new Vec2(35_000, 25_000);
                    world.Heroes[2].Position = new Vec2(35_000, 27_000);
                    world.Heroes[3].Position = new Vec2(40_000, 26_000);
                    world.Heroes[3].Hp = world.Heroes[3].MaxHp * 3 / 10;
                    for (int slot = 0; slot < 4; slot++) world.Heroes[0].Abilities[slot] = new AbilityState(0, 90_000, 90_000);
                    for (int i = 0; hasWave && i < 2; i++)
                        world.SpawnMinion(UnitKind.MeleeMinion, Team.Blue, SmithLane.Upper, new Vec2(38_500 + 500 * i, 28_000), Direction.From(new Vec2(1, 0)));
                    var wishes = Orders(world, BotSkill.Exact, 60, Mode(mode)).Select(o => o.Wish).ToList();
                    bool isHit = wishes.Any(w => w.Kind == BotWishKind.Attack);
                    Assert.True(isHit == hasWave, $"{mode}, wave {hasWave}: {string.Join(", ", wishes.Select(w => $"{w.Kind} {w.TargetId} {w.Place}"))}");
                }
        }

        [Fact]
        public void Every_foe_who_comes_is_a_surprise_again()
        {
            // Two seconds in reach, two seconds gone, and back. He is seen after 24 ticks, and 30 more pass until a beginner has made up his mind.
            for (ulong seed = 1; seed <= 30; seed++)
            {
                var world = Pair(5_000);
                world.Heroes[3].Hp = 60;
                Vec2 near = world.Heroes[3].Position;
                int start = world.Tick, back = start + 192;
                var asks = new Asks(Mode("FightMode"));
                int first = -1, again = -1;
                Orders(world, BotSkill.Beginner, 340, asks, seed, () =>
                {
                    if (asks.Desire > 0 && world.Tick <= start + 96 && first < 0) first = world.Tick - 1 - start;
                    if (asks.Desire > 0 && world.Tick > back + 1 && again < 0) again = world.Tick - 1 - back;
                    world.Heroes[3].Position = world.Tick >= start + 96 && world.Tick < back ? new Vec2(60_000, -26_000) : near;
                });
                Assert.InRange(first, 54, 95);
                Assert.InRange(again, 54, 95);
            }
        }

        [Fact]
        public void A_guard_does_not_wait_for_the_rest_after_a_button()
        {
            // Half a second after his own button, long before he thinks of the next one, the fists of the other one come.
            int guards = 0;
            for (ulong seed = 1; seed <= 60; seed++)
            {
                var world = Pair(1_800);
                var bot = new BotPlayer(0, BotRole.UpperLane, BotSkill.Strong, seed, "a", new[] { Mode("FightMode") });
                int pressed = int.MaxValue / 2;
                for (int i = 0; i < 900 && world.Tick < pressed + 15 + 45; i++, world.Tick++)
                {
                    if (world.Tick == pressed + 15) world.Heroes[3].Cast = new ActiveCast(1, AbilitySlot.Q, world.Tick, Direction.From(new Vec2(-1, 0)));
                    if (!(bot.Think(world.Tick, TeamView.Of(world, Map, Team.Blue)) is BotWish wish) || wish.Kind != BotWishKind.Cast) continue;
                    if (wish.Slot == AbilitySlot.W) guards++;
                    else pressed = Math.Min(pressed, world.Tick);
                }
                Assert.True(pressed < world.Tick);
            }
            _output.WriteLine($"{guards} of 60 guarded");
            Assert.InRange(guards, 12, 45);
        }

        [Fact]
        public void Goes_along_a_wall_that_came_up_in_its_way()
        {
            // His order holds, and he does not move. Braum's wall does that to somebody who was on his way before it stood.
            var world = OnTheMap();
            world.Heroes[0].Position = new Vec2(-30_000, 0);
            var bot = new BotPlayer(0, BotRole.UpperLane, BotSkill.Exact, 3, "a", new[] { new Waits(new Vec2(-60_000, 0)) });
            var steps = new List<Vec2>();
            for (int i = 0; i < 90; i++, world.Tick++)
            {
                if (!(bot.Think(world.Tick, TeamView.Of(world, Map, Team.Blue)) is BotWish wish)) continue;
                Assert.Equal(BotWishKind.Walk, wish.Kind);
                steps.Add(wish.Place - world.Heroes[0].Position);
                world.Heroes[0].Order = OrderKind.Move;
                world.Heroes[0].MoveGoal = wish.Place;
            }
            Assert.Equal(new Vec2(-30_000, 0), steps[0]);
            Assert.Contains(new Vec2(0, 3_000), steps); // to one side, and because he still stands there to the other
            Assert.Contains(new Vec2(0, -3_000), steps);

            // Who gets on just walks.
            world.Heroes[0].MoveGoal = new Vec2(-60_000, 0);
            for (int i = 0; i < 60; i++, world.Tick++)
            {
                world.Heroes[0].Position += new Vec2(-150, 0);
                if (bot.Think(world.Tick, TeamView.Of(world, Map, Team.Blue)) is BotWish wish) Assert.Equal(new Vec2(-60_000, 0), wish.Place);
            }
        }

        [Fact]
        public void Who_waits_takes_a_small_step_now_and_then()
        {
            foreach (var skill in new[] { BotSkill.Beginner, BotSkill.Regular, BotSkill.Strong })
            {
                // On open ground, and at a place inside his own gate, which nobody can reach.
                foreach (var post in new[] { new Vec2(-52_000, 0), new Vec2(-46_000, 26_000) })
                {
                    bool isOpen = post.Y == 0;
                    var world = OnTheMap();
                    world.Tick = 0;
                    world.Heroes[0].Position = post + new Vec2(-4_000, 0);
                    var simulation = new Simulation(world, new StageSet(), Map);
                    var bots = new MatchBots(Map, new[] { new BotPlayer(0, BotRole.UpperLane, skill, 3, "a", new[] { new Waits(post) }) });
                    int steps = 0, still = 0, longest = 0;
                    long furthest = 0;
                    for (int i = 0; i < 120 + 5 * 1_800; i++)
                    {
                        Vec2 before = world.Heroes[0].Position;
                        var orders = bots.Think(world).ToList();
                        simulation.Step(orders);
                        if (i < 120) continue;
                        steps += orders.Count(o => (new Vec2(o.Command.AimXMm, o.Command.AimYMm) - post).Length > 50);
                        still = world.Heroes[0].Position == before ? still + 1 : 0;
                        longest = Math.Max(longest, still);
                        furthest = Math.Max(furthest, (world.Heroes[0].Position - post).Length);
                    }
                    _output.WriteLine($"{skill} at {post}: {steps / 5.0} steps a minute, {furthest} mm away at most, stood {longest} ticks at most");
                    Assert.InRange(steps / 5, 8, 35);
                    Assert.InRange(furthest, 300, isOpen ? 1_750 : 4_500);
                    Assert.InRange(longest, 20, 5 * 30);
                }
            }
        }

        [Fact]
        public void The_same_seed_has_the_same_hands()
        {
            foreach (var skill in new[] { BotSkill.Beginner, BotSkill.Strong })
                Assert.Equal(Orders(Pair(1_800), skill, 2_400, Mode("FightMode"), 7), Orders(Pair(1_800), skill, 2_400, Mode("FightMode"), 7));
        }

        /// <summary>Wants one place and nothing else.</summary>
        private sealed class Waits : IBotMode
        {
            private readonly Vec2 _place;

            public Waits(Vec2 place) => _place = place;

            public int Desire(BotScene scene) => 40;
            public BotWish Act(BotScene scene) => BotWish.Walk(_place);
        }

        /// <summary>Asks a mode and remembers what it said last.</summary>
        private sealed class Asks : IBotMode
        {
            private readonly IBotMode _mode;

            public Asks(IBotMode mode) => _mode = mode;

            public int Desire { get; private set; }
            public BotWish Last { get; private set; }

            int IBotMode.Desire(BotScene scene) => Desire = _mode.Desire(scene);
            BotWish IBotMode.Act(BotScene scene) => Last = _mode.Act(scene);
        }

        /// <summary>Two on open road, at 5:00.</summary>
        private static WorldState Pair(int apartMm, HeroDef? hero = null)
        {
            var world = new WorldState(1, Enumerable.Repeat(hero ?? JinwooKit.Hero, 6).ToArray()) { Tick = 9_000 };
            world.Heroes[0].Position = new Vec2(-10_000, 26_000);
            world.Heroes[3].Position = new Vec2(-10_000 + apartMm, 26_000);
            return world;
        }

        /// <summary>With gates and cores, at 5:00, and everybody else at home.</summary>
        private static WorldState OnTheMap()
        {
            var world = new WorldState(1, Enumerable.Repeat(JinwooKit.Hero, 6).ToArray());
            world.Place(TestField.Crossroads);
            world.Tick = 9_000;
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
