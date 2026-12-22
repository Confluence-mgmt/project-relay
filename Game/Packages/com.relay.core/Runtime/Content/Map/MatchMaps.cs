using System;
using Relay.Sim;

namespace Relay.Content
{
    /// <summary>
    /// Every map a match can be played on, in the form <see cref="Simulation"/> takes. Each is made once, when it is first
    /// asked for, and shared by all matches after that. That takes most of a second, so ask before a match starts.
    /// </summary>
    public static class MatchMaps
    {
        private const string CrossroadsName = "crossroads";

        // Only heroes walk so far, and no gate can fall. Minions need a second list of grids, and falling gates need all 16.
        private static readonly Lazy<NamedMap> LazyCrossroads = new Lazy<NamedMap>(() => new NamedMap(CrossroadsName,
            new MatchMap(CrossroadsMap.Sight, new[] { CrossroadsMap.Grid(JinwooKit.Hero.RadiusMm, FallenGates.None) })));

        public static NamedMap Crossroads => LazyCrossroads.Value;

        /// <summary>The map of a replay, by <see cref="MatchReplay.MapName"/>. Null when there is none of that name, and for null.</summary>
        public static NamedMap? Find(string? name) => name == CrossroadsName ? Crossroads : null;
    }
}
