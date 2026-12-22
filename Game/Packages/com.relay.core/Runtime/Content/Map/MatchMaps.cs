using System;
using Relay.Sim;

namespace Relay.Content
{
    /// <summary>
    /// Every map a match can be played on, in the form <see cref="Simulation"/> takes. Each is made once, when it is first
    /// asked for, and shared by all matches after that. That takes most of a second, so ask before a match starts.
    /// <para>This makes only what a match with standing gates and heroes needs. Before a match in which gates fall or minions walk,
    /// call <see cref="MatchMap.MakeAll"/> on the map as well. That takes some seconds, once for the whole server.</para>
    /// </summary>
    public static class MatchMaps
    {
        private const string CrossroadsName = "crossroads", FullName = "crossroads-full";

        private static readonly int MinionRadiusMm = LaneNumbers.Of(UnitKind.MeleeMinion).RadiusMm; // the other minions are as big

        private static readonly Lazy<NamedMap> LazyCrossroads = new Lazy<NamedMap>(MakeCrossroads);

        private static readonly Lazy<NamedMap> LazyFull = new Lazy<NamedMap>(() =>
            new NamedMap(FullName, Crossroads.Map.With(CrossroadsField.Make())));

        /// <summary>For six heroes and nothing else.</summary>
        public static NamedMap Crossroads => LazyCrossroads.Value;

        /// <summary>
        /// The same ground with gates, cores, minions, camps, gold and an end. It has its own name, so a replay knows which of the two it
        /// was. They share their grids, so <see cref="MatchMap.MakeAll"/> on one is enough for both.
        /// </summary>
        public static NamedMap FullCrossroads => LazyFull.Value;

        /// <summary>The map of a replay, by <see cref="MatchReplay.MapName"/>. Null when there is none of that name, and for null.</summary>
        public static NamedMap? Find(string? name) => name switch
        {
            CrossroadsName => Crossroads,
            FullName => FullCrossroads,
            _ => null,
        };

        private static NamedMap MakeCrossroads()
        {
            var map = new MatchMap(CrossroadsMap.Sight, CrossroadsMap.Gates.Count, radius => CrossroadsMap.Grid(radius, FallenGates.None),
                fallen => CrossroadsMap.Ground((FallenGates)fallen), JinwooKit.Hero.RadiusMm, MinionRadiusMm);
            _ = map.GridOf(JinwooKit.Hero.RadiusMm, 0); // every match needs this one, so whoever asks for the map waits, and not a match
            return new NamedMap(CrossroadsName, map);
        }
    }
}
