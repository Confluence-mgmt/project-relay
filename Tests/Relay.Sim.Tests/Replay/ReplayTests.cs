using System.Diagnostics;
using System.Runtime.InteropServices;
using Relay.Sim.Tests.Loop;
using Relay.Sim.Tests.World;
using Xunit.Abstractions;

namespace Relay.Sim.Tests.Replay
{
    public class ReplayTests
    {
        private readonly ITestOutputHelper _output;

        public ReplayTests(ITestOutputHelper output) => _output = output;

        [Fact]
        public void Contains_what_section_23_asks()
        {
            const int ticks = 3_010;
            var simulation = TestReplays.Match(seed: 0xfedcba9876543210);
            var start = TestWorlds.Checksum(simulation.World);
            var recorder = new ReplayRecorder(simulation, TestReplays.Rules);
            var answered = new List<(int Tick, int Seat, int Sequence)>();
            var checksums = new List<ulong> { start };
            int refused = 0;
            foreach (var arrived in TestReplays.Script(ticks))
            {
                int now = simulation.World.Tick;
                var tick = recorder.Step(arrived);
                answered.AddRange(tick.Commands.Select(c => (now, c.Command.Seat, c.Command.Sequence)));
                answered.AddRange(tick.Rejections.Select(r => (now, r.Seat, r.Sequence)));
                refused += tick.Rejections.Count;
                if (simulation.World.Tick % 30 == 0) checksums.Add(TestWorlds.Checksum(simulation.World));
            }
            checksums.Add(TestWorlds.Checksum(simulation.World));

            var replay = TestReplays.Read(recorder.ToReplay().ToBytes());

            Assert.Equal(TestReplays.Rules, replay.RulesVersion);
            Assert.Equal(0xfedcba9876543210, replay.Seed);
            Assert.Equal(start, TestWorlds.Checksum(replay.NewWorld()));
            Assert.Equal(ticks, replay.FinalTick);
            Assert.True(refused > 30, $"Only {refused} commands were refused.");
            Assert.Equal(answered, replay.Commands.Select(c => (c.ReadTick, c.Stamped.Command.Seat, c.Stamped.Command.Sequence)));
            // Tick 0, 30, 60 and so on, and the end.
            Assert.Equal(checksums, replay.Checksums);
            Assert.Equal(new[] { 0, 30, 60 }, Enumerable.Range(0, 3).Select(replay.CheckpointTick));
            Assert.Equal(new[] { 3_000, 3_010 }, Enumerable.Range(101 - 1, 2).Select(replay.CheckpointTick));
        }

        /// <summary>What players want from the Smith is in the file too, or the match would go another way when it is played again.</summary>
        [Fact]
        public void Claims_are_recorded()
        {
            var map = new NamedMap("test-map", TestField.Map);
            var simulation = new Simulation(5, Enumerable.Repeat(TestWorlds.JinwooWithAbilities(), 6).ToArray(), map.Map);
            var recorder = new ReplayRecorder(simulation, TestReplays.Rules, map: map);
            var world = simulation.World;
            var next = new List<StampedCommand>();
            int sequence = 0;
            void Send(Verb verb, int target = 0, int x = 0, int y = 0) => next.Add(new StampedCommand(world.Tick, new Command(0, ++sequence, 0, verb, target, x, y)));
            var told = new List<SmithEvent>();
            void Until(int tick)
            {
                while (world.Tick < tick)
                {
                    told.AddRange(recorder.Step(next.ToArray()).SmithEvents);
                    next.Clear();
                }
            }

            // Nobody is put anywhere by hand: a recording knows only orders. He walks to the pit, blocks two strikes, and claims.
            Send(Verb.Move, y: 5_000);
            foreach (int strike in new[] { 4_650, 5_130 }) // the one between them hits him, because his guard is not back yet
            {
                Until(strike - 60);
                Send(Verb.Move, y: 5_000);
                Until(strike);
                Send(Verb.CastW, x: 1_000);
            }
            Until(5_230);
            Assert.True(world.SmithMemory.IsKneeling, string.Join(" ", told.Select(t => t.Kind)));
            Send(Verb.Move, y: 2_000);
            Until(5_290);
            Send(Verb.Claim);
            Send(Verb.PingLane, 3);
            Until(5_300);
            Send(Verb.LetGo);
            Until(5_310);
            Send(Verb.Claim);
            Send(Verb.PingLane, (int)SmithLane.Lower);
            Until(5_500);
            var claimed = Assert.Single(told, t => t.Kind == SmithEventKind.Claimed);
            Assert.Equal((1, (SmithLane?)SmithLane.Lower), (claimed.HeroId, claimed.Lane));

            var replay = TestReplays.Read(recorder.ToReplay().ToBytes());
            Assert.Equal(new[] { Verb.Claim, Verb.PingLane, Verb.LetGo, Verb.Claim, Verb.PingLane },
                replay.Commands.Select(c => c.Stamped.Command).Where(c => c.Verb > Verb.Recall).OrderBy(c => c.Sequence).Select(c => c.Verb));
            var verdict = ReplayVerifier.Verify(replay, TestReplays.Rules, map);
            Assert.True(verdict.Outcome == ReplayOutcome.Match, verdict.Message);
        }

        [Fact]
        public void Every_number_survives_the_file()
        {
            var commands = new[]
            {
                new ReplayCommand(0, new StampedCommand(int.MinValue, new Command(5, int.MaxValue, int.MinValue, (Verb)int.MinValue, int.MaxValue, int.MinValue, int.MaxValue))),
                new ReplayCommand(0, new StampedCommand(0, new Command(5, int.MinValue, int.MaxValue, (Verb)int.MaxValue, int.MinValue, int.MaxValue, int.MinValue))),
                new ReplayCommand(29, new StampedCommand(28, new Command(0, 1, 2, Verb.Move, 3, 4, -5))),
            };
            var replay = new MatchReplay("a b~!", ulong.MaxValue, TestReplays.Heroes(), 30, commands, new[] { 0UL, ulong.MaxValue });

            var read = TestReplays.Read(replay.ToBytes());

            Assert.Equal(commands, read.Commands);
            Assert.Equal(replay.Checksums, read.Checksums);
            Assert.Equal((replay.RulesVersion, replay.Seed, replay.FinalTick), (read.RulesVersion, read.Seed, read.FinalTick));
            // Finds hero numbers that someone adds to HeroDef and forgets in the file.
            Assert.Empty(StateDiff.Fields(replay.NewWorld(), read.NewWorld()));
        }

        [Fact]
        public void Plays_back_identically()
        {
            var simulation = TestReplays.Match();
            var recorder = new ReplayRecorder(simulation, TestReplays.Rules);
            var original = new List<ulong>();
            foreach (var arrived in TestReplays.Script(5_000))
            {
                recorder.Step(arrived);
                original.Add(TestWorlds.Checksum(simulation.World));
            }

            var replay = TestReplays.Read(recorder.ToReplay().ToBytes());
            var verdict = ReplayVerifier.Verify(replay, TestReplays.Rules);
            Assert.True(verdict.Outcome == ReplayOutcome.Match, verdict.Message);

            var player = new ReplayPlayer(replay);
            var played = new List<ulong>();
            while (!player.IsAtEnd)
            {
                player.Step();
                played.Add(TestWorlds.Checksum(player.World));
            }
            ChecksumLog.AssertSame(original, played);
            Assert.Throws<InvalidOperationException>(() => player.Step());
            Assert.Contains(player.World.Heroes, h => h.Hp < h.Def.MaxHp);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(30)]
        [InlineData(31)]
        public void A_match_can_be_saved_at_any_moment(int ticks)
        {
            var recorder = new ReplayRecorder(TestReplays.Match(), TestReplays.Rules);
            foreach (var arrived in TestReplays.Script(ticks)) recorder.Step(arrived);
            var early = recorder.ToReplay();
            recorder.Step(TestReplays.Nothing); // does not touch what was handed out

            Assert.Equal(ticks, early.FinalTick);
            Assert.Equal(ReplayOutcome.Match, ReplayVerifier.Verify(TestReplays.Read(early.ToBytes()), TestReplays.Rules).Outcome);
            Assert.Equal(ReplayOutcome.Match, ReplayVerifier.Verify(recorder.ToReplay(), TestReplays.Rules).Outcome);
        }

        [Fact]
        public void Copies_that_differ_under_one_number_play_back()
        {
            // A client that uses one sequence number for several commands, and sends older ones late.
            var random = new RandomStream(3, "reused-numbers");
            var simulation = TestReplays.Match();
            var recorder = new ReplayRecorder(simulation, TestReplays.Rules);
            int refused = 0;
            for (int tick = 0; tick < 600; tick++)
            {
                var arrived = new List<StampedCommand>();
                for (int i = random.Next(8); i > 0; i--)
                {
                    var verb = random.Next(2) == 0 ? Verb.Move : (Verb)(2 + random.Next(6));
                    arrived.Add(new StampedCommand(Math.Max(0, tick - random.Next(3)),
                        new Command(random.Next(2), 1 + tick + random.Next(4), 0, verb, random.Next(8), random.Next(200_000) - 100_000, 0)));
                }
                refused += recorder.Step(arrived).Rejections.Count;
            }
            Assert.True(refused > 100);
            var verdict = ReplayVerifier.Verify(recorder.ToReplay(), TestReplays.Rules);
            Assert.True(verdict.Outcome == ReplayOutcome.Match, verdict.Message);
        }

        [Fact]
        public void Finds_the_first_difference()
        {
            var original = TestReplays.Record(1_500);
            var changed = TestReplays.Read(original.WithOneMoveChanged(fromTick: 720, out int tick).ToBytes());

            // One file alone gives the checkpoint.
            var verdict = ReplayVerifier.Verify(changed, TestReplays.Rules);
            Assert.Equal(ReplayOutcome.Different, verdict.Outcome);
            Assert.Equal(tick / 30 * 30 + 30, verdict.BadCheckpointTick);
            Assert.Equal(tick / 30 * 30, verdict.LastGoodTick);

            // A second one gives the tick and the field.
            var difference = ReplayVerifier.FirstDifference(new ReplayPlayer(original), new ReplayPlayer(changed));
            Assert.NotNull(difference);
            Assert.Equal(tick, difference!.Tick);
            Assert.Contains(difference.Fields, f => f.Path.EndsWith(".MoveGoal.X") && long.Parse(f.Actual) == long.Parse(f.Expected) + 1);
            Assert.All(difference.Fields, f => Assert.StartsWith("Heroes[", f.Path));

            Assert.Null(ReplayVerifier.FirstDifference(new ReplayPlayer(original), new ReplayPlayer(original)));
        }

        [Fact]
        public void A_difference_that_heals_between_checkpoints_needs_a_second_file()
        {
            MatchReplay Play(Verb first)
            {
                var recorder = new ReplayRecorder(TestReplays.Match(), TestReplays.Rules);
                for (int tick = 0; tick < 60; tick++)
                {
                    recorder.Step(tick == 33 ? new[] { new StampedCommand(33, new Command(1, 1, 0, first, 0, 0, 0)) }
                        : tick == 40 ? new[] { new StampedCommand(40, new Command(1, 2, 0, Verb.Stop, 0, 0, 0)) }
                        : TestReplays.Nothing);
                }
                return recorder.ToReplay();
            }

            var hold = Play(Verb.Hold);
            var changed = hold.With(commands: Play(Verb.Stop).Commands);
            Assert.Equal(ReplayOutcome.Match, ReplayVerifier.Verify(changed, TestReplays.Rules).Outcome);
            var difference = ReplayVerifier.FirstDifference(new ReplayPlayer(hold), new ReplayPlayer(changed));
            Assert.Equal((33, "Heroes[1].Order"), (difference!.Tick, difference.Fields.Single().Path));
        }

        private sealed class BrokenCombat : ICombatStage
        {
            private readonly CombatStage _real = new CombatStage();
            public Action<WorldState> Fault = _ => { };
            public void UpdateAttacks(WorldState world, TickData tick) => _real.UpdateAttacks(world, tick);
            public void ReleaseAttacks(WorldState world, TickData tick) => _real.ReleaseAttacks(world, tick);

            public void ResolveHits(WorldState world, TickData tick)
            {
                _real.ResolveHits(world, tick);
                if (world.Tick == 415) Fault(world);
            }
        }

        [Fact]
        public void Finds_the_first_difference_against_another_run()
        {
            // One replay, played by the real rules and by rules with a fault on tick 415.
            var replay = TestReplays.Record(600);
            ReplayPlayer Broken(Action<WorldState> fault) => new ReplayPlayer(replay,
                world => new Simulation(world, new CommandIntake(), new MovementStage(), new BrokenCombat { Fault = fault }));

            var difference = ReplayVerifier.FirstDifference(new ReplayPlayer(replay), Broken(w => w.Heroes[4].Hp--));
            Assert.Equal(415, difference!.Tick);
            var field = Assert.Single(difference.Fields);
            Assert.Equal("Heroes[4].Hp", field.Path);
            Assert.Equal(int.Parse(field.Expected) - 1, int.Parse(field.Actual));

            var stopped = ReplayVerifier.FirstDifference(new ReplayPlayer(replay), Broken(_ => throw new OverflowException("too big")));
            Assert.Equal(415, stopped!.Tick);
            Assert.Contains("too big", Assert.Single(stopped.Fields).Actual);
        }

        [Fact]
        public void Finds_a_difference_at_the_start_and_at_the_end()
        {
            var replay = TestReplays.Record(90);
            var heroes = TestReplays.Heroes();
            heroes[2] = HeroDef.Jinwoo;
            var other = ReplayVerifier.FirstDifference(new ReplayPlayer(replay), new ReplayPlayer(replay.With(heroes: heroes)));
            Assert.Equal(StateDifference.AtStart, other!.Tick);
            Assert.Contains(other.Fields, f => f.Path == "Heroes[2].Def.Basic.RangeMm" && f.Expected == "2200" && f.Actual == "2000");

            var shorter = TestReplays.Record(60);
            var end = ReplayVerifier.FirstDifference(new ReplayPlayer(replay), new ReplayPlayer(shorter));
            Assert.Equal(60, end!.Tick);
            Assert.Equal(("FinalTick", "90", "60"), (end.Fields[0].Path, end.Fields[0].Expected, end.Fields[0].Actual));
        }

        [Fact]
        public void Every_checkpoint_counts()
        {
            var replay = TestReplays.Record(100);
            Assert.Equal(5, replay.Checksums.Count); // 0, 30, 60, 90, 100
            for (int i = 0; i < 5; i++)
            {
                var checksums = replay.Checksums.ToArray();
                checksums[i] ^= 1;
                var verdict = ReplayVerifier.Verify(replay.With(checksums: checksums), TestReplays.Rules);
                Assert.Equal((ReplayOutcome.Different, replay.CheckpointTick(i)), (verdict.Outcome, verdict.BadCheckpointTick));
            }
        }

        [Fact]
        public void Other_rules_are_incompatible()
        {
            // Also when the match would play back differently: that is expected, not a failure.
            var replay = TestReplays.Record(300).WithOneMoveChanged(0, out _).With(rules: "relay-0.9");
            var verdict = ReplayVerifier.Verify(TestReplays.Read(replay.ToBytes()), "relay-1.0");
            Assert.Equal(ReplayOutcome.Incompatible, verdict.Outcome);
            Assert.Contains("relay-0.9", verdict.Message);
            Assert.Contains("relay-1.0", verdict.Message);
        }

        [Fact]
        public void Another_file_version_is_incompatible()
        {
            var file = TestReplays.Record(30).ToBytes();
            file[4]++;
            Assert.Equal(ReplayReadStatus.UnknownVersion, MatchReplay.TryRead(file, out var replay, out var problem));
            Assert.Null(replay);
            Assert.Contains("version", problem);
        }

        [Fact]
        public void The_recorder_wants_a_match_at_its_start()
        {
            var started = TestReplays.Match();
            started.Step(TestReplays.Nothing);
            Assert.Throws<ArgumentException>(() => new ReplayRecorder(started, TestReplays.Rules));

            var arranged = TestReplays.Match();
            arranged.World.Heroes[0].Hp--;
            Assert.Throws<ArgumentException>(() => new ReplayRecorder(arranged, TestReplays.Rules));

            Assert.Throws<ArgumentException>(() => new ReplayRecorder(TestReplays.Match(), "line\nbreak"));

            var stepped = TestReplays.Match();
            var recorder = new ReplayRecorder(stepped, TestReplays.Rules);
            stepped.Step(TestReplays.Nothing);
            Assert.Throws<InvalidOperationException>(() => recorder.Step(TestReplays.Nothing));
        }

        [Fact]
        public void A_full_recording_stops_and_the_match_goes_on()
        {
            var simulation = TestReplays.Match();
            var recorder = new ReplayRecorder(simulation, TestReplays.Rules, maxTicks: 45, maxCommands: 1_000);
            foreach (var arrived in TestReplays.Script(100)) recorder.Step(arrived);
            Assert.Equal((100, true), (simulation.World.Tick, recorder.IsFull));
            Check(45);

            simulation = TestReplays.Match();
            recorder = new ReplayRecorder(simulation, TestReplays.Rules, maxTicks: 1_000, maxCommands: 3);
            for (int i = 1; i <= 10; i++)
                recorder.Step(new[] { new StampedCommand(i - 1, new Command(0, i, 0, Verb.Move, 0, i, 0)) });
            Assert.Equal((10, true), (simulation.World.Tick, recorder.IsFull));
            Check(3);

            void Check(int finalTick)
            {
                var replay = recorder.ToReplay();
                Assert.Equal(finalTick, replay.FinalTick);
                Assert.Equal(ReplayOutcome.Match, ReplayVerifier.Verify(replay, TestReplays.Rules).Outcome);
            }
        }

        [Fact]
        public void A_fifteen_minute_match_is_small_and_cheap()
        {
            const int ticks = 15 * 60 * Simulation.TicksPerSecond;
            // Six players who each give about three orders a second.
            var random = new RandomStream(1, "clicks");
            var sequence = new int[6];
            var script = Enumerable.Range(0, ticks).Select(tick =>
            {
                var arrived = new List<StampedCommand>();
                for (int seat = 0; seat < 6; seat++)
                    if (random.Next(10) == 0)
                        arrived.Add(new StampedCommand(tick, new Command(seat, ++sequence[seat], tick - 3, Verb.Move, 0, random.Next(144_000) - 72_000, random.Next(80_000) - 40_000)));
                return arrived;
            }).ToList();

            var recorder = new ReplayRecorder(TestReplays.Match(), TestReplays.Rules);
            // The time of the processor for this thread alone. By the clock it took 14 s instead of a few on a machine that was busy with other tests.
            var before = WorkOfThisThread();
            foreach (var arrived in script) recorder.Step(arrived);
            var recorded = WorkOfThisThread() - before;
            var replay = recorder.ToReplay();
            var file = replay.ToBytes();
            var clock = Stopwatch.StartNew();
            Assert.Equal(ReplayOutcome.Match, ReplayVerifier.Verify(TestReplays.Read(file), TestReplays.Rules).Outcome);

            _output.WriteLine($"{replay.Commands.Count} commands, {file.Length} bytes, match and recording {recorded.TotalMilliseconds:0} ms, reading and verifying {clock.ElapsedMilliseconds} ms");
            Assert.InRange(file.Length, 1, 300_000);
            Assert.True(recorded > TimeSpan.Zero && recorded < TimeSpan.FromSeconds(10), $"Recording took {recorded}.");
        }

        /// <summary>
        /// How long this thread has had a processor. Elsewhere than on Linux, where the checks run, it is the clock on the wall.
        /// </summary>
        private static TimeSpan WorkOfThisThread()
        {
            if (!OperatingSystem.IsLinux()) return Stopwatch.GetElapsedTime(0);
            const int threadCpuTime = 3; // CLOCK_THREAD_CPUTIME_ID in linux/time.h
            Assert.Equal(0, clock_gettime(threadCpuTime, out var time));
            return TimeSpan.FromSeconds(time.Seconds) + TimeSpan.FromMicroseconds(time.Nanoseconds / 1_000);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Timespec
        {
            public nint Seconds;
            public nint Nanoseconds;
        }

        [DllImport("libc", SetLastError = true)]
        private static extern int clock_gettime(int clock, out Timespec time);
    }
}
