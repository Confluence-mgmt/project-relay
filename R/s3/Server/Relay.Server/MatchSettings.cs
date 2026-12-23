using System.Collections.Generic;
using System.Linq;
using Relay.Content;
using Relay.Sim;

namespace Relay.Server
{
    /// <summary>What a match is started with. It is checked by <see cref="MatchHost"/>.</summary>
    public sealed class MatchSettings
    {
        private readonly IReadOnlyList<HeroDef>? _heroes;
        private readonly NamedMap? _map;
        private readonly bool _isMapChosen;

        public ulong MatchId { get; init; } = 1;

        public ulong Seed { get; init; } = 1;

        /// <summary>The first tick is played when this many seats are taken. Others may still join later.</summary>
        public int StartPlayers { get; init; } = 2;

        /// <summary>The match ends in a draw after this many ticks. Never more than a replay can hold.</summary>
        public int TickLimit { get; init; } = MatchReplay.MaxTicks;

        /// <summary>The match is void after this many ticks without any player. They can rejoin until then.</summary>
        public int AbandonTicks { get; init; } = 30 * Simulation.TicksPerSecond;

        /// <summary>
        /// Crossroads unless it is set, which is a duel of heroes and nothing else. <see cref="MatchMaps.FullCrossroads"/> is the whole
        /// match, with minions, gates, camps, gold and an end. Null is open ground without walls and brush, for tests. All matches share one map, and
        /// the first settings that are asked for it wait until it is made.
        /// </summary>
        public NamedMap? Map
        {
            get => _isMapChosen ? _map : MatchMaps.Crossroads;
            init => (_map, _isMapChosen) = (value, true);
        }

        /// <summary>For tests and practice: Dragon Kick from the start, instead of from 01:30.</summary>
        public bool PracticeKit { get; init; }

        /// <summary>
        /// Bots of this strength play the seats that nobody holds. Null for none. Only on a map with roads and an end, so
        /// <see cref="MatchMaps.FullCrossroads"/>.
        /// </summary>
        public BotSkill? Bots { get; init; }

        /// <summary>
        /// One per seat. Unless it is set six times Jinwoo, or with bots <see cref="HeroPicks.Usual"/>. When it is set, <see cref="PracticeKit"/> does nothing.
        /// </summary>
        public IReadOnlyList<HeroDef> Heroes
        {
            get => _heroes ?? (Bots != null ? HeroPicks.Of(HeroPicks.Usual, PracticeKit) : null) ?? Enumerable.Repeat(PracticeKit ? JinwooKit.Practice : JinwooKit.Hero, WorldState.SeatCount).ToArray();
            init => _heroes = value;
        }
    }
}
