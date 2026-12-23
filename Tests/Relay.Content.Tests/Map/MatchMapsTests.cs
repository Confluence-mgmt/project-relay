using Relay.Sim;

namespace Relay.Content.Tests
{
    public class MatchMapsTests
    {
        [Fact]
        public void The_full_map_has_everything_in_its_place()
        {
            var full = MatchMaps.FullCrossroads;
            Assert.Same(full, MatchMaps.Find(full.Name));
            Assert.NotEqual(MatchMaps.Crossroads.Name, full.Name);
            Assert.Null(MatchMaps.Crossroads.Map.Field);
            Assert.Same(MatchMaps.Crossroads.Map.GridOf(500, 0), full.Map.GridOf(500, 0)); // shared, so it costs nothing

            MatchField field = full.Map.Field!;
            Assert.Equal(new[] { UnitKind.Core, UnitKind.Gate, UnitKind.Gate, UnitKind.Core, UnitKind.Gate, UnitKind.Gate }, field.Structures.Select(s => s.Kind));
            Assert.Equal(new[] { 0, 1, 2, 0, 4, 8 }, field.Structures.Select(s => s.GateFlag));
            Assert.Equal(new[] { new Vec2(-62_000, 0), new Vec2(-46_000, 26_000), new Vec2(-46_000, -26_000), new Vec2(62_000, 0), new Vec2(46_000, 26_000), new Vec2(46_000, -26_000) },
                field.Structures.Select(s => s.Place));
            Assert.Equal(new[] { CampKind.Fang, CampKind.Shell, CampKind.Ember, CampKind.Fang, CampKind.Shell, CampKind.Ember }, field.Camps.Select(c => c.Kind));
            Assert.Equal(new[] { new Vec2(-27_000, 13_000), new Vec2(-39_000, 0), new Vec2(-27_000, -13_000) }, field.Camps.Take(3).Select(c => c.Home));
            Assert.All(field.Structures, s => Assert.False(full.Map.GridOf(350, 0).Fits(s.Place)));
            Assert.All(field.Camps, c => Assert.True(full.Map.GridOf(Camp.RadiusMm, 0).Fits(c.Home)));
            Assert.Equal((8_000, 11_000), (field.RoadWidthMm, field.BaseRadiusMm));
            Assert.Equal((new Vec2(-68_000, 0), new Vec2(68_000, 0)), (field.Fountain(Team.Blue), field.Fountain(Team.Red)));
            foreach (var lane in new[] { SmithLane.Upper, SmithLane.Lower })
            {
                Assert.Equal(CrossroadsMap.Road((Lane)lane).Points, field.Road(Team.Blue, lane));
                Assert.Equal(field.Structures.Single(s => s.Team == Team.Red && s.Lane == lane).Place, field.Road(Team.Red, lane)[1]);
            }

            var world = new Simulation(1, Enumerable.Repeat(JinwooKit.Hero, 6).ToArray(), full.Map).World;
            Assert.Equal((6, 6, 0), (world.Structures.Length, world.Camps.Length, world.Minions.Length));
        }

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
            Assert.Equal("d572707baeba2289", $"{hasher.Checksum:x16}");
        }
    }
}
