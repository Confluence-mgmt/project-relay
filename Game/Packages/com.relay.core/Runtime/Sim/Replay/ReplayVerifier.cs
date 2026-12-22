using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    public enum ReplayOutcome
    {
        Match = 0,
        Different = 1,

        /// <summary>Recorded with other rules, or on a map that is not here. That says nothing good or bad about the match.</summary>
        Incompatible = 2,
    }

    /// <summary>What <see cref="ReplayVerifier.Verify"/> found.</summary>
    public sealed class ReplayVerdict
    {
        internal ReplayVerdict(ReplayOutcome outcome, string message, int? badCheckpointTick = null, int? lastGoodTick = null)
        {
            Outcome = outcome;
            Message = message;
            BadCheckpointTick = badCheckpointTick;
            LastGoodTick = lastGoodTick;
        }

        public ReplayOutcome Outcome { get; }

        /// <summary>For a person.</summary>
        public string Message { get; }

        /// <summary>The first checkpoint that does not fit. Only set for <see cref="ReplayOutcome.Different"/>.</summary>
        public int? BadCheckpointTick { get; }

        /// <summary>The checkpoint before it. Null when already the starting state does not fit.</summary>
        public int? LastGoodTick { get; }
    }

    /// <summary>The first moment two matches went apart.</summary>
    public sealed class StateDifference
    {
        /// <summary>Value of <see cref="Tick"/> when the starting states already differ.</summary>
        public const int AtStart = -1;

        internal StateDifference(int tick, IReadOnlyList<FieldDifference> fields)
        {
            Tick = tick;
            Fields = fields;
        }

        /// <summary>The tick that was being worked out: before it the two states were the same, after it they were not.</summary>
        public int Tick { get; }

        /// <summary>Everything that differs after that tick.</summary>
        public IReadOnlyList<FieldDifference> Fields { get; }
    }

    /// <summary>
    /// Proves that a replay plays back the same, or finds where it does not.
    /// <para>
    /// One file alone: it holds a checksum every 30 ticks, and a checksum only says "same" or "not the same". So one file
    /// gives the first bad checkpoint, and with it the 30 ticks in which the match went apart. It cannot give the exact tick or
    /// the field, because the file does not say what the right values were. A difference that is gone again before the next
    /// checkpoint is not seen at all, and changed the match in no way that lasted.
    /// </para>
    /// <para>
    /// With something to compare against, both can be played side by side, and <see cref="FirstDifference"/> gives the exact
    /// tick and every field. That is another replay (two recordings of what should be one match), or the same
    /// replay on another simulation (the rules before and after a change).
    /// </para>
    /// <para>
    /// Not possible here: the same file and rules that go apart only on another computer. Both sides played on one computer
    /// agree. Then record on both computers, and look at which file fails to verify where.
    /// </para>
    /// </summary>
    public static class ReplayVerifier
    {
        /// <summary>Plays the replay and compares every checkpoint. It never throws for what is in the replay.</summary>
        /// <param name="replay">From anyone.</param>
        /// <param name="rulesVersion">The rules of this build, normally <see cref="RulesVersion.Current"/>.</param>
        /// <param name="map">The map with the name in the replay, null when there is none of that name or the replay names none.</param>
        public static ReplayVerdict Verify(MatchReplay replay, string rulesVersion, NamedMap? map = null)
        {
            if (replay == null) throw new ArgumentNullException(nameof(replay));
            if (rulesVersion == null) throw new ArgumentNullException(nameof(rulesVersion));
            if (replay.RulesVersion != rulesVersion)
            {
                return new ReplayVerdict(ReplayOutcome.Incompatible,
                    $"Incompatible: recorded with rules {replay.RulesVersion}, this build has {rulesVersion}. Use the build that recorded it.");
            }

            if (NamedMap.Problem(replay, map) is string otherMap) return new ReplayVerdict(ReplayOutcome.Incompatible, $"Incompatible: {otherMap}");

            ReplayPlayer player;
            try
            {
                player = new ReplayPlayer(replay, map);
            }
            catch (ArgumentException e)
            {
                // No such match can have been played on the map as it is here.
                return new ReplayVerdict(ReplayOutcome.Incompatible, $"Incompatible: these heroes cannot start on the map {replay.MapName}. {e.Message}");
            }
            int? good = null;
            for (int i = 0; i < replay.Checksums.Count; i++)
            {
                int checkpoint = replay.CheckpointTick(i);
                string? stopped = null;
                while (stopped == null && player.World.Tick < checkpoint) stopped = TryStep(player);
                if (stopped != null)
                    return new ReplayVerdict(ReplayOutcome.Different, $"Different: playing stops on tick {player.World.Tick}, the recording went on. {stopped}", checkpoint, good);
                if (Checksum(player.World) != replay.Checksums[i])
                {
                    return new ReplayVerdict(ReplayOutcome.Different, good.HasValue
                        ? $"Different: the first bad checkpoint is tick {checkpoint}. Tick {good} was still good, so it went wrong on one of the ticks {good} to {checkpoint - 1}."
                        : "Different: the starting state is not the recorded one.", checkpoint, good);
                }
                good = checkpoint;
            }
            return new ReplayVerdict(ReplayOutcome.Match, $"Match: all {replay.Checksums.Count} checkpoints up to tick {replay.FinalTick} are the same.");
        }

        /// <summary>
        /// Plays both to the first tick after which they differ. Null when they are the same to the end.
        /// It compares the matches, not the files: checksums and rules versions in them are not looked at.
        /// </summary>
        /// <param name="expected">A new player.</param>
        /// <param name="actual">Another new player.</param>
        public static StateDifference? FirstDifference(ReplayPlayer expected, ReplayPlayer actual)
        {
            if (expected == null) throw new ArgumentNullException(nameof(expected));
            if (actual == null) throw new ArgumentNullException(nameof(actual));
            if (expected.World.Tick != 0 || actual.World.Tick != 0) throw new ArgumentException("Both players must be at the start.");

            int tick = StateDifference.AtStart;
            while (Checksum(expected.World) == Checksum(actual.World))
            {
                tick++;
                if (expected.IsAtEnd || actual.IsAtEnd)
                {
                    if (expected.IsAtEnd && actual.IsAtEnd) return null;
                    return One(tick, "FinalTick", $"{expected.Replay.FinalTick}", $"{actual.Replay.FinalTick}");
                }
                string? expectedStop = TryStep(expected), actualStop = TryStep(actual);
                if (expectedStop == null && actualStop == null) continue;
                return expectedStop == actualStop ? null : One(tick, "Playing", expectedStop ?? "goes on", actualStop ?? "goes on");
            }
            return new StateDifference(tick, StateDiff.Fields(expected.World, actual.World));
        }

        internal static ulong Checksum(WorldState world)
        {
            var hasher = new StateHasher();
            world.WriteTo(hasher);
            return hasher.Checksum;
        }

        private static StateDifference One(int tick, string path, string expected, string actual) =>
            new StateDifference(tick, new[] { new FieldDifference(path, expected, actual) });

        // Null when it went well. Every kind of exception counts: a made-up file can break any calculation,
        // and a rule that breaks on a good file is a difference worth reporting.
        private static string? TryStep(ReplayPlayer player)
        {
            try
            {
                player.Step();
                return null;
            }
            catch (Exception e)
            {
                return $"{e.GetType().Name}: {e.Message}";
            }
        }
    }
}
