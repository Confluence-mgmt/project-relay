using Relay.Sim;

namespace Relay.Content.Tests
{
    public class MatchMapsTests
    {
        [Fact]
        public void A_map_is_found_by_its_name()
        {
            var map = MatchMaps.Crossroads;
            Assert.Same(map, MatchMaps.Crossroads);
            Assert.Same(map, MatchMaps.Find(map.Name));
            Assert.Same(CrossroadsMap.Sight, map.Map.Sight);
            Assert.Null(MatchMaps.Find(null));
            Assert.Null(MatchMaps.Find("Crossroads")); // exact, a name is not for typing

            // Every hero has room where it starts.
            var match = new Simulation(1, Enumerable.Repeat(JinwooKit.Hero, WorldState.SeatCount).ToArray(), map.Map);
            Assert.Equal(CrossroadsMap.Spawns, match.World.Heroes.Select(h => h.Position));
        }

        /// <summary>
        /// A replay holds the name of its map and not the map. So when a wall moves, old replays must become incompatible:
        /// change <see cref="RulesVersion.Current"/>, and only then the number here.
        /// </summary>
        [Fact]
        public void A_change_of_the_map_needs_a_new_rules_version()
        {
            var hasher = new StateHasher();
            foreach (bool open in CrossroadsMap.Ground(FallenGates.None)) hasher.Add(open ? 1 : 0);
            foreach (var rect in CrossroadsMap.SightWalls.Concat(CrossroadsMap.Brush))
                foreach (int number in new[] { rect.SouthWest.X, rect.SouthWest.Y, rect.NorthEast.X, rect.NorthEast.Y }) hasher.Add(number);
            Assert.Equal("1f8d3b01880a8021", $"{hasher.Checksum:x16}");
        }
    }
}
