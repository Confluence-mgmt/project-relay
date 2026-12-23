using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    public enum ReplayReadStatus
    {
        Ok = 0,

        /// <summary>A replay, but in a file version this build does not know. Report it as incompatible.</summary>
        UnknownVersion = 1,

        /// <summary>Not a replay, cut off, damaged, or with contents that no match can have.</summary>
        Unreadable = 2,
    }

    /// <summary>
    /// Everything needed to play a match again (SPEC section 23): rules version, the name of the map, seed, heroes, every command that was read,
    /// and checksums to prove that the second time went the same. Never changes after it was made.
    /// What happened in the match, refusals and events included, is not stored: <see cref="ReplayPlayer"/> works it out again.
    /// </summary>
    public sealed class MatchReplay
    {
        public const int TicksPerCheckpoint = 30;

        // Limits, so a file from a stranger cannot ask for endless work. An ordinary match uses a few percent of them.
        /// <summary>Four hours.</summary>
        public const int MaxTicks = 4 * 60 * 60 * Simulation.TicksPerSecond;
        public const int MaxCommands = 1_000_000;
        public const int MaxRulesVersionLength = 64;

        /// <summary>No replay within the other limits is larger.</summary>
        public const int MaxFileBytes = 64 * 1024 * 1024;

        private readonly HeroDef[] _heroDefs;
        private readonly ReplayCommand[] _commands;
        private readonly ulong[] _checksums;

        /// <summary>Copies the lists. Throws <see cref="ArgumentException"/> for contents that no match can have.</summary>
        public MatchReplay(string rulesVersion, ulong seed, IReadOnlyList<HeroDef> heroDefs, int finalTick,
            IReadOnlyList<ReplayCommand> commands, IReadOnlyList<ulong> checksums, string? mapName = null)
        {
            if (heroDefs == null) throw new ArgumentNullException(nameof(heroDefs));
            if (commands == null) throw new ArgumentNullException(nameof(commands));
            if (checksums == null) throw new ArgumentNullException(nameof(checksums));
            CheckRulesVersion(rulesVersion);
            if (mapName != null) NamedMap.CheckName(mapName);
            if (heroDefs.Count != WorldState.SeatCount) throw new ArgumentException($"A match needs {WorldState.SeatCount} heroes.", nameof(heroDefs));
            if (finalTick < 0 || finalTick > MaxTicks) throw new ArgumentException($"The final tick must be from 0 to {MaxTicks}.", nameof(finalTick));
            if (checksums.Count != CheckpointCount(finalTick)) throw new ArgumentException($"{finalTick} ticks have {CheckpointCount(finalTick)} checkpoints.", nameof(checksums));
            if (commands.Count > MaxCommands) throw new ArgumentException($"More than {MaxCommands} commands.", nameof(commands));

            _heroDefs = Copy(heroDefs);
            _commands = Copy(commands);
            _checksums = Copy(checksums);
            foreach (var def in _heroDefs)
            {
                if (def == null) throw new ArgumentException("A hero is missing.", nameof(heroDefs));
            }
            int tick = 0;
            foreach (var command in _commands)
            {
                if (command.ReadTick < tick || command.ReadTick >= finalTick)
                    throw new ArgumentException("Commands must be in the order of the ticks they were read on, before the final tick.", nameof(commands));
                if (command.Stamped.AcceptedTick > command.ReadTick)
                    throw new ArgumentException("A command was read before it was accepted.", nameof(commands));
                int seat = command.Stamped.Command.Seat;
                if (seat < 0 || seat >= WorldState.SeatCount) throw new ArgumentException($"There is no seat {seat}.", nameof(commands));
                tick = command.ReadTick;
            }
            RulesVersion = rulesVersion;
            MapName = mapName;
            Seed = seed;
            FinalTick = finalTick;
        }

        /// <summary>The rules it was played by, see <see cref="Sim.RulesVersion"/>. Printable ASCII only.</summary>
        public string RulesVersion { get; }

        /// <summary>See <see cref="NamedMap"/>. Null for a match on open ground, without walls and brush.</summary>
        public string? MapName { get; }

        public ulong Seed { get; }

        /// <summary>One hero per seat. With the seed, this is the whole starting state. The map never changes, so it is not part of the state.</summary>
        public IReadOnlyList<HeroDef> HeroDefs => _heroDefs;

        /// <summary><see cref="WorldState.Tick"/> at the end, which is also the number of ticks played.</summary>
        public int FinalTick { get; }

        /// <summary>
        /// Every command that got an answer, obeyed or refused, in the order of the ticks they were read on.
        /// Within a tick the obeyed ones come first. Silent repeats are not in it, they change nothing.
        /// </summary>
        public IReadOnlyList<ReplayCommand> Commands => _commands;

        /// <summary>The checksum of the world at each <see cref="CheckpointTick"/>. The first is the starting state.</summary>
        public IReadOnlyList<ulong> Checksums => _checksums;

        /// <summary>The <see cref="WorldState.Tick"/> of a checkpoint: 0, 30, 60 and so on, and always the final tick.</summary>
        public int CheckpointTick(int index)
        {
            if (index < 0 || index >= _checksums.Length) throw new ArgumentOutOfRangeException(nameof(index));
            return Math.Min(index * TicksPerCheckpoint, FinalTick);
        }

        /// <summary>The match at its start.</summary>
        public WorldState NewWorld() => new WorldState(Seed, _heroDefs);

        /// <summary>The whole file. Saving it is up to the caller.</summary>
        public byte[] ToBytes() => ReplayFile.Write(this);

        /// <summary>Reads a file that may come from anyone. It never throws for what is in it.</summary>
        /// <param name="file">The whole file.</param>
        /// <param name="replay">Null unless the result is <see cref="ReplayReadStatus.Ok"/>.</param>
        /// <param name="problem">One sentence for a person, empty when there is no problem.</param>
        public static ReplayReadStatus TryRead(byte[] file, out MatchReplay? replay, out string problem) =>
            ReplayFile.TryRead(file, out replay, out problem);

        internal static int CheckpointCount(int finalTick) =>
            1 + finalTick / TicksPerCheckpoint + (finalTick % TicksPerCheckpoint == 0 ? 0 : 1);

        internal static void CheckRulesVersion(string rulesVersion) => CheckText(rulesVersion, MaxRulesVersionLength, nameof(rulesVersion));

        // It gets printed, so a file must not be able to put control characters in it.
        internal static void CheckText(string text, int maxLength, string what)
        {
            if (text == null) throw new ArgumentNullException(what);
            bool good = text.Length >= 1 && text.Length <= maxLength;
            foreach (char c in text) good &= c >= ' ' && c <= '~';
            if (!good) throw new ArgumentException($"It must be 1 to {maxLength} printable ASCII characters.", what);
        }

        private static T[] Copy<T>(IReadOnlyList<T> list)
        {
            var copy = new T[list.Count];
            for (int i = 0; i < copy.Length; i++) copy[i] = list[i];
            return copy;
        }
    }
}
