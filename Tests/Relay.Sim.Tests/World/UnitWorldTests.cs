using System.Diagnostics;
using Relay.Sim;
using Relay.Sim.Tests.Combat;
using Relay.Sim.Tests.Loop;
using Relay.Sim.Tests.Movement;
using Relay.Sim.Tests.Replay;
using Xunit.Abstractions;

namespace Relay.Sim.Tests.World
{
    public class UnitWorldTests
    {
        private static readonly Direction East = Direction.From(new Vec2(1, 0));
        private readonly ITestOutputHelper _output;

        public UnitWorldTests(ITestOutputHelper output) => _output = output;

        [Fact]
        public void Every_unit_field_changes_the_checksum()
        {
            var world = TestWorlds.Busy();
            var tried = new List<string>();
            var empty = new List<string>();
            var missed = StateFields.NotInChecksum(world, () => TestWorlds.Checksum(world), tried, empty);
            TestWorlds.AssertBusy(empty);
            Assert.True(missed.Count == 0, "Not in WriteTo: " + string.Join(", ", missed));
            foreach (string field in new[]
            {
                "Minions[1].Id", "Minions[1].Team", "Minions[1].Lane", "Minions[1].Place.X", "Minions[1].StartPlace.Y", "Minions[1].MoveRemainder.X",
                "Minions[1].Facing.X", "Minions[1].CastId", "Minions[1].State.Hp", "Minions[1].State._pursuitStart.X", "Minions[1].State._attackers._third.EndTick",
                "Structures[1].Id", "Structures[1].Lane", "Structures[1].GateFlag", "Structures[1].CastId", "Structures[1].State.IsImmune",
                "Camps[1].Id", "Camps[1].Place.X", "Camps[1].StartPlace.X", "Camps[1].CastId", "Camps[1].State.Tell.LandTick", "Camps[1].State._blueTimer.ReturnTick",
                "Heroes[0].Rank", "Heroes[0].ImmuneEndTick", "_nextMinionId", "Status", "Projectiles[0].TargetTeam", "FollowingShots[0].OwnerTeam",
            }) Assert.Contains("WorldState." + field, tried);

            // The length of each list too, also when it is empty.
            world = TestWorlds.New();
            var seen = new HashSet<ulong> { TestWorlds.Checksum(world) };
            world.SpawnMinion(UnitKind.MeleeMinion, Team.Blue, SmithLane.Upper, default, East);
            Assert.True(seen.Add(TestWorlds.Checksum(world)));
            world.AddStructure(TestField.Crossroads.Structures[0]);
            Assert.True(seen.Add(TestWorlds.Checksum(world)));
            world.AddCamp(TestField.Crossroads.Camps[0]);
            Assert.True(seen.Add(TestWorlds.Checksum(world)));
        }

        [Fact]
        public void Ids_say_who_it_is_and_only_go_up()
        {
            var units = new StandingUnits();
            var simulation = new Simulation(TestWorlds.New(), new StageSet { Lanes = units, Camps = units }, field: TestField.Crossroads);
            var world = simulation.World;
            Assert.Equal(new[] { 11, 12, 13, 14, 15, 16 }, world.Structures.Select(s => s.Id));
            Assert.Equal(new[] { (Team.Blue, UnitKind.Core), (Team.Blue, UnitKind.Gate), (Team.Blue, UnitKind.Gate), (Team.Red, UnitKind.Core), (Team.Red, UnitKind.Gate), (Team.Red, UnitKind.Gate) },
                world.Structures.Select(s => (s.Team, s.Kind)));
            Assert.Equal(new[] { 21, 22, 23, 24, 25, 26 }, world.Camps.Select(c => c.Id));
            for (int i = 0; i < 5; i++) Assert.Equal(101 + i, world.SpawnMinion(UnitKind.SiegeRam, (Team)(i % 2), SmithLane.Lower, new Vec2(i, 0), East));
            var ids = Enumerable.Range(0, world.UnitCount).Select(i => world.UnitAt(i).Id).ToArray();
            Assert.Equal(ids.Order(), ids);
            Assert.Equal(6 + 6 + 6 + 5, ids.Distinct().Count());
            // The camps have not come yet: they are in the list, and nobody finds them.
            foreach (int id in ids) Assert.Equal(!EntityIds.IsCamp(id), world.TryFind(id, out _));
            while (world.Tick < 301) simulation.Step(Array.Empty<StampedCommand>());
            foreach (int id in ids)
            {
                Assert.True(world.TryFind(id, out var unit));
                Assert.Equal(id, unit.Id);
                var kind = EntityIds.IsHero(id) ? UnitKind.Hero : EntityIds.IsCamp(id) ? UnitKind.Camp : EntityIds.IsMinion(id) ? UnitKind.SiegeRam : unit.Kind;
                Assert.Equal((kind, EntityIds.IsStructure(id)), (unit.Kind, unit.IsStructure));
            }
            foreach (int id in new[] { int.MinValue, -1, 0, 7, 10, 17, 20, 27, 30, EntityIds.Smith, 32, 99, 100, 106, int.MaxValue }) Assert.False(world.TryFind(id, out _));
            // Mirrored places have ids that differ by the same number, as with heroes.
            foreach (var field in new[] { TestField.Crossroads })
                Assert.All(Enumerable.Range(0, 3), i => Assert.Equal(-field.Structures[i].Place.X, field.Structures[i + 3].Place.X));
        }

        [Fact]
        public void A_field_is_checked_and_knows_both_ways()
        {
            var field = TestField.Crossroads;
            Assert.Equal(new Vec2(-62_000, 0), field.Road(Team.Blue, SmithLane.Upper)[0]);
            Assert.Equal(field.Road(Team.Blue, SmithLane.Lower).Reverse(), field.Road(Team.Red, SmithLane.Lower));
            Assert.Equal((field.Core(Team.Red), field.Fountain(Team.Blue)), (new Vec2(62_000, 0), new Vec2(-68_000, 0)));
            Assert.Throws<ArgumentException>(() => new StructurePlace(Team.Blue, UnitKind.Gate, default));
            Assert.Throws<ArgumentException>(() => new StructurePlace(Team.Blue, UnitKind.Core, default, SmithLane.Upper, 1));
            Assert.Throws<ArgumentException>(() => new StructurePlace(Team.Blue, UnitKind.Gate, default, SmithLane.Upper, 3));
            Assert.Throws<ArgumentException>(() => new MatchField(field.Structures.Take(3).ToArray(), field.Camps, new Vec2[2], new Vec2[2], 1, default, default, 1));
            // A map that cannot open these gates would crash when one falls.
            Assert.Throws<ArgumentException>(() => RealMap.Map.With(field));
        }

        [Fact]
        public void Replays_get_their_units_from_the_map()
        {
            var plain = new NamedMap("test-map", RealMap.Map);
            var full = new NamedMap("test-full", TestField.Map);
            var simulation = new Simulation(3, Enumerable.Repeat(HeroDef.Jinwoo, 6).ToArray(), full.Map);
            Assert.Equal((6, 6), (simulation.World.Structures.Length, simulation.World.Camps.Length));
            Assert.Throws<ArgumentException>(() => new ReplayRecorder(simulation, TestReplays.Rules, map: plain));

            var recorder = new ReplayRecorder(simulation, TestReplays.Rules, map: full);
            foreach (var arrived in CommandScript.Random(3, 200, 0, 3)) recorder.Step(arrived);
            var replay = TestReplays.Read(recorder.ToReplay().ToBytes());
            Assert.Equal(ReplayOutcome.Match, ReplayVerifier.Verify(replay, TestReplays.Rules, full).Outcome);
            Assert.Equal(ReplayOutcome.Incompatible, ReplayVerifier.Verify(replay, TestReplays.Rules, plain).Outcome);
        }

        [Fact]
        public void A_copy_with_units_goes_on_the_same()
        {
            var match = Fight(new WorldState(5, Enumerable.Repeat(TestWorlds.JinwooWithAbilities(), 6).ToArray()));
            var log = new List<ulong>();
            WorldState? copy = null;
            for (int i = 0; i < 500; i++)
            {
                if (i == 330) copy = match.World.Clone();
                match.Step(Orders(match.World));
                log.Add(TestWorlds.Checksum(match.World));
            }
            Assert.True(match.World.Camps[0].State.Hp < 1_800 && match.World.Minions.Length < 6);
            var again = Fight(copy!);
            for (int i = 330; i < 500; i++)
            {
                again.Step(Orders(again.World));
                Assert.Equal(log[i], TestWorlds.Checksum(again.World));
            }

            static Simulation Fight(WorldState world)
            {
                if (world.Tick == 0)
                {
                    world.Heroes[0].Position = new Vec2(-28_000, 13_000);
                    world.Heroes[3].Position = new Vec2(10_000, 0);
                    for (int i = 0; i < 6; i++) world.SpawnMinion(UnitKind.MeleeMinion, (Team)(i % 2), SmithLane.Upper, new Vec2(10_000 + 500 * i, 1_000), East);
                }
                var units = new StandingUnits();
                var idle = new IdleStages();
                return new Simulation(world, new StageSet { Lanes = units, Camps = units, Economy = idle, Ending = idle }, field: TestField.Crossroads);
            }

            static StampedCommand[] Orders(WorldState world)
            {
                int sequence = world.Tick + 1, minion = world.Minions.FirstOrDefault(m => m.Team == Team.Blue).Id;
                return new[] { new Command(0, sequence, 0, Verb.AttackTarget, TestField.WestFang, 0, 0), new Command(3, sequence, 0, Verb.AttackTarget, minion, 0, 0) }
                    .Where(_ => world.Tick % 20 == 1).Select(c => new StampedCommand(world.Tick, c)).ToArray();
            }
        }

        private struct Unfilled
        {
            public Vec2[]? Route { get; set; }
        }

        private sealed class Owner
        {
            public Unfilled Path { get; set; }
        }

        [Fact]
        public void An_array_nobody_has_set_counts_as_empty()
        {
            var owner = new Owner();
            var empty = new List<string>();
            Assert.Empty(StateFields.NotInChecksum(owner, () => 0, new List<string>(), empty));
            Assert.Equal(new[] { "Owner.Path.Route" }, empty);
            owner.Path = new Unfilled { Route = new[] { new Vec2(1, 2) } };
            Assert.Equal(new[] { "Owner.Path.Route[0].X", "Owner.Path.Route[0].Y" }, StateFields.NotInChecksum(owner, () => 0, new List<string>()));
        }

        [Fact]
        public void A_full_field_is_cheap()
        {
            var full = Standing(60);
            var empty = Standing(-1);
            Run(full, 500);
            Run(empty, 500);

            // The best of some rounds: a busy machine only ever makes it slower.
            double best = double.MaxValue, bestEmpty = double.MaxValue;
            long more = long.MaxValue;
            for (int round = 0; round < 10; round++)
            {
                var (bytes, ms) = Run(full, 300);
                var (emptyBytes, emptyMs) = Run(empty, 300);
                best = Math.Min(best, ms);
                bestEmpty = Math.Min(bestEmpty, emptyMs);
                more = Math.Min(more, bytes - emptyBytes);
            }
            _output.WriteLine($"{best:0.0000} ms a tick with 72 units, {bestEmpty:0.0000} without, {more} bytes more in 300 ticks");
            Assert.True(best < 1, $"A tick took {best} ms, the limit is 1.");
            Assert.True(more <= 0, $"The units allocated {more} bytes in 300 ticks.");

            // What the loop and the lists cost. What the units think has limits of its own, in the tests of each stage.
            static Simulation Standing(int minions)
            {
                var idle = new IdleStages();
                var world = new WorldState(1, Enumerable.Repeat(HeroDef.Jinwoo, 6).ToArray());
                var simulation = new Simulation(world, new StageSet { Lanes = idle, Camps = idle, Economy = idle, Ending = idle }, field: minions < 0 ? null : TestField.Crossroads);
                for (int i = 0; i < minions; i++) world.SpawnMinion(UnitKind.MeleeMinion, (Team)(i % 2), SmithLane.Upper, new Vec2(1_000 * i - 30_000, 26_000), East);
                return simulation;
            }

            static (long Bytes, double MsPerTick) Run(Simulation simulation, int ticks)
            {
                var nothing = Array.Empty<StampedCommand>();
                long bytes = GC.GetAllocatedBytesForCurrentThread();
                long start = Stopwatch.GetTimestamp();
                for (int i = 0; i < ticks; i++) simulation.Step(nothing);
                double ms = (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency / ticks;
                return (GC.GetAllocatedBytesForCurrentThread() - bytes, ms);
            }
        }
    }
}
