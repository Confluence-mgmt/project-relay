using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// Plays a replay again, one tick per <see cref="Step"/>. Read <see cref="World"/> and the returned
    /// <see cref="TickData"/> to show the match. It does not check anything, <see cref="ReplayVerifier"/> does.
    /// </summary>
    public sealed class ReplayPlayer
    {
        private readonly Simulation _simulation;
        private int _next;

        /// <param name="replay">What to play.</param>
        /// <param name="map">
        /// The map with the name in the replay. With another one, or when this map has no room for these heroes, it throws
        /// <see cref="ArgumentException"/>. After a good <see cref="ReplayVerifier.Verify"/> with the same map it does not.
        /// </param>
        public ReplayPlayer(MatchReplay replay, NamedMap? map = null) : this(replay, OnMap(replay, map)) { }

        /// <summary>With another simulation, to compare two versions of the rules on the same match. Nobody checks its map.</summary>
        /// <param name="replay">What to play.</param>
        /// <param name="create">Gets the starting state and must use that object.</param>
        public ReplayPlayer(MatchReplay replay, Func<WorldState, Simulation> create)
        {
            Replay = replay ?? throw new ArgumentNullException(nameof(replay));
            if (create == null) throw new ArgumentNullException(nameof(create));
            _simulation = create(replay.NewWorld());
        }

        private static Func<WorldState, Simulation> OnMap(MatchReplay replay, NamedMap? map)
        {
            if (replay == null) throw new ArgumentNullException(nameof(replay));
            if (NamedMap.Problem(replay, map) is string problem) throw new ArgumentException(problem, nameof(map));
            return world => new Simulation(world, map?.Map);
        }

        public MatchReplay Replay { get; }

        /// <summary>The match now: before the first step the starting state. Clone it to keep a moment.</summary>
        public WorldState World => _simulation.World;

        public bool IsAtEnd => World.Tick >= Replay.FinalTick;

        /// <summary>
        /// Plays the next tick. Numbers from a made-up file can be so large that the rules overflow, and then this throws.
        /// Check a stranger's file with <see cref="ReplayVerifier.Verify"/> first.
        /// </summary>
        public TickData Step()
        {
            if (IsAtEnd) throw new InvalidOperationException("The replay is over.");
            var arrived = new List<StampedCommand>();
            for (; _next < Replay.Commands.Count && Replay.Commands[_next].ReadTick == World.Tick; _next++)
                arrived.Add(Replay.Commands[_next].Stamped);
            return _simulation.Step(arrived);
        }

        /// <summary>One tick more than the replay has, to repeat a crash.</summary>
        internal void StepPastEnd(IReadOnlyList<StampedCommand> arrived) => _simulation.Step(arrived);
    }
}
