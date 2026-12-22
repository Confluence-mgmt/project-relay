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

        public ReplayPlayer(MatchReplay replay) : this(replay, world => new Simulation(world)) { }

        /// <summary>With another simulation, to compare two versions of the rules on the same match.</summary>
        /// <param name="replay">What to play.</param>
        /// <param name="create">Gets the starting state and must use that object.</param>
        public ReplayPlayer(MatchReplay replay, Func<WorldState, Simulation> create)
        {
            Replay = replay ?? throw new ArgumentNullException(nameof(replay));
            if (create == null) throw new ArgumentNullException(nameof(create));
            _simulation = create(replay.NewWorld());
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
    }
}
