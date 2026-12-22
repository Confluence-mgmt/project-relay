namespace Relay.Sim.Tests.Replay
{
    /// <summary>A replay file may come from a stranger. Whatever is in it, the answer is a status, never a crash.</summary>
    public class HostileReplayTests
    {
        private static ReplayReadStatus Read(byte[] file)
        {
            var status = MatchReplay.TryRead(file, out var replay, out var problem);
            Assert.Equal(status == ReplayReadStatus.Ok, replay != null);
            Assert.Equal(status == ReplayReadStatus.Ok, problem.Length == 0);
            return status;
        }

        /// <summary>Puts the right checksum at the end, as someone would who edits a file on purpose.</summary>
        private static void Seal(byte[] file)
        {
            var hasher = new StateHasher();
            foreach (var eight in file.SkipLast(8).Chunk(8)) hasher.Add(BitConverter.ToUInt64(eight.Concat(new byte[8]).ToArray()));
            BitConverter.GetBytes(hasher.Checksum).CopyTo(file, file.Length - 8);
        }

        [Fact]
        public void Cut_off_files_are_unreadable()
        {
            var file = TestReplays.Record(200).ToBytes();
            for (int length = 0; length < file.Length; length++)
                Assert.Equal(ReplayReadStatus.Unreadable, Read(file.AsSpan(0, length).ToArray()));
            Assert.Equal(ReplayReadStatus.Unreadable, Read(file.Append((byte)0).ToArray()));
        }

        [Fact]
        public void Damage_is_noticed()
        {
            var file = TestReplays.Record(200).ToBytes();
            for (int i = 0; i < file.Length; i++)
            {
                file[i] ^= 0x10;
                Assert.NotEqual(ReplayReadStatus.Ok, Read(file));
                file[i] ^= 0x10;
            }
        }

        [Fact]
        public void Nonsense_with_a_correct_checksum_never_throws()
        {
            var original = TestReplays.Record(200).ToBytes();
            var random = new RandomStream(11, "nonsense");
            int read = 0, refused = 0;
            for (int round = 0; round < 1_500; round++)
            {
                var file = (byte[])original.Clone();
                for (int i = 1 + random.Next(3); i > 0; i--) file[5 + random.Next(file.Length - 13)] = (byte)random.Next(256);
                Seal(file);
                if (MatchReplay.TryRead(file, out var replay, out _) != ReplayReadStatus.Ok)
                {
                    refused++;
                    continue;
                }
                read++;
                // Long matches only cost time. The limit on that has its own test.
                if (replay!.FinalTick > 1_000) continue;
                ReplayVerifier.Verify(replay, replay.RulesVersion);
                ReplayVerifier.FirstDifference(new ReplayPlayer(replay), new ReplayPlayer(replay));
            }
            Assert.True(read > 100 && refused > 100, $"{read} read, {refused} refused");
        }

        [Fact]
        public void A_claimed_length_reserves_nothing()
        {
            // No commands and a final tick of 0, then a million commands claimed with none in the file.
            var file = new MatchReplay("r", 1, TestReplays.Heroes(), 0, Array.Empty<ReplayCommand>(), new[] { 1UL }).ToBytes();
            var claims = file.AsSpan(0, file.Length - 9).ToArray().Concat(new byte[] { 0xc0, 0x84, 0x3d }).Concat(new byte[8]).ToArray();
            Seal(claims);

            Read(claims);
            long before = GC.GetAllocatedBytesForCurrentThread();
            Assert.Equal(ReplayReadStatus.Unreadable, MatchReplay.TryRead(claims, out _, out _));
            Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - before, 0, 20_000);
        }

        [Fact]
        public void Numbers_that_overflow_the_rules_are_a_difference()
        {
            var heroes = Enumerable.Repeat(new HeroDef(1, int.MaxValue, int.MaxValue, new BasicAttackDef(int.MaxValue, int.MaxValue, int.MaxValue, 0, 0)), 6).ToArray();
            var commands = new[] { new ReplayCommand(1, new StampedCommand(1, new Command(0, 1, 0, Verb.Move, 0, 72_000, 40_000))) };
            var checksum = new StateHasher();
            new WorldState(1, heroes).WriteTo(checksum);
            var replay = TestReplays.Read(new MatchReplay("r", 1, heroes, 20, commands, new[] { checksum.Checksum, 0UL }).ToBytes());

            var verdict = ReplayVerifier.Verify(replay, "r");
            Assert.Equal(ReplayOutcome.Different, verdict.Outcome);
            Assert.Null(ReplayVerifier.FirstDifference(new ReplayPlayer(replay), new ReplayPlayer(replay)));
        }

        [Fact]
        public void Contents_outside_the_limits_are_refused()
        {
            var heroes = TestReplays.Heroes();
            var none = Array.Empty<ReplayCommand>();
            var one = new[] { 1UL };
            MatchReplay New(string rules = "r", int finalTick = 0, ReplayCommand[]? commands = null, ulong[]? checksums = null, HeroDef[]? defs = null) =>
                new MatchReplay(rules, 1, defs ?? heroes, finalTick, commands ?? none, checksums ?? one);
            ReplayCommand At(int readTick, int acceptedTick, int seat = 0) =>
                new ReplayCommand(readTick, new StampedCommand(acceptedTick, new Command(seat, 1, 0, Verb.Stop, 0, 0, 0)));

            New();
            Assert.Throws<ArgumentException>(() => New(rules: ""));
            Assert.Throws<ArgumentException>(() => New(rules: new string('r', 65)));
            Assert.Throws<ArgumentException>(() => New(rules: "\u001b[31m"));
            Assert.Throws<ArgumentException>(() => New(finalTick: -1));
            Assert.Throws<ArgumentException>(() => New(finalTick: MatchReplay.MaxTicks + 1));
            Assert.Throws<ArgumentException>(() => New(checksums: new ulong[2]));
            Assert.Throws<ArgumentException>(() => New(defs: heroes.Take(5).ToArray()));
            var two = new ulong[2];
            New(finalTick: 9, commands: new[] { At(8, 8) }, checksums: two);
            Assert.Throws<ArgumentException>(() => New(finalTick: 9, commands: new[] { At(9, 9) }, checksums: two));
            Assert.Throws<ArgumentException>(() => New(finalTick: 9, commands: new[] { At(8, 9) }, checksums: two));
            Assert.Throws<ArgumentException>(() => New(finalTick: 9, commands: new[] { At(8, 8), At(7, 7) }, checksums: two));
            Assert.Throws<ArgumentException>(() => New(finalTick: 9, commands: new[] { At(8, 8, seat: 6) }, checksums: two));
        }
    }
}
