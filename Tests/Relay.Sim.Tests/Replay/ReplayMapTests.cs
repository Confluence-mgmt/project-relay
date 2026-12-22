using Relay.Sim.Tests.Movement;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Replay
{
    /// <summary>Matches on a real map. A replay names the map, and whoever plays it hands the map in.</summary>
    public class ReplayMapTests
    {
        private static readonly NamedMap Real = new NamedMap("test-map", RealMap.Map);

        private static StampedCommand Order(int tick, int seat, Verb verb, int x = 0, int y = 0, int target = 0) =>
            new StampedCommand(tick, new Command(seat, tick + 1, 0, verb, target, x, y));

        /// <summary>Blue walks around its own core, which stands in the straight way.</summary>
        private static ReplayRecorder Walk(int ticks, NamedMap? told, MatchMap? map, HeroDef? hero = null)
        {
            var heroes = Enumerable.Repeat(hero ?? HeroDef.Jinwoo, 6).ToArray();
            var recorder = new ReplayRecorder(new Simulation(1, heroes, map), TestReplays.Rules, map: told);
            for (int tick = 0; tick < ticks; tick++)
                recorder.Step(tick == 5 ? new[] { Order(5, 0, Verb.Move, -50_000), Order(5, 1, Verb.Move, -50_000, 2_000) } : TestReplays.Nothing);
            return recorder;
        }

        private static ReplayVerdict Verify(MatchReplay replay, NamedMap? map) => ReplayVerifier.Verify(TestReplays.Read(replay.ToBytes()), TestReplays.Rules, map);

        [Fact]
        public void The_map_is_part_of_the_replay()
        {
            var recorder = Walk(200, Real, RealMap.Map);
            var replay = TestReplays.Read(recorder.ToReplay().ToBytes());
            Assert.Equal("test-map", replay.MapName);
            var verdict = Verify(replay, Real);
            Assert.True(verdict.Outcome == ReplayOutcome.Match, verdict.Message);

            // The walls were really there: without them the same orders give another match.
            var player = new ReplayPlayer(replay, Real);
            var open = new ReplayPlayer(Walk(200, null, null).ToReplay());
            var difference = ReplayVerifier.FirstDifference(player, open);
            Assert.Equal(5, difference!.Tick);

            // Not here, or another one: refused in words, not a verdict about the match.
            var missing = Verify(replay, null);
            Assert.Equal(ReplayOutcome.Incompatible, missing.Outcome);
            Assert.Contains("test-map", missing.Message);
            Assert.Contains("not available", missing.Message);
            var other = Verify(replay, new NamedMap("other-map", RealMap.Map));
            Assert.Equal(ReplayOutcome.Incompatible, other.Outcome);
            Assert.Contains("test-map", other.Message);
            Assert.Contains("other-map", other.Message);
            Assert.Contains("test-map", Assert.Throws<ArgumentException>(() => new ReplayPlayer(replay)).Message);

            // A match on open ground names none, and is not played on one.
            var none = Walk(60, null, null).ToReplay();
            Assert.Null(TestReplays.Read(none.ToBytes()).MapName);
            Assert.Equal(ReplayOutcome.Match, Verify(none, null).Outcome);
            Assert.Equal(ReplayOutcome.Incompatible, Verify(none, Real).Outcome);
        }

        [Fact]
        public void A_recorder_that_was_told_the_wrong_map_makes_no_wrong_replay()
        {
            // The match has a map and the recorder does not know its name.
            var untold = Walk(60, null, RealMap.Map).ToReplay();
            Assert.Equal(NamedMap.Unnamed, untold.MapName);
            Assert.Equal(ReplayOutcome.Incompatible, Verify(untold, null).Outcome);
            Assert.Throws<ArgumentException>(() => new NamedMap(NamedMap.Unnamed, RealMap.Map));

            // The other way round it is a mistake in the program, and shows on the first tick.
            Assert.Contains("test-map", Assert.Throws<InvalidOperationException>(() => Walk(1, Real, null)).Message);
        }

        [Theory]
        [InlineData("")]
        [InlineData("line\nbreak")]
        [InlineData("a name that is longer than thirty-two")]
        public void A_name_can_be_printed(string name)
        {
            Assert.Throws<ArgumentException>(() => new NamedMap(name, RealMap.Map));
            Assert.Throws<ArgumentException>(() => new MatchReplay("r", 1, TestReplays.Heroes(), 0, Array.Empty<ReplayCommand>(), new[] { 1UL }, name));
        }

        /// <summary>From a stranger: heroes of a size that no grid of this map is for.</summary>
        [Fact]
        public void Heroes_that_do_not_fit_the_map_are_refused()
        {
            var made = new MatchReplay(TestReplays.Rules, 1, TestReplays.Heroes(), 0, Array.Empty<ReplayCommand>(), new[] { 1UL }, "test-map");
            var verdict = Verify(made, Real);
            Assert.Equal(ReplayOutcome.Incompatible, verdict.Outcome);
            Assert.Contains("test-map", verdict.Message);
        }

        /// <summary>
        /// Nothing planted: the end of an endless attack overflows. The orders of that tick also ask the map for ways, so only
        /// a crash on the same map leaves the same half-changed world. The target is a core, because that is seen from everywhere.
        /// </summary>
        [Theory]
        [InlineData(47)]
        [InlineData(60)] // on a checkpoint
        public void A_crash_on_the_map(int crashTick)
        {
            var endless = new HeroDef(4_000, 5_500, 500, new BasicAttackDef(100, 200_000, int.MaxValue, int.MaxValue - 1, 0));
            var map = new NamedMap("test-map", TestField.Map);
            ReplayRecorder Crash(NamedMap? told, MatchMap on, HeroDef hero, StampedCommand last)
            {
                var recorder = Walk(crashTick, told, on, hero);
                Assert.Throws<OverflowException>(() => recorder.Step(new[]
                {
                    Order(crashTick, 2, Verb.Move, -50_000), Order(crashTick, 4, Verb.Move, 50_000), last,
                }));
                return recorder;
            }

            var crashed = Crash(map, TestField.Map, endless, Order(crashTick, 5, Verb.AttackTarget, target: TestField.BlueCore));
            var replay = crashed.ToReplay();
            Assert.Equal((crashTick, "test-map"), (replay.FinalTick, replay.MapName));
            Assert.Equal(CrashPlayback.Same, crashed.Fault!.Playback);
            var verdict = Verify(replay, map);
            Assert.True(verdict.Outcome == ReplayOutcome.Match, verdict.Message);

            // Without the map it cannot be played, and that is what it says. A recorder must be told of one with cores, so here it is an
            // endless cooldown on the plain map.
            var tired = new HeroDef(4_000, 5_500, 500, endless.Basic, q: new AbilityDef(int.MaxValue - 1, 10, strikes: new StrikeDef(5, 1, 0, 100, 2_000, 60)));
            var untold = Crash(null, RealMap.Map, tired, Order(crashTick, 5, Verb.CastQ, x: 1_000));
            Assert.Equal(crashTick / 30 * 30, untold.ToReplay().FinalTick);
            Assert.Equal(CrashPlayback.NotPlayable, untold.Fault!.Playback);
        }

        [Fact]
        public void A_match_on_the_map_leaves_the_map_as_it_was()
        {
            // Two matches at once, tick by tick, against each alone.
            var alone = Walk(150, Real, RealMap.Map).ToReplay().ToBytes();
            var a = new ReplayPlayer(TestReplays.Read(alone), Real);
            var b = new ReplayPlayer(TestReplays.Read(alone), Real);
            for (int i = 0; i < 20; i++) a.Step();
            while (!a.IsAtEnd) { a.Step(); b.Step(); }
            while (!b.IsAtEnd) b.Step();
            Assert.Equal(TestWorlds.Checksum(a.World), TestWorlds.Checksum(b.World));
        }
    }
}
