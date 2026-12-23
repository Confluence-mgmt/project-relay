namespace Relay.Sim.Tests.Replay
{
    public class RecorderFaultTests
    {
        /// <summary>The real rules, with something extra at the end of the hits, when every other change of the tick is made.</summary>
        private sealed class CrashingCombat : ICombatStage
        {
            private readonly CombatStage _real = new CombatStage();
            private readonly Action<WorldState, TickData> _extra;
            public CrashingCombat(Action<WorldState, TickData> extra) => _extra = extra;
            public void UpdateAttacks(WorldState world, TickData tick) => _real.UpdateAttacks(world, tick);
            public void ReleaseAttacks(WorldState world, TickData tick) => _real.ReleaseAttacks(world, tick);

            public void ResolveHits(WorldState world, TickData tick)
            {
                _real.ResolveHits(world, tick);
                _extra(world, tick);
            }
        }

        private static Simulation Match(Action<WorldState, TickData> extra, WorldState? world = null) => new Simulation(
            world ?? TestReplays.Match().World, new CommandIntake(), new MovementStage(), new CrashingCombat(extra));

        private static Simulation CrashesOn(int tick, WorldState? world = null) => Match((w, _) =>
        {
            if (w.Tick != tick) return;
            w.Heroes[4].Hp--;
            throw new OverflowException("planted");
        }, world);

        /// <summary>Steps until the crash, and gives what arrived on the tick that crashed.</summary>
        private static IReadOnlyList<StampedCommand> RunToCrash(ReplayRecorder recorder, int ticks = 600)
        {
            foreach (var arrived in TestReplays.Script(ticks))
            {
                try { recorder.Step(arrived); }
                catch (OverflowException) { return arrived; }
            }
            throw new InvalidOperationException("It never crashed.");
        }

        private static void Verifies(MatchReplay replay)
        {
            var verdict = ReplayVerifier.Verify(TestReplays.Read(replay.ToBytes()), TestReplays.Rules);
            Assert.True(verdict.Outcome == ReplayOutcome.Match, verdict.Message);
        }

        [Theory]
        [InlineData(0)] // the very first tick
        [InlineData(1)]
        [InlineData(29)] // the tick that would have ended in a checksum
        [InlineData(30)] // the first tick after it
        [InlineData(31)]
        [InlineData(415)]
        public void Ends_at_the_last_whole_tick(int crashTick)
        {
            var simulation = CrashesOn(crashTick);
            var recorder = new ReplayRecorder(simulation, TestReplays.Rules);
            RunToCrash(recorder);
            var replay = recorder.ToReplay();

            Assert.Equal(crashTick, replay.FinalTick);
            Verifies(replay);
            // Exactly the file of a match that was saved before that tick, and not the half-changed world.
            Assert.Equal(TestReplays.Record(crashTick).ToBytes(), replay.ToBytes());
            Assert.NotEqual(ChecksumOf(simulation.World), replay.Checksums[^1]);
            Assert.Equal(replay.ToBytes(), recorder.ToReplay().ToBytes());
        }

        [Fact]
        public void Ends_before_the_hit_that_crashed()
        {
            // A real hit this time: it took HP, and then the rules broke on it.
            int? crashTick = null;
            var simulation = Match((w, tick) =>
            {
                if (w.Tick < 100 || w.Tick % 30 == 0 || !tick.Events.Any(e => e.Kind == SimEventKind.Damage)) return;
                crashTick = w.Tick;
                throw new OverflowException("planted");
            });
            var recorder = new ReplayRecorder(simulation, TestReplays.Rules);
            RunToCrash(recorder);
            var replay = recorder.ToReplay();

            Assert.Equal(crashTick, replay.FinalTick);
            Verifies(replay);
            var player = new ReplayPlayer(replay);
            while (!player.IsAtEnd) player.Step();
            Assert.True(player.World.Heroes.Sum(h => h.Hp) > simulation.World.Heroes.Sum(h => h.Hp));
        }

        [Fact]
        public void Failing_commands_are_available()
        {
            // Tick 0 to 415 of the script, plus on the last one an order, a repeat of it and one that is refused.
            var recorder = new ReplayRecorder(CrashesOn(415), TestReplays.Rules);
            foreach (var arrived in TestReplays.Script(415)) recorder.Step(arrived);
            Assert.Null(recorder.Fault);

            var order = new StampedCommand(415, new Command(1, 90_000, 0, Verb.Move, 0, 1_000, 2_000));
            var refused = new StampedCommand(414, new Command(2, 90_000, 0, (Verb)77, 0, 0, 0));
            var last = new List<StampedCommand> { order, order, refused };
            var thrown = Assert.Throws<OverflowException>(() => recorder.Step(last));
            last.Clear(); // the caller may use its list again

            var fault = recorder.Fault;
            Assert.NotNull(fault);
            Assert.Equal(415, fault!.Tick);
            Assert.Same(thrown, fault.Exception);
            Assert.Equal(new[] { order, order, refused }, fault.Commands);

            var replay = recorder.ToReplay();
            Assert.DoesNotContain(replay.Commands, c => c.ReadTick >= 415);
            Verifies(replay);

            // With both, a developer gets the crash again.
            var player = new ReplayPlayer(replay);
            while (!player.IsAtEnd) player.Step();
            var again = Assert.Throws<OverflowException>(() => CrashesOn(415, player.World).Step(fault.Commands));
            Assert.Equal("planted", again.Message);
        }

        [Fact]
        public void No_steps_after_a_fault()
        {
            var simulation = CrashesOn(45);
            var recorder = new ReplayRecorder(simulation, TestReplays.Rules);
            RunToCrash(recorder);
            var fault = recorder.Fault;
            var replay = recorder.ToReplay().ToBytes();
            var world = ChecksumOf(simulation.World);

            for (int i = 0; i < 2; i++)
            {
                var refusal = Assert.Throws<InvalidOperationException>(() => recorder.Step(TestReplays.Nothing));
                Assert.Contains("tick 45", refusal.Message);
                Assert.Same(fault!.Exception, refusal.InnerException);
            }
            Assert.Same(fault, recorder.Fault);
            Assert.Equal(world, ChecksumOf(simulation.World));
            Assert.Equal(replay, recorder.ToReplay().ToBytes());
        }

        [Fact]
        public void A_fault_after_the_recording_was_full_counts_too()
        {
            var recorder = new ReplayRecorder(CrashesOn(60), TestReplays.Rules, maxTicks: 45);
            var failed = RunToCrash(recorder);

            Assert.True(recorder.IsFull);
            Assert.Equal(60, recorder.Fault!.Tick);
            Assert.Equal(failed, recorder.Fault.Commands);
            Assert.Throws<InvalidOperationException>(() => recorder.Step(TestReplays.Nothing));
            Assert.Equal(45, recorder.ToReplay().FinalTick);
            Verifies(recorder.ToReplay());
        }

        [Fact]
        public void A_fault_on_the_tick_that_fills_the_recording_counts_too()
        {
            var recorder = new ReplayRecorder(CrashesOn(60), TestReplays.Rules, maxTicks: 60);
            var failed = RunToCrash(recorder);

            Assert.True(recorder.IsFull);
            Assert.Equal(60, recorder.Fault!.Tick);
            Assert.Equal(failed, recorder.Fault.Commands);
            Assert.Throws<InvalidOperationException>(() => recorder.Step(TestReplays.Nothing));
            Assert.Equal(60, recorder.ToReplay().FinalTick);
            Verifies(recorder.ToReplay());
            Assert.Equal(CrashPlayback.NotChecked, recorder.Fault.Playback);
        }

        /// <summary>
        /// A crash of the real rules, nothing planted: a cooldown so long that working out its end overflows.
        /// On ticks 0 and 1 it still fits.
        /// </summary>
        /// <param name="outside">Changes the match behind the back of the rules.</param>
        private static ReplayRecorder RealCrash(int crashTick, Action<WorldState>? outside = null)
        {
            var heroes = Enumerable.Repeat(new HeroDef(4_000, 5_500, 500, new BasicAttackDef(100, 2_000, 30, 6, 0),
                q: new AbilityDef(int.MaxValue - 1, 10, strikes: new StrikeDef(5, 1, 0, 100, 2_000, 60))), 6).ToArray();
            var recorder = new ReplayRecorder(Match((w, _) => outside?.Invoke(w), new WorldState(1, heroes)), TestReplays.Rules);
            for (int tick = 0; tick < crashTick; tick++) recorder.Step(TestReplays.Nothing);
            Assert.Throws<OverflowException>(() => recorder.Step(new[]
            {
                new StampedCommand(crashTick, new Command(0, 1, 0, Verb.CastQ, EntityIds.None, 1_000, 0)),
            }));
            return recorder;
        }

        [Theory]
        [InlineData(2)]
        [InlineData(30)] // on a checkpoint
        [InlineData(40)]
        public void A_crash_of_the_rules_plays_back_the_same(int crashTick)
        {
            var recorder = RealCrash(crashTick);
            Assert.Equal(CrashPlayback.NotChecked, recorder.Fault!.Playback); // costs a whole match, so only on request

            var replay = recorder.ToReplay();
            Assert.Equal(crashTick, replay.FinalTick);
            Verifies(replay);
            Assert.Equal(CrashPlayback.Same, recorder.Fault.Playback);
            Assert.Same(replay, recorder.ToReplay()); // worked out once
        }

        [Fact]
        public void A_change_after_the_last_checkpoint_shows_only_in_the_playback_of_the_crash()
        {
            // The limit of the file: its last checksum was worked out by playing it, so it cannot show what changed after tick 30.
            var recorder = RealCrash(40, w => { if (w.Tick == 32) w.Heroes[4].Hp--; });
            var replay = recorder.ToReplay();
            Assert.Equal(40, replay.FinalTick);
            Verifies(replay);

            Assert.Equal(CrashPlayback.Different, recorder.Fault!.Playback);
        }

        [Fact]
        public void A_crash_that_does_not_happen_again_is_reported_as_such()
        {
            var recorder = new ReplayRecorder(CrashesOn(40), TestReplays.Rules);
            RunToCrash(recorder);
            Verifies(recorder.ToReplay());
            Assert.Equal(CrashPlayback.NoCrash, recorder.Fault!.Playback);
        }

        [Fact]
        public void A_call_without_a_list_is_no_fault()
        {
            var recorder = new ReplayRecorder(TestReplays.Match(), TestReplays.Rules);
            Assert.Throws<ArgumentNullException>(() => recorder.Step(null!));
            Assert.Null(recorder.Fault);
            recorder.Step(TestReplays.Nothing);
        }

        [Fact]
        public void A_match_that_plays_back_differently_is_still_reported()
        {
            // Something outside the rules changed HP on tick 10. The crash on tick 40 must not cover that up.
            var recorder = new ReplayRecorder(Match((w, _) =>
            {
                if (w.Tick == 10) w.Heroes[4].Hp--;
                if (w.Tick == 40) throw new OverflowException("planted");
            }), TestReplays.Rules);
            RunToCrash(recorder);

            var verdict = ReplayVerifier.Verify(recorder.ToReplay(), TestReplays.Rules);
            Assert.Equal((ReplayOutcome.Different, 30), (verdict.Outcome, verdict.BadCheckpointTick));
        }

        private sealed class NobodyMoves : IMovementStage
        {
            public void ApplyOrders(WorldState world, TickData tick) { }
            public void Move(WorldState world, TickData tick) { }
        }

        [Fact]
        public void A_match_that_cannot_be_played_back_ends_at_a_checkpoint()
        {
            // The normal rules overflow with these heroes on the very first tick. The recorded match used other rules, and got to
            // tick 40. The command on tick 32 is there to see that it goes, because it comes after the last checkpoint.
            var heroes = Enumerable.Repeat(new HeroDef(1, int.MaxValue, int.MaxValue, new BasicAttackDef(1, 1, 1, 0, 0)), 6).ToArray();
            var recorder = new ReplayRecorder(new Simulation(new WorldState(1, heroes), new CommandIntake(), new NobodyMoves(),
                new CrashingCombat((w, _) => { if (w.Tick == 40) throw new OverflowException("planted"); })), TestReplays.Rules);
            for (int tick = 0; tick < 40; tick++)
            {
                recorder.Step(tick != 32 ? TestReplays.Nothing
                    : new[] { new StampedCommand(32, new Command(0, 1, 0, Verb.Move, 0, 72_000, 40_000)) });
            }
            Assert.Throws<OverflowException>(() => recorder.Step(TestReplays.Nothing));

            var replay = recorder.ToReplay();
            Assert.Equal(30, replay.FinalTick);
            Assert.Empty(replay.Commands);
            Assert.Equal(CrashPlayback.NotPlayable, recorder.Fault!.Playback);
        }

        private static ulong ChecksumOf(WorldState world)
        {
            var hasher = new StateHasher();
            world.WriteTo(hasher);
            return hasher.Checksum;
        }
    }
}
