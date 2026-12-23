using Relay.Sim.Tests.Smith;
using Relay.Sim.Tests.World;
using Xunit.Abstractions;

namespace Relay.Sim.Tests.Bots
{
    // T-124. The real rules and the real map, without waves and camps. He comes at 2:30, his strikes leave 5, 13, 21, 29 and 37 seconds later.
    public class BotSmithTests
    {
        private const int Spawn = 4_500, FirstStrike = Spawn + 150;
        private static readonly MatchMap Map = TestField.Map;
        private static readonly HeroDef[] Usual = { JinwooKit.Hero, BraumKit.Hero, KiteKit.Hero };

        private readonly ITestOutputHelper _output;

        public BotSmithTests(ITestOutputHelper output) => _output = output;

        [Fact]
        public void Breaks_the_seals_shows_the_road_and_claims()
        {
            foreach (var team in new[] { Team.Blue, Team.Red })
                foreach (var heroes in new[] { Usual, Enumerable.Repeat(JinwooKit.Hero, 3).ToArray() })
                {
                    var match = new Match(Spawn - 300, heroes);
                    match.Come(team, BotSkill.Exact, 3);
                    match.Until(Spawn + SmithClock.StayTicks);
                    var claimed = Assert.Single(match.Told(SmithEventKind.Claimed));
                    Assert.Equal((team, 2), (claimed.Event.Team!.Value, match.Told(SmithEventKind.SealBroken).Count));
                    Assert.Contains(match.Orders, o => o.Command.Verb == Verb.PingLane && match.Told(SmithEventKind.ClaimStarted)[^1].Tick <= o.AcceptedTick && o.AcceptedTick < claimed.Tick);
                }
        }

        [Fact]
        public void Both_sides_do_the_same()
        {
            int[] When(Team team)
            {
                var match = new Match(Spawn - 300, Usual);
                match.Come(team, BotSkill.Strong, 5);
                match.Until(Spawn + SmithClock.StayTicks);
                return match.All.Select(e => e.Tick * 100 + (int)e.Event.Kind).ToArray();
            }
            Assert.Equal(When(Team.Blue), When(Team.Red));
        }

        [Fact]
        public void Steps_off_the_line_without_a_guard()
        {
            foreach (bool hasMind in new[] { true, false })
            {
                int met = 0;
                for (ulong seed = 1; seed <= 10; seed++)
                {
                    var match = new Match(Spawn, Usual);
                    match.Come(Team.Blue, BotSkill.Exact, seed, new Waits(new Vec2(-5_000, 0)), only: 0);
                    match.World.Heroes[0].Position = new Vec2(-5_000, 0);
                    match.World.Heroes[0].Abilities[(int)AbilitySlot.W] = new AbilityState(0, 90_000, 90_000);
                    int full = match.World.Heroes[0].Hp;
                    match.Until(hasMind ? FirstStrike - 45 : FirstStrike);
                    if (!hasMind) match.World.Heroes[0].Position = new Vec2(-5_000, 0); // so the strike does go where he was
                    match.Until(FirstStrike + 20);
                    if (match.World.Heroes[0].Hp < full) met++;
                }
                Assert.True(hasMind ? met <= 1 : met >= 9, $"met {met} of 10");
            }
        }

        [Fact]
        public void Better_bots_block_more_of_his_strikes()
        {
            int Blocked(BotSkill skill)
            {
                int blocks = 0;
                for (ulong seed = 1; seed <= 60; seed++)
                {
                    var match = new Match(FirstStrike - 90, Usual);
                    match.Come(Team.Blue, skill, seed, new Waits(new Vec2(-4_500, 0)), only: 1); // Braum, whose guard needs the right moment
                    match.World.Heroes[1].Position = new Vec2(-4_500, 0);
                    match.Until(FirstStrike + 20);
                    blocks += match.Told(SmithEventKind.SealBroken).Count;
                }
                return blocks;
            }
            int[] all = new[] { BotSkill.Beginner, BotSkill.Regular, BotSkill.Strong, BotSkill.Exact }.Select(Blocked).ToArray();
            _output.WriteLine($"of 60: {string.Join(", ", all)}");
            for (int i = 1; i < all.Length; i++) Assert.True(all[i] > all[i - 1], string.Join(", ", all));
            Assert.InRange(all[0], 1, 20);
            Assert.InRange(all[3], 55, 60);
        }

        [Fact]
        public void Keeps_its_arms_up_until_the_strike_is_there()
        {
            // Nobody else is near, so nothing but his strike is a reason to hold them.
            for (ulong seed = 1; seed <= 20; seed++)
            {
                var match = new Match(FirstStrike - 90, Usual);
                match.Come(Team.Blue, BotSkill.Exact, seed, new Waits(new Vec2(-8_000, 0)), only: 0);
                match.World.Heroes[0].Position = new Vec2(-8_000, 0);
                match.Until(FirstStrike + 30);
                Assert.Single(match.Told(SmithEventKind.SealBroken));
                match.Until(FirstStrike + 60);
                Assert.Null(match.World.Heroes[0].Cast);
            }
        }

        [Fact]
        public void Only_who_stands_in_the_line_blocks_and_sends_it_to_a_foe()
        {
            for (ulong seed = 1; seed <= 10; seed++)
            {
                var match = new Match(FirstStrike - 90, Usual);
                match.Come(Team.Blue, BotSkill.Exact, seed, new Stays());
                match.World.Heroes[0].Position = new Vec2(-5_000, 0);
                match.World.Heroes[1].Position = new Vec2(-7_000, 4_000);
                match.World.Heroes[2].Position = new Vec2(-7_000, -4_000);
                match.World.Heroes[3].Position = new Vec2(-5_000, 8_000);
                int full = match.World.Heroes[3].Hp;
                match.Until(FirstStrike + 100);
                Assert.Equal(new[] { 0 }, match.Orders.Where(o => o.Command.Verb is Verb.CastW).Select(o => o.Command.Seat).Distinct());
                Assert.Single(match.Told(SmithEventKind.SealBroken));
                Assert.Equal(full - match.World.Heroes[3].MaxHp * SmithWaves.ReturnBp / 10_000, match.World.Heroes[3].Hp);
            }
        }

        [Fact]
        public void Claims_only_when_nobody_disturbs()
        {
            Assert.Equal(BotWishKind.Claim, Ask(Kneeling((0, -2_000, 0))).Kind);
            Assert.Equal(BotWishKind.Walk, Ask(Kneeling((0, -6_000, 0))).Kind);
            var archer = Kneeling(KiteKit.Hero, (0, -2_000, 0), (3, 4_500, 0));
            Assert.NotEqual(BotWishKind.Claim, Ask(archer).Kind); // he would shoot him out of every claim
            Assert.Equal(BotWishKind.Claim, Ask(Kneeling((0, -2_000, 0), (3, 4_500, 0))).Kind); // fists do not reach that far
            var disturbed = Ask(Kneeling((0, -2_000, 0), (3, 1_500, 0)));
            Assert.True(disturbed.Kind == BotWishKind.Attack && disturbed.TargetId == 4 || disturbed.Kind == BotWishKind.Cast, $"{disturbed.Kind}");
        }

        [Fact]
        public void Breaks_the_claim_of_a_foe()
        {
            // That one, though another foe is nearer.
            var match = new Match(Kneeling((3, 0, 2_000), (4, -4_000, 3_500)));
            match.Come(Team.Blue, BotSkill.Exact, 2, place: new Vec2(-6_000, 0), only: 0);
            match.Send(3, Verb.Claim);
            match.Until(match.World.Tick + 60);
            Assert.True(match.World.Heroes[3].Hp < match.World.Heroes[3].MaxHp && match.World.Heroes[4].Hp == match.World.Heroes[4].MaxHp);
            Assert.Single(match.Told(SmithEventKind.ClaimBroken));
            Assert.Empty(match.Told(SmithEventKind.Claimed));
        }

        [Fact]
        public void Goes_only_when_it_is_worth_it()
        {
            WorldState Before(params (int, int, int)[] places) => World(Spawn - 60, places);
            bool Goes(WorldState world, BotSkill? skill = null) => Desire(world, skill ?? BotSkill.Exact) > 0;

            Assert.True(Goes(Before((0, -20_000, 0))));
            var hurt = Before((0, -20_000, 0));
            hurt.Heroes[0].Hp = hurt.Heroes[0].MaxHp * 4 / 10;
            Assert.False(Goes(hurt));
            Assert.False(Goes(World(Spawn - 700, (0, -20_000, 0)))); // nothing was told of him yet
            Assert.False(Goes(World(Spawn - 700, (0, -9_000, 0)))); // nor to who happens to walk by
            Assert.False(Goes(World(Spawn + SmithClock.StayTicks + 1, (0, -20_000, 0)))); // gone
            Assert.False(Goes(World(Spawn + 900, (0, -20_000, 0)))); // too late for two seals

            // Two are nearer.
            Assert.False(Goes(Before((0, -30_000, 0), (1, -15_000, 0), (2, -15_000, 5_000))));

            // Three of them in the pit and nobody with me.
            Assert.False(Goes(Before((0, -10_000, 0), (3, 0, 3_000), (4, 0, -3_000), (5, 2_000, 0))));
            // All three seen far away.
            Assert.True(Goes(Before((0, -20_000, 26_000), (3, -12_000, 26_000))));

            // A beginner remembers him when he has long been there, a good player before he comes.
            int From(BotSkill skill)
            {
                for (int tick = Spawn - 450; tick < Spawn + 900; tick += 30)
                    if (Enumerable.Range(1, 12).Any(seed => Desire(World(tick, (0, -12_000, 0)), skill, (ulong)seed) > 0)) return tick - Spawn;
                return int.MaxValue;
            }
            Assert.InRange(From(BotSkill.Strong), -300, -200);
            Assert.InRange(From(BotSkill.Regular), -60, 40);
            Assert.InRange(From(BotSkill.Beginner), 150, 280);
        }

        [Fact]
        public void Knows_only_what_he_sees()
        {
            // A foe in the fog changes nothing, wherever he is, not even one just outside the pit.
            var wishes = new List<string>();
            foreach (var place in new[] { new Vec2(60_000, 0), new Vec2(40_000, -26_000), new Vec2(14_500, 0) })
            {
                var world = World(Spawn + 60, (0, -10_000, 0), (3, place.X, place.Y));
                Assert.False(TeamSight.Sees(world, Map.Sight, Team.Blue, world.UnitAt(3)));
                var wish = Ask(world);
                wishes.Add($"{wish.Kind} {wish.TargetId} {wish.Place}");
            }
            Assert.Single(wishes.Distinct());
        }

        [Fact]
        public void The_better_the_bots_the_more_often_he_is_claimed()
        {
            const int count = 8;
            int Claims(BotSkill skill)
            {
                int claims = 0;
                Parallel.For(0, count, i =>
                {
                    var world = new WorldState((ulong)(2_300 + i), Usual.Concat(Usual).ToArray());
                    var simulation = new Simulation(world, Map);
                    var bots = new MatchBots(Map, Enumerable.Range(0, 6).Select(s => new BotPlayer(s, MatchBots.RoleOf(s), skill, (ulong)(2_300 + i), $"p{s}")).ToArray());
                    while (!world.IsOver && world.Tick <= MatchClock.DrawTick)
                        Interlocked.Add(ref claims, simulation.Step(bots.Think(world)).SmithEvents.Count(e => e.Kind == SmithEventKind.Claimed));
                });
                return claims;
            }
            int beginner = Claims(BotSkill.Beginner), regular = Claims(BotSkill.Regular), strong = Claims(BotSkill.Strong);
            _output.WriteLine($"claims in {count} matches: beginner {beginner}, regular {regular}, strong {strong}");
            Assert.True(beginner < regular && regular < strong && strong >= 2 * count, $"{beginner} {regular} {strong}");
        }

        /// <summary>Heroes on the map, everybody else at home.</summary>
        private static WorldState World(int tick, params (int Seat, int X, int Y)[] places) => World(JinwooKit.Hero, tick, places);

        private static WorldState World(HeroDef foe, int tick, params (int Seat, int X, int Y)[] places)
        {
            var world = new WorldState(1, Enumerable.Range(0, 6).Select(s => s < 3 ? JinwooKit.Hero : foe).ToArray());
            world.Place(TestField.Crossroads);
            world.Tick = tick;
            if (tick >= Spawn && tick < Spawn + SmithClock.StayTicks) world.SmithMemory = new SmithRun(Spawn - 1).Until(tick).State;
            foreach (var (seat, x, y) in places) world.Heroes[seat].Position = new Vec2(x, y);
            return world;
        }

        private static WorldState Kneeling(params (int, int, int)[] places) => Kneeling(JinwooKit.Hero, places);

        private static WorldState Kneeling(HeroDef foe, params (int, int, int)[] places)
        {
            var kneeling = SmithMatch.Kneeling();
            var world = World(foe, kneeling.World.Tick, places);
            world.SmithMemory = kneeling.Smith;
            return world;
        }

        private static IBotMode Smith => BotPlayer.UsualModes().Single(m => m.GetType().Name == "SmithMode");

        private static BotWish Ask(WorldState world)
        {
            BotWish last = default;
            var bot = new BotPlayer(0, BotRole.UpperLane, BotSkill.Exact, 1, "a", new IBotMode[] { Smith });
            int start = world.Tick;
            for (; world.Tick <= start + 24; world.Tick += 6) last = bot.Think(world.Tick, TeamView.Of(world, Map, Team.Blue)) ?? last;
            world.Tick = start;
            return last;
        }

        private static int Desire(WorldState world, BotSkill skill, ulong seed = 1)
        {
            var asks = new Listens();
            var bot = new BotPlayer(0, BotRole.UpperLane, skill, seed, "a", new IBotMode[] { asks });
            // Long enough to have noticed everybody.
            int start = world.Tick;
            for (int i = 0; i < 4; i++, world.Tick += skill.ThinkTicks - world.Tick % skill.ThinkTicks) bot.Think(world.Tick, TeamView.Of(world, Map, Team.Blue));
            world.Tick = start;
            return asks.Last;
        }

        private sealed class Listens : IBotMode
        {
            public int Last;
            public int Desire(BotScene scene) => Last = Smith.Desire(scene);
            public BotWish Act(BotScene scene) => default;
        }

        private sealed class Stays : IBotMode
        {
            public int Desire(BotScene scene) => 1;
            public BotWish Act(BotScene scene) => default;
        }

        private sealed class Waits : IBotMode
        {
            private readonly Vec2 _place;
            public Waits(Vec2 place) => _place = place;
            public int Desire(BotScene scene) => 1;
            public BotWish Act(BotScene scene) => BotWish.Walk(_place);
        }

        /// <summary>Bots of one team who only think of the Smith.</summary>
        private sealed class Match
        {
            private readonly Simulation _simulation;
            private readonly List<StampedCommand> _sent = new();
            private MatchBots? _bots;

            public Match(int tick, HeroDef[] heroes)
            {
                World = new WorldState(1, heroes.Concat(heroes).ToArray());
                World.Place(TestField.Crossroads);
                World.Tick = tick;
                if (tick > Spawn) World.SmithMemory = new SmithRun(Spawn - 1).Until(tick).State;
                _simulation = Of(World);
            }

            public Match(WorldState world) => _simulation = Of(World = world);

            private static Simulation Of(WorldState world)
            {
                var idle = new IdleStages();
                return new Simulation(world, new StageSet { Lanes = idle, Camps = idle, Economy = idle, Ending = idle }, Map);
            }

            public WorldState World { get; }
            public List<(int Tick, SmithEvent Event)> All { get; } = new();
            public List<StampedCommand> Orders { get; } = new();
            public List<(int Tick, SmithEvent Event)> Told(SmithEventKind kind) => All.Where(e => e.Event.Kind == kind).ToList();

            public void Come(Team team, BotSkill skill, ulong seed, IBotMode? mode = null, Vec2? place = null, int only = -1)
            {
                int first = team == Team.Blue ? 0 : 3, side = team == Team.Blue ? -1 : 1;
                var seats = Enumerable.Range(0, 3).Where(i => only < 0 || i == only).ToArray();
                foreach (int i in seats) World.Heroes[first + i].Position = place ?? new Vec2(side * 14_000, 1_000 * i);
                _bots = new MatchBots(Map, seats.Select(i => new BotPlayer(first + i, MatchBots.RoleOf(first + i), skill, seed, $"p{i}", new[] { mode ?? Smith })).ToArray());
            }

            public void Send(int seat, Verb verb) => _sent.Add(new StampedCommand(World.Tick, new Command(seat, 1, 0, verb, 0, 0, 0)));

            public void Until(int tick)
            {
                while (World.Tick < tick)
                {
                    int now = World.Tick;
                    var orders = _sent.Concat(_bots?.Think(World) ?? Array.Empty<StampedCommand>()).ToArray();
                    _sent.Clear();
                    Orders.AddRange(orders);
                    foreach (var told in _simulation.Step(orders).SmithEvents) All.Add((now, told));
                }
            }
        }
    }
}
