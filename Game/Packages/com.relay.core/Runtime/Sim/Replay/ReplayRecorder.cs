using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>What came of playing a crashed match again on the normal rules, the tick that crashed included.</summary>
    public enum CrashPlayback
    {
        /// <summary><see cref="ReplayRecorder.ToReplay"/> was not called yet, or the recording was full before the crash.</summary>
        NotChecked = 0,

        /// <summary>
        /// The same kind of exception, and the same half-changed world. The replay is the match as it was, up to the crash.
        /// </summary>
        Same = 1,

        /// <summary>
        /// It crashed again, but with another exception or world. The live match went apart from the replay, perhaps after
        /// its last checkpoint, where <see cref="ReplayVerifier.Verify"/> cannot see it, or the tick broke at another point.
        /// </summary>
        Different = 2,

        /// <summary>The tick worked the second time. The cause is outside the replay, and there is nothing to compare.</summary>
        NoCrash = 3,

        /// <summary>Playing already stopped on an earlier tick, so the match did not follow these rules.</summary>
        NotPlayable = 4,
    }

    /// <summary>The tick on which the rules crashed, see <see cref="ReplayRecorder.Fault"/>.</summary>
    public sealed class RecorderFault
    {
        internal RecorderFault(int tick, IReadOnlyList<StampedCommand> commands, Exception exception)
        {
            Tick = tick;
            Commands = commands;
            Exception = exception;
        }

        /// <summary>The tick that was being worked out. It is not in the replay.</summary>
        public int Tick { get; }

        /// <summary>
        /// Everything that arrived for that tick, in the order it was given, repeats included. To get the crash again,
        /// play the replay to its end and give these to the next step.
        /// </summary>
        public IReadOnlyList<StampedCommand> Commands { get; }

        /// <summary>What the rules threw.</summary>
        public Exception Exception { get; }

        /// <summary>
        /// Whether the crash happens again from the replay. Set by the first <see cref="ReplayRecorder.ToReplay"/> after the
        /// crash. It is not saved in the file, so log it.
        /// </summary>
        public CrashPlayback Playback { get; internal set; }
    }

    /// <summary>
    /// Records a match while it is played. Make one right after the simulation, then call <see cref="Step"/> here
    /// instead of on the simulation. <see cref="ToReplay"/> works at any moment, so an aborted match can be saved too,
    /// and one that crashed (see <see cref="Fault"/>).
    /// It costs one checksum a second, and memory only for the commands.
    /// </summary>
    public sealed class ReplayRecorder
    {
        private readonly Simulation _simulation;
        private readonly string _rulesVersion;
        private readonly NamedMap? _map;
        private readonly HeroDef[] _heroDefs;
        private readonly int _maxTicks;
        private readonly int _maxCommands;
        private readonly List<ReplayCommand> _commands = new List<ReplayCommand>();
        private readonly List<ulong> _checksums = new List<ulong>();
        private int _tick;
        private string? _mapName;
        private MatchReplay? _untilFault;

        /// <param name="simulation">At its start. A replay can only describe a match from the beginning.</param>
        /// <param name="rulesVersion">Normally <see cref="RulesVersion.Current"/>.</param>
        /// <param name="maxTicks">Lower than the limit of the file only in tests.</param>
        /// <param name="maxCommands">Lower than the limit of the file only in tests.</param>
        /// <param name="map">The one the simulation has. If it has one that is not given here, the replay cannot be verified.</param>
        public ReplayRecorder(Simulation simulation, string rulesVersion, int maxTicks = MatchReplay.MaxTicks, int maxCommands = MatchReplay.MaxCommands, NamedMap? map = null)
        {
            _simulation = simulation ?? throw new ArgumentNullException(nameof(simulation));
            MatchReplay.CheckRulesVersion(rulesVersion);
            if (maxTicks < 0 || maxTicks > MatchReplay.MaxTicks) throw new ArgumentOutOfRangeException(nameof(maxTicks));
            if (maxCommands < 0 || maxCommands > MatchReplay.MaxCommands) throw new ArgumentOutOfRangeException(nameof(maxCommands));
            _rulesVersion = rulesVersion;
            _map = map;
            _mapName = map?.Name;
            _maxTicks = maxTicks;
            _maxCommands = maxCommands;

            var world = simulation.World;
            _heroDefs = Array.ConvertAll(world.Heroes, h => h.Def);
            ulong start = ReplayVerifier.Checksum(world);
            // Whoever plays the replay gets structures and camps from the map, so without the right one it would be another match.
            var expected = new WorldState(world.Seed, _heroDefs);
            if (map?.Map.Field is MatchField field) expected.Place(field);
            if (start != ReplayVerifier.Checksum(expected))
                throw new ArgumentException("The match has already started, was changed by hand, or has structures and camps that this map does not have.", nameof(simulation));
            _checksums.Add(start);
        }

        /// <summary>
        /// True when the match went past a limit of <see cref="MatchReplay"/>. The match goes on, but the replay ends
        /// at the last tick that fitted. It is still a valid replay of the match up to there.
        /// </summary>
        public bool IsFull { get; private set; }

        /// <summary>
        /// Set when the rules crashed in the middle of a tick, otherwise null. The world is half-changed then, so no step is
        /// possible any more. The replay ends before that tick.
        /// </summary>
        public RecorderFault? Fault { get; private set; }

        /// <summary><see cref="Simulation.Step"/>, and remembers what it read.</summary>
        public TickData Step(IReadOnlyList<StampedCommand> arrived)
        {
            if (arrived == null) throw new ArgumentNullException(nameof(arrived));
            if (Fault != null)
                throw new InvalidOperationException($"The rules crashed on tick {Fault.Tick}. This match cannot go on.", Fault.Exception);
            if (IsFull) return Play(arrived);
            if (_simulation.World.Tick != _tick)
                throw new InvalidOperationException("The simulation was stepped without the recorder, so the replay would be wrong.");
            if (_tick >= _maxTicks || arrived.Count > _maxCommands - _commands.Count)
            {
                if (!IsCheckpoint) _checksums.Add(ReplayVerifier.Checksum(_simulation.World));
                IsFull = true;
                return Play(arrived);
            }

            var tick = Play(arrived);
            bool isOnMap = !((tick.Terrain is RampartTerrain ramparts ? ramparts.Ground : tick.Terrain) is OpenTerrain);
            if (_map != null && !isOnMap) throw new InvalidOperationException($"The simulation was made without the map {_map.Name}, so the replay would be wrong.");
            if (_map == null && isOnMap) _mapName = NamedMap.Unnamed;
            foreach (var accepted in tick.Commands) _commands.Add(new ReplayCommand(_tick, accepted));
            foreach (var accepted in tick.SmithCommands) _commands.Add(new ReplayCommand(_tick, accepted));
            if (tick.SettingCommands != null)
                foreach (var accepted in tick.SettingCommands) _commands.Add(new ReplayCommand(_tick, accepted));
            foreach (var accepted in tick.ShopCommands) _commands.Add(new ReplayCommand(_tick, accepted));
            if (tick.Rejections.Count > 0) AddRefused(arrived, tick.Rejections);
            _tick++;
            if (IsCheckpoint) _checksums.Add(ReplayVerifier.Checksum(_simulation.World));
            return tick;
        }

        /// <summary>
        /// The match so far. Recording can go on after it, unless there is a <see cref="Fault"/>. Then this is the match up to
        /// the last whole tick, and the first call takes longer, because it plays the match again.
        /// <para>
        /// After a crash the last checksum is worked out from that second playing, not from the match itself, unless the crash
        /// was on a checkpoint (a multiple of 30) or the recording was full. So a verdict of Match says nothing about the live
        /// match after the last multiple of 30. <see cref="RecorderFault.Playback"/> does.
        /// </para>
        /// </summary>
        public MatchReplay ToReplay()
        {
            if (Fault != null && !IsFull) return _untilFault ??= UntilFault(Fault);
            var checksums = new List<ulong>(_checksums);
            if (!IsFull && !IsCheckpoint) checksums.Add(ReplayVerifier.Checksum(_simulation.World));
            return Replay(_tick, _commands, checksums);
        }

        private TickData Play(IReadOnlyList<StampedCommand> arrived)
        {
            try
            {
                return _simulation.Step(arrived);
            }
            catch (Exception e)
            {
                Fault = new RecorderFault(_simulation.World.Tick, new List<StampedCommand>(arrived).AsReadOnly(), e);
                throw;
            }
        }

        // The state after the last whole tick is gone, and keeping a copy or checksum of every tick would make each tick
        // at least half as slow again (measured). So between checkpoints its checksum comes from playing the match again.
        // That checksum proves nothing about the live match: what went another way after the last checkpoint shows only
        // when the crash is played too.
        private MatchReplay UntilFault(RecorderFault fault)
        {
            var checksums = new List<ulong>(_checksums);
            if (!IsCheckpoint) checksums.Add(0); // not known yet, and the player does not look at it
            ReplayPlayer player;
            try
            {
                player = new ReplayPlayer(Replay(_tick, _commands, checksums), _map);
                while (!player.IsAtEnd) player.Step();
            }
            catch (Exception)
            {
                // It cannot be played that far, so the match did not follow these rules. What is certain ends at the last checkpoint.
                fault.Playback = CrashPlayback.NotPlayable;
                int end = _tick - _tick % MatchReplay.TicksPerCheckpoint;
                return Replay(end, _commands.FindAll(c => c.ReadTick < end), _checksums);
            }
            if (!IsCheckpoint) checksums[checksums.Count - 1] = ReplayVerifier.Checksum(player.World);
            fault.Playback = PlayCrash(player, fault);
            return Replay(_tick, _commands, checksums);
        }

        private CrashPlayback PlayCrash(ReplayPlayer player, RecorderFault fault)
        {
            try
            {
                player.StepPastEnd(fault.Commands);
                return CrashPlayback.NoCrash;
            }
            catch (Exception e)
            {
                bool same = e.GetType() == fault.Exception.GetType()
                    && ReplayVerifier.Checksum(player.World) == ReplayVerifier.Checksum(_simulation.World);
                return same ? CrashPlayback.Same : CrashPlayback.Different;
            }
        }

        private MatchReplay Replay(int finalTick, List<ReplayCommand> commands, List<ulong> checksums) =>
            new MatchReplay(_rulesVersion, _simulation.World.Seed, _heroDefs, finalTick, commands, checksums, _mapName);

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
