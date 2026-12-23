using Relay.Sim.Tests.Loop;

namespace Relay.Sim.Tests.Replay
{
    internal static class TestReplays
    {
        public const string Rules = "test-rules-1";
        public static readonly IReadOnlyList<StampedCommand> Nothing = Array.Empty<StampedCommand>();
        private static readonly int[] AllSeats = { 0, 1, 2, 3, 4, 5 };

        /// <summary>Every number is different, so a mixed-up field cannot hide.</summary>
        public static HeroDef[] Heroes() => Enumerable.Range(0, 6).Select(i =>
            new HeroDef(4_000 + i, 5_500 + 10 * i, 500 + i, new BasicAttackDef(100 + i, 2_000 + 100 * i, 30 + i, 6 + i % 3, i))).ToArray();

        public static Simulation Match(ulong seed = 7) => new Simulation(seed, Heroes());

        public static List<IReadOnlyList<StampedCommand>> Script(int ticks, ulong seed = 7) => CommandScript.Random(seed, ticks, AllSeats);

        public static MatchReplay Record(int ticks, ulong seed = 7)
        {
            var recorder = new ReplayRecorder(Match(seed), Rules);
            foreach (var arrived in Script(ticks, seed)) recorder.Step(arrived);
            return recorder.ToReplay();
        }

        /// <summary>The same file with something else in it, as if someone had edited it.</summary>
        public static MatchReplay With(this MatchReplay r, string? rules = null, IReadOnlyList<HeroDef>? heroes = null,
            IReadOnlyList<ReplayCommand>? commands = null, IReadOnlyList<ulong>? checksums = null) =>
            new MatchReplay(rules ?? r.RulesVersion, r.Seed, heroes ?? r.HeroDefs, r.FinalTick, commands ?? r.Commands, checksums ?? r.Checksums, r.MapName);

        /// <summary>The first move obeyed at or after a tick, sent one millimetre to the side.</summary>
        public static MatchReplay WithOneMoveChanged(this MatchReplay replay, int fromTick, out int changedTick)
        {
            var player = new ReplayPlayer(replay);
            while (!player.IsAtEnd)
            {
                var tick = player.Step();
                if (player.World.Tick - 1 < fromTick) continue;
                foreach (var accepted in tick.Commands)
                {
                    var c = accepted.Command;
                    // Not one that a later command of the same tick replaced: changing that would change nothing.
                    if (c.Verb != Verb.Move || player.World.Heroes[c.Seat].MoveGoal != new Vec2(c.AimXMm, c.AimYMm)) continue;
                    changedTick = player.World.Tick - 1;
                    var commands = replay.Commands.ToList();
                    int at = commands.FindIndex(r => r.Stamped.Command.Seat == c.Seat && r.Stamped.Command.Sequence == c.Sequence);
                    commands[at] = new ReplayCommand(commands[at].ReadTick, new StampedCommand(accepted.AcceptedTick,
                        new Command(c.Seat, c.Sequence, c.ClientTick, c.Verb, c.TargetId, c.AimXMm + 1, c.AimYMm)));
                    return replay.With(commands: commands);
                }
            }
            throw new InvalidOperationException("The script has no such move.");
        }

        public static MatchReplay Read(byte[] file)
        {
            Assert.True(MatchReplay.TryRead(file, out var replay, out var problem) == ReplayReadStatus.Ok, problem);
            return replay!;
        }
    }
}
