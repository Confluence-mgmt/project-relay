using System.Diagnostics;
using Relay.Sim;
using Relay.Sim.Tests.World;
using Xunit.Abstractions;

namespace Relay.Sim.Tests.Lanes
{
    // The upper road runs along y = 26000 between the gates at x = -46000 and 46000. Ticks are written out: 30 per second.
    public class LanesAliveTests
    {
        private readonly ITestOutputHelper _output;

        public LanesAliveTests(ITestOutputHelper output) => _output = output;

        [Fact]
        public void A_match_without_heroes()
        {
            var match = new LaneMatch();
            int met = 0, most = 0;
            var sides = new HashSet<(Team, bool)>();
            while (match.World.Tick <= 27_000)
            {
                int now = match.World.Tick;
                var tick = match.Step();
                var world = match.World;

                // 25 s = 750. From 10:00 on every second wave has a ram. Two teams, two roads.
                int due = now % 750 != 0 || now >= 27_000 ? 0 : 4 * (now >= 18_000 && now % 1_500 == 0 ? 6 : 5);
                Assert.Equal(due, tick.Announcements.Count(a => a.Kind == MatchEventKind.Spawned));

                AssertMirrored(world);
                most = Math.Max(most, world.Minions.Length);
                if (met == 0 && match.Events.Any(e => e.Kind == SimEventKind.AttackStarted))
                {
                    met = now;
                    _output.WriteLine($"First attack on tick {now}, front at {world.Minions.Where(m => m.Team == Team.Blue).Max(m => m.Place.X)}");
                }
                if (now < 600)
                    foreach (var m in world.Minions.Where(m => Math.Abs(Math.Abs(m.Place.X) - 46_000) < 150 && m.Lane == SmithLane.Upper)) sides.Add((m.Team, m.Place.Y > 26_000));
            }
            _output.WriteLine($"Most at once {most}, deepest overlap {match.DeepestOverlap} mm, cast ids {match.World.TakeCastId()}");

            Assert.Equal(4, sides.Count); // both teams pass their own gate on both sides
            Assert.InRange(met, 450, 570); // 68 m at 4 m/s is 17 s
            Assert.True(match.Events.Count(e => e.Kind == SimEventKind.Damage && e.Flags == SimEventFlags.Lethal) > 500);
            Assert.InRange(match.DeepestOverlap, 0, 350);
            // Nobody has an edge, so no gate is ever reached, and at 15:00 all minions go.
            Assert.All(match.World.Structures, s => Assert.Equal(LaneNumbers.Of(s.Kind).MaxHp, s.State.Hp));
            Assert.Empty(match.World.Minions);
            Assert.Contains(match.Announcements, a => a.Kind == MatchEventKind.Removed && a.Tick == 27_000);
            Assert.Equal(36, match.World.LanesMemory.Waves);
        }

        [Fact]
        public void T13_gate_then_core()
        {
            var match = new LaneMatch(waves: false, map: MapWithRedUpperGate());
            match.Hero(0, 42_500, 26_000).Hero(1, 58_500, 0);
            match.Send(0, Verb.AttackTarget, TestField.RedUpperGate).Send(1, Verb.AttackTarget, TestField.RedCore).Until(300);

            // No wave: 15% of 100. The core cannot be hurt.
            Assert.All(HurtBy(1), e => Assert.Equal(15, e.Amount));
            Assert.True(HurtBy(1).Length >= 9);
            Assert.Empty(HurtBy(2));

            // With a wave near the gate all of it counts. The minions do their part, and rams twice.
            for (int i = 0; i < 6; i++) match.Minion(Team.Blue, 34_000 - 1_000 * i, 26_000, UnitKind.SiegeRam);
            while (match.World.FallenGates == 0)
            {
                Assert.True(match.World.Tick < 2_000, "The gate stands.");
                Assert.Equal(4_500, match.World.Structures[3].State.Hp);
                match.Step();
            }
            int fell = match.World.Tick;
            _output.WriteLine($"The gate fell on tick {fell - 1}");
            Assert.Contains(HurtBy(1), e => e.Amount == 100);
            Assert.Contains(match.Events, e => e.TargetId == TestField.RedUpperGate && EntityIds.IsMinion(e.SourceId) && e.Kind == SimEventKind.Damage && e.Amount == 130);
            Assert.Equal(4, match.World.FallenGates);

            // The way is open: they walk where it stood, and on to the core, which can be hurt now.
            bool crossed = false;
            match.Step();
            while (!match.Events.Any(e => e.TargetId == TestField.RedCore && EntityIds.IsMinion(e.SourceId) && e.Kind == SimEventKind.Damage))
            {
                Assert.True(match.World.Tick < fell + 900, "Nobody got to the core.");
                match.Step();
                crossed |= match.World.Minions.Any(m => (m.Place - new Vec2(46_000, 26_000)).Length < 1_500);
            }
            Assert.True(crossed);
            Assert.Equal(15, HurtBy(2)[0].Amount);
            Assert.True(HurtBy(2)[0].Tick >= fell);
            Assert.Contains(HurtBy(2), e => e.Amount == 100);

            SimEvent[] HurtBy(int hero) => match.Events.Where(e => e.SourceId == hero && e.Kind == SimEventKind.Damage).ToArray();
        }

        [Fact]
        public void A_gate_against_one_wave()
        {
            var match = new LaneMatch(waves: false);
            for (int i = 0; i < 5; i++) match.Minion(Team.Blue, 30_000 - 1_200 * i, 26_000, i < 3 ? UnitKind.MeleeMinion : UnitKind.RangedMinion);
            while (match.World.Minions.Length > 0 && match.World.Tick < 3_000) match.Step();
            int first = match.Events.First(e => e.SourceId == TestField.RedUpperGate).Tick, hp = match.World.Structures[4].State.Hp;
            _output.WriteLine($"The wave lived {match.World.Tick - first} ticks in its reach. The gate has {hp} left.");
            Assert.Empty(match.World.Minions);
            Assert.InRange(hp, 900, 2_200);
        }

        [Fact]
        public void Minion_manners()
        {
            // Two minions fight. Then a hero hurts the hero beside one of them, who helps for 2 s and goes back.
            var match = new LaneMatch(waves: false).Hero(0, -1_500, 27_500).Hero(3, 200, 27_500, immune: false);
            int blue = match.Minion(Team.Blue, 0, 25_000, UnitKind.SiegeRam), red = match.Minion(Team.Red, 1_300, 25_000, UnitKind.SiegeRam);
            match.Until(60);
            Assert.All(StartsOf(red), e => Assert.Equal(blue, e.TargetId));
            match.Send(0, Verb.AttackTarget, 4).Step();
            match.Until(70).Send(0, Verb.Stop).Until(300);
            int hurt = match.Events.First(e => e.SourceId == 1 && e.TargetId == 4 && e.Kind == SimEventKind.Damage).Tick;
            Assert.All(StartsOf(red).Where(e => e.Tick > hurt && e.Tick < hurt + 60), e => Assert.Equal(1, e.TargetId));
            Assert.Contains(StartsOf(red), e => e.TargetId == 1);
            Assert.Equal(blue, StartsOf(red).Last(e => e.Tick < 300).TargetId);
            Assert.All(StartsOf(blue), e => Assert.Equal(red, e.TargetId)); // nobody hurt its side

            // A hero lures one back along the road. After 7 m it lets him go and marches on.
            match = new LaneMatch(waves: false).Hero(3, -3_500, 26_000);
            int lured = match.Minion(Team.Blue, 0, 26_000);
            int west = 0;
            for (int t = 0; t < 400; t++)
            {
                if (match.World.Minions.Length == 0) break;
                // Always just out of reach.
                match.World.Heroes[3].Position = new Vec2(Math.Min(-3_500, match.PlaceOf(lured).X - 3_000), 26_000);
                match.Step();
                west = Math.Min(west, match.PlaceOf(lured).X);
            }
            Assert.InRange(west, -7_300, -6_900);
            Assert.True(match.PlaceOf(lured).X > 10_000, $"It is at {match.PlaceOf(lured)}");

            // Another goes into the jungle where the path leaves the road. It follows to the edge at most. LaneMatch checks every tick.
            match = new LaneMatch(waves: false).Hero(3, -10_000, 23_500);
            int near = match.Minion(Team.Blue, -13_000, 26_000);
            match.Until(10);
            Assert.True(match.PlaceOf(near).Y < 26_000);
            match.Send(3, Verb.Move, x: -15_000, y: 19_000).Until(400);
            Assert.True(match.PlaceOf(near).X > 10_000, $"It is at {match.PlaceOf(near)}");

            SimEvent[] StartsOf(int id) => match.Events.Where(e => e.SourceId == id && e.Kind == SimEventKind.AttackStarted).ToArray();
        }

        [Fact]
        public void Heroes_walk_through_a_wave()
        {
            // The same walk with and without a wave of both sides in the way: minions yield, heroes never do.
            var alone = Walk(false, out _);
            var among = Walk(true, out int deepest);
            Assert.Equal(alone, among);
            Assert.InRange(deepest, 0, 400);

            static List<Vec2> Walk(bool crowd, out int deepest)
            {
                var match = new LaneMatch(waves: false).Hero(0, 12_000, 26_000);
                if (crowd)
                    for (int i = 0; i < 10; i++) match.Minion(i < 5 ? Team.Blue : Team.Red, i < 5 ? -1_200 * i : 1_200 + 1_200 * (i - 5), 26_000, i % 5 < 3 ? UnitKind.MeleeMinion : UnitKind.RangedMinion);
                match.Until(80).Send(0, Verb.Move, x: -12_000, y: 26_000);
                var places = new List<Vec2>();
                deepest = 0;
                for (int i = 0; i < 150; i++)
                {
                    match.Step();
                    var hero = match.World.Heroes[0].Position;
                    places.Add(hero);
                    foreach (var m in match.World.Minions) deepest = Math.Max(deepest, 850 - (int)(m.Place - hero).Length);
                }
                return places;
            }
        }

        [Fact]
        public void A_crowd_stands_around_its_target()
        {
            // 24 want the same hero and about ten have room. The others wait behind them: nobody circles, trembles or stands in a friend.
            var match = new LaneMatch(waves: false).Hero(3, 0, 26_000);
            for (int i = 0; i < 24; i++) match.Minion(Team.Blue, -3_000 - 900 * (i / 4), 24_600 + 900 * (i % 4));
            match.Until(200);
            var walked = new Dictionary<int, long>();
            for (int i = 0; i < 200; i++)
            {
                match.Step();
                foreach (var m in match.World.Minions) walked[m.Id] = walked.GetValueOrDefault(m.Id) + (m.Place - m.StartPlace).Length;
            }
            Assert.InRange(match.Events.Where(e => e.Kind == SimEventKind.AttackStarted && e.Tick > 200).Select(e => e.SourceId).Distinct().Count(), 8, 24);
            Assert.InRange(walked.Values.Average(), 0, 2_000); // of 26 m in this time
            Assert.InRange(match.DeepestOverlap, 0, 350);
        }

        [Fact]
        public void State_is_complete_and_can_be_copied()
        {
            var match = new LaneMatch();
            match.Until(800);
            var copy = new LaneStage();
            var world = match.World;
            var tried = new List<string>();
            Assert.Empty(StateFields.NotInChecksum(world.LanesMemory, () => TestWorlds.Checksum(world), tried));
            Assert.Contains("LanesState.Waves", tried);

            var seen = new HashSet<ulong> { TestWorlds.Checksum(world) };
            foreach (var path in new[] { new MinionPath { Side = 5 }, new MinionPath { Detour = 5 }, new MinionPath { DetourEndTick = 5 }, new MinionPath { WaitEndTick = 5 },
                new MinionPath { Anchor = new Vec2(5, 0) }, new MinionPath { Anchor = new Vec2(0, 5) }, new MinionPath { StalledTicks = 5 } })
            {
                world.Minions[0].Path = path;
                Assert.True(seen.Add(TestWorlds.Checksum(world)));
            }
            Assert.Equal(6, typeof(MinionPath).GetProperties().Length); // a new one belongs in the list above

            var idle = new IdleStages();
            var one = new LaneMatch();
            one.Until(1_300);
            var other = new Simulation(one.World.Clone(), new StageSet { Lanes = copy, Camps = idle, Economy = idle, Ending = idle }, TestField.Map, TestField.Crossroads);
            for (int i = 0; i < 400; i++)
            {
                one.Step();
                other.Step(Array.Empty<StampedCommand>());
                Assert.Equal(TestWorlds.Checksum(one.World), TestWorlds.Checksum(other.World));
            }
        }

        [Fact]
        public void Cheap_enough()
        {
            // 60 minions in one fight, and all six heroes among them: more than a match ever has in one place.
            var times = new List<double>();
            for (int round = 0; round < 4; round++)
            {
                var match = Crowd();
                for (int t = 0; t < 120; t++)
                {
                    var clock = Stopwatch.StartNew();
                    match.StepOnly();
                    if (round > 0) times.Add(clock.Elapsed.TotalMilliseconds);
                }
                Assert.InRange(match.World.TakeCastId(), 60, int.MaxValue); // it was a fight: the front ranks attack about three times each
                Assert.InRange(match.World.Minions.Length, 20, 60);
            }
            times.Sort();
            _output.WriteLine($"A tick takes {times[times.Count / 2]:0.000} ms, the slowest tenth {times[times.Count * 9 / 10]:0.000} ms");
            Assert.InRange(times[times.Count / 2], 0, 3.0); // the middle one: others work on this machine too

            static LaneMatch Crowd()
            {
                var match = new LaneMatch(waves: false);
                for (int seat = 0; seat < 6; seat++) match.Hero(seat, seat < 3 ? -3_000 : 3_000, 24_000 + 2_000 * (seat % 3));
                for (int i = 0; i < 30; i++)
                    foreach (var team in new[] { Team.Blue, Team.Red })
                        match.Minion(team, (team == Team.Blue ? -1 : 1) * (2_000 + 1_000 * (i / 6)), 23_500 + 1_000 * (i % 6), i % 5 < 3 ? UnitKind.MeleeMinion : i % 5 == 3 ? UnitKind.RangedMinion : UnitKind.SiegeRam);
                return match;
            }
        }

        /// <summary>East and west swapped it is the same world: on each road the first blue minion is the first red one, and so on.</summary>
        private static void AssertMirrored(WorldState world)
        {
            foreach (var lane in new[] { SmithLane.Upper, SmithLane.Lower })
            {
                var blue = world.Minions.Where(m => m.Lane == lane && m.Team == Team.Blue).ToArray();
                var red = world.Minions.Where(m => m.Lane == lane && m.Team == Team.Red).ToArray();
                if (blue.Length != red.Length) Assert.Fail($"Tick {world.Tick - 1}: {blue.Length} blue and {red.Length} red minions on the {lane} road");
                for (int i = 0; i < blue.Length; i++)
                    if (blue[i].Place != new Vec2(-red[i].Place.X, red[i].Place.Y) || blue[i].State.Hp != red[i].State.Hp || blue[i].Kind != red[i].Kind
                        || blue[i].MoveRemainder != new Vec2(-red[i].MoveRemainder.X, red[i].MoveRemainder.Y) || blue[i].Facing.X != -red[i].Facing.X)
                        Assert.Fail($"Tick {world.Tick - 1}: {blue[i].Id} at {blue[i].Place} with {blue[i].State.Hp} HP and {red[i].Id} at {red[i].Place} with {red[i].State.Hp} HP");
            }
        }

        /// <summary>The real map, on which the red upper gate leaves open ground when it falls.</summary>
        private static MatchMap MapWithRedUpperGate()
        {
            var grid = TestField.Map.GridOf(350, 0);
            return new MatchMap(TestField.Map.Sight, 4, radius => TestField.Map.GridOf(radius, 0), fallen => Enumerable.Range(0, grid.CellCount)
                .Select(cell => grid.IsGround(cell) || (fallen & 4) != 0 && Ranges.InRange(grid.CenterOf(cell), new Vec2(46_000, 26_000), 2_000)).ToArray(), 500, 350);
        }
    }
}
