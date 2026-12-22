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
        private const string CrossroadsName = "crossroads";

        private static readonly int MinionRadiusMm = LaneNumbers.Of(UnitKind.MeleeMinion).RadiusMm; // the other minions are as big

        private static readonly Lazy<NamedMap> LazyCrossroads = new Lazy<NamedMap>(MakeCrossroads);

        public static NamedMap Crossroads => LazyCrossroads.Value;

        /// <summary>The map of a replay, by <see cref="MatchReplay.MapName"/>. Null when there is none of that name, and for null.</summary>
        public static NamedMap? Find(string? name) => name == CrossroadsName ? Crossroads : null;

        private static NamedMap MakeCrossroads()
        {
            var map = new MatchMap(CrossroadsMap.Sight, CrossroadsMap.Gates.Count, radius => CrossroadsMap.Grid(radius, FallenGates.None),
                fallen => CrossroadsMap.Ground((FallenGates)fallen), JinwooKit.Hero.RadiusMm, MinionRadiusMm);
            _ = map.GridOf(JinwooKit.Hero.RadiusMm, 0); // every match needs this one, so whoever asks for the map waits, and not a match
            return new NamedMap(CrossroadsName, map);
        }
    }
}
