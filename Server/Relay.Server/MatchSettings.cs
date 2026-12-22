using System.Collections.Generic;
using System.Linq;
using Relay.Sim;

namespace Relay.Server
{
    /// <summary>What a match is started with. It is checked by <see cref="MatchHost"/>.</summary>
    public sealed class MatchSettings
    {
        public ulong MatchId { get; init; } = 1;

        public ulong Seed { get; init; } = 1;

        /// <summary>The first tick is played when this many seats are taken. Others may still join later.</summary>
        public int StartPlayers { get; init; } = 2;

        /// <summary>The match ends in a draw after this many ticks. Never more than a replay can hold.</summary>
        public int TickLimit { get; init; } = MatchReplay.MaxTicks;

        /// <summary>The match is void after this many ticks without any player. They can rejoin until then.</summary>
        public int AbandonTicks { get; init; } = 30 * Simulation.TicksPerSecond;

        /// <summary>One per seat.</summary>
        public IReadOnlyList<HeroDef> Heroes { get; init; } = Enumerable.Repeat(HeroDef.Jinwoo, WorldState.SeatCount).ToArray();
    }
}
