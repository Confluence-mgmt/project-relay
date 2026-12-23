using System;

namespace Relay.Sim
{
    /// <summary>
    /// A map with the name that goes into the replays of its matches. The simulation knows no map by name, so whoever plays a
    /// replay looks the name up and hands in the map.
    /// </summary>
    public sealed class NamedMap
    {
        public const int MaxNameLength = 32;

        /// <summary>What a replay says when its recorder was not told the map. No map may have this name, so it is always refused.</summary>
        public const string Unnamed = "unnamed";

        /// <param name="name">Printable ASCII. Never give it to another map: change <see cref="RulesVersion.Current"/> when the map changes.</param>
        /// <param name="map">Finished, and shared by all its matches.</param>
        public NamedMap(string name, MatchMap map)
        {
            CheckName(name);
            if (name == Unnamed) throw new ArgumentException("This name means that the map is not known.", nameof(name));
            Name = name;
            Map = map ?? throw new ArgumentNullException(nameof(map));
        }

        public string Name { get; }

        public MatchMap Map { get; }

        /// <summary>One sentence for a person when a replay was not played on this map, null when it was.</summary>
        internal static string? Problem(MatchReplay replay, NamedMap? map)
        {
            if (replay.MapName == map?.Name) return null;
            string here = map == null ? "That map is not available here." : $"Here it would be played on the map {map.Name}.";
            return replay.MapName == null ? $"The match was played without a map. {here}" : $"The match was played on the map {replay.MapName}. {here}";
        }

        internal static void CheckName(string name) => MatchReplay.CheckText(name, MaxNameLength, nameof(name));
    }
}
