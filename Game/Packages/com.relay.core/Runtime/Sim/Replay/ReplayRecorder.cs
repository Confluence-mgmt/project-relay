using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// Records a match while it is played. Make one right after the simulation, then call <see cref="Step"/> here
    /// instead of on the simulation. <see cref="ToReplay"/> works at any moment, so an aborted match can be saved too.
    /// It costs one checksum a second, and memory only for the commands.
    /// </summary>
    public sealed class ReplayRecorder
    {
        private readonly Simulation _simulation;
        private readonly string _rulesVersion;
        private readonly HeroDef[] _heroDefs;
        private readonly int _maxTicks;
        private readonly int _maxCommands;
        private readonly List<ReplayCommand> _commands = new List<ReplayCommand>();
        private readonly List<ulong> _checksums = new List<ulong>();
        private int _tick;

        /// <param name="simulation">At its start. A replay can only describe a match from the beginning.</param>
        /// <param name="rulesVersion">Normally <see cref="RulesVersion.Current"/>.</param>
        /// <param name="maxTicks">Lower than the limit of the file only in tests.</param>
        /// <param name="maxCommands">Lower than the limit of the file only in tests.</param>
        public ReplayRecorder(Simulation simulation, string rulesVersion, int maxTicks = MatchReplay.MaxTicks, int maxCommands = MatchReplay.MaxCommands)
        {
            _simulation = simulation ?? throw new ArgumentNullException(nameof(simulation));
            MatchReplay.CheckRulesVersion(rulesVersion);
            if (maxTicks < 0 || maxTicks > MatchReplay.MaxTicks) throw new ArgumentOutOfRangeException(nameof(maxTicks));
            if (maxCommands < 0 || maxCommands > MatchReplay.MaxCommands) throw new ArgumentOutOfRangeException(nameof(maxCommands));
            _rulesVersion = rulesVersion;
            _maxTicks = maxTicks;
            _maxCommands = maxCommands;

            var world = simulation.World;
            _heroDefs = Array.ConvertAll(world.Heroes, h => h.Def);
            ulong start = ReplayVerifier.Checksum(world);
            if (start != ReplayVerifier.Checksum(new WorldState(world.Seed, _heroDefs)))
                throw new ArgumentException("The match has already started, or was changed by hand.", nameof(simulation));
            _checksums.Add(start);
        }

        /// <summary>
        /// True when the match went past a limit of <see cref="MatchReplay"/>. The match goes on, but the replay ends
        /// at the last tick that fitted. It is still a valid replay of the match up to there.
        /// </summary>
        public bool IsFull { get; private set; }

        /// <summary><see cref="Simulation.Step"/>, and remembers what it read.</summary>
        public TickData Step(IReadOnlyList<StampedCommand> arrived)
        {
            if (arrived == null) throw new ArgumentNullException(nameof(arrived));
            if (IsFull) return _simulation.Step(arrived);
            if (_simulation.World.Tick != _tick)
                throw new InvalidOperationException("The simulation was stepped without the recorder, so the replay would be wrong.");
            if (_tick >= _maxTicks || arrived.Count > _maxCommands - _commands.Count)
            {
                if (!IsCheckpoint) _checksums.Add(ReplayVerifier.Checksum(_simulation.World));
                IsFull = true;
                return _simulation.Step(arrived);
            }

            var tick = _simulation.Step(arrived);
            foreach (var accepted in tick.Commands) _commands.Add(new ReplayCommand(_tick, accepted));
            if (tick.Rejections.Count > 0) AddRefused(arrived, tick.Rejections);
            _tick++;
            if (IsCheckpoint) _checksums.Add(ReplayVerifier.Checksum(_simulation.World));
            return tick;
        }

        /// <summary>The match so far. Recording can go on after it.</summary>
        public MatchReplay ToReplay()
        {
            var checksums = new List<ulong>(_checksums);
            if (!IsFull && !IsCheckpoint) checksums.Add(ReplayVerifier.Checksum(_simulation.World));
            return new MatchReplay(_rulesVersion, _simulation.World.Seed, _heroDefs, _tick, _commands, checksums);
        }

        private bool IsCheckpoint => _tick % MatchReplay.TicksPerCheckpoint == 0;

        // A refusal names seat and sequence. The command itself is looked up in what arrived, in one pass,
        // because a flood brings many of both.
        private void AddRefused(IReadOnlyList<StampedCommand> arrived, List<CommandRejection> refusals)
        {
            var keys = new long[refusals.Count];
            var places = new int[refusals.Count];
            for (int i = 0; i < keys.Length; i++)
            {
                keys[i] = Key(refusals[i].Seat, refusals[i].Sequence);
                places[i] = i;
            }
            Array.Sort(keys, places);

            var found = new StampedCommand?[refusals.Count];
            // A broken client can put one number on different commands. Then all of them are kept, and playback picks
            // the same one again. Here that would need a second copy of the intake's tie rule.
            var others = new List<StampedCommand>();
            for (int i = 0; i < arrived.Count; i++)
            {
                int at = Array.BinarySearch(keys, Key(arrived[i].Command.Seat, arrived[i].Command.Sequence));
                if (at < 0) continue;
                int place = places[at];
                if (!found[place].HasValue) found[place] = arrived[i];
                else if (!found[place]!.Value.Equals(arrived[i])) others.Add(arrived[i]);
            }
            foreach (var command in found)
            {
                if (command.HasValue) _commands.Add(new ReplayCommand(_tick, command.Value));
            }
            foreach (var command in others) _commands.Add(new ReplayCommand(_tick, command));
        }

        private static long Key(int seat, int sequence) => ((long)seat << 32) | (uint)Math.Max(0, sequence);
    }
}
