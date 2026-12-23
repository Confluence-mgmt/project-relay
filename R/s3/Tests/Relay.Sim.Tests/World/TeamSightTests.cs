using Relay.Sim;

namespace Relay.Sim.Tests.World
{
    public class TeamSightTests
    {
        private static readonly SightMap Open = new SightMap(Array.Empty<MapRect>(), Array.Empty<MapRect>());

        [Theory]
        [InlineData("hero", 12_000)]
        [InlineData("structure", 14_000)]
        [InlineData("minion", 7_000)]
        public void Everyone_who_sees(string who, int radius)
        {
            foreach (var team in new[] { Team.Blue, Team.Red })
            {
                var world = TestWorlds.New();
                foreach (var hero in world.Heroes) hero.Position = new Vec2(-70_000, 39_000);
                if (who == "hero") world.Heroes[team == Team.Blue ? 1 : 4].Position = default;
                if (who == "structure") world.AddStructure(new StructurePlace(team, UnitKind.Gate, default, SmithLane.Upper, 1));
                if (who == "minion") world.SpawnMinion(UnitKind.SiegeRam, team, SmithLane.Upper, default, Direction.From(new Vec2(1, 0)));
                var other = team == Team.Blue ? Team.Red : Team.Blue;

                // Edge included, and only for its own team.
                Assert.True(TeamSight.Sees(world, Open, team, new Vec2(0, radius)));
                Assert.False(TeamSight.Sees(world, Open, team, new Vec2(0, radius + 1)));
                Assert.False(TeamSight.Sees(world, Open, other, new Vec2(0, 1_000)));

                // Walls and brush count for all of them.
                var there = new Vec2(5_000, 0);
                var spot = new[] { new MapRect(new Vec2(4_000, -1_000), new Vec2(6_000, 1_000)) };
                Assert.False(TeamSight.Sees(world, new SightMap(spot, Array.Empty<MapRect>()), team, there));
                var brush = new SightMap(Array.Empty<MapRect>(), spot);
                Assert.False(TeamSight.Sees(world, brush, team, there));
                Assert.True(TeamSight.Sees(world, brush, team, there, isRevealed: true));

                // Not the dead and fallen, except the one hero a shot asks for.
                if (who == "hero") world.Heroes[team == Team.Blue ? 1 : 4].Hp = 0;
                if (who == "structure") world.Structures[0].State = default;
                if (who == "minion") world.Minions[0].State = default;
                Assert.False(TeamSight.Sees(world, Open, team, there));
                Assert.Equal(who == "hero", TeamSight.Sees(world, Open, team, there, fallenHeroId: team == Team.Blue ? 2 : 5));
            }
        }

        [Fact]
        public void Units_and_who_has_to_be_seen()
        {
            var world = TestWorlds.New();
            int minion = world.SpawnMinion(UnitKind.MeleeMinion, Team.Blue, SmithLane.Upper, new Vec2(0, 20_000), Direction.From(new Vec2(1, 0)));
            world.AddStructure(new StructurePlace(Team.Blue, UnitKind.Gate, new Vec2(0, 30_000), SmithLane.Upper, 1));
            Assert.True(Sees(Team.Blue, minion));
            Assert.False(Sees(Team.Red, minion));
            Assert.True(Sees(Team.Red, EntityIds.FirstStructure)); // everyone knows where they stand
            Assert.False(Sees(Team.Red, 1));
            world.Heroes[3].Position = new Vec2(0, 14_000);
            Assert.True(Sees(Team.Red, minion));

            // A hero who attacked from brush carries his own reveal.
            var brush = new SightMap(Array.Empty<MapRect>(), new[] { new MapRect(new Vec2(-1_000, 19_000), new Vec2(1_000, 21_000)) });
            world.Heroes[0].Position = new Vec2(0, 20_000);
            Assert.False(Sees(Team.Red, 1, brush));
            world.Heroes[0].BrushRevealEndTick = 1;
            Assert.True(Sees(Team.Red, 1, brush));

            bool Sees(Team team, int id, SightMap? sight = null) => world.TryFind(id, out var unit) && TeamSight.Sees(world, sight ?? Open, team, unit);
        }
    }
}
