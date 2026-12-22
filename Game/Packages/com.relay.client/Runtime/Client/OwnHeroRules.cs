using System;
using System.Collections.Generic;
using System.Linq;
using Relay.Sim;

namespace Relay.Client
{
    /// <summary>What a client must know to work out its own steps before the server answers. All of it is public to every player.</summary>
    public sealed class OwnHeroRules
    {
        /// <param name="heroes">One per seat, as the server plays them.</param>
        /// <param name="map">The map of the match, shared with whoever else uses it. Null for open ground. For a match with gates, the one
        /// with its <see cref="MatchMap.Field"/>, and call <see cref="MatchMap.MakeAll"/> on it while the match loads. Otherwise the game stands
        /// still for a moment whenever a gate falls.</param>
        public OwnHeroRules(IReadOnlyList<HeroDef> heroes, MatchMap? map)
        {
            if (heroes == null) throw new ArgumentNullException(nameof(heroes));
            if (heroes.Count != WorldState.SeatCount) throw new ArgumentException($"A match has {WorldState.SeatCount} heroes.", nameof(heroes));
            Heroes = heroes.ToArray();
            Map = map;
        }

        public IReadOnlyList<HeroDef> Heroes { get; }

        public MatchMap? Map { get; }
    }
}
