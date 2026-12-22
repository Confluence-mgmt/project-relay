using Relay.Sim;
using Relay.Sim.Tests.Movement;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Casting
{
    /// <summary>
    /// Ruling R69. The dash is Phantom Step: 4.5 m on the ticks 100 to 106. What must hold for every dash without a hit: it moves nobody
    /// else, and it ends on its own line.
    /// </summary>
    public class DashTests
    {
        private static Vec2 At(int x, int y) => new Vec2(x, y);

        /// <summary>From zero along the aim, with someone standing at each of the places. They must stay there.</summary>
        private static HeroState Dash(Vec2 aim, params Vec2[] standing)
        {
            var arena = new CastingArena();
            arena.Enemy.Position = At(-60_000, -39_000);
            int[] seats = { 3, 1, 4, 2 }; // foes and allies
            for (int i = 0; i < standing.Length; i++) arena.World.Heroes[seats[i]].Position = standing[i];
            arena.Press(100, Verb.CastE, aim.X, aim.Y);
            for (int tick = 101; tick < 125; tick++)
            {
                for (int i = 0; i < standing.Length; i++) Assert.Equal(standing[i], arena.World.Heroes[seats[i]].Position);
                arena.Step();
            }
            foreach (var place in standing) Assert.False(Separation(arena.Hero.Position, place), $"{arena.Hero.Position} is in the one at {place}");
            Assert.Empty(arena.Hits);
            return arena.Hero;
        }

        private static bool Separation(Vec2 a, Vec2 b) => (a - b).LengthSquared < 1_000L * 1_000;

        [Fact]
        public void Passes_through()
        {
            // Touching, a little beside, in the middle, two of them, an ally: the whole way, and all of them stay.
            Assert.Equal(At(4_500, 0), Dash(At(1, 0), At(1_000, 0)).Position);
            Assert.Equal(At(4_500, 0), Dash(At(1, 0), At(1_000, 17)).Position);
            Assert.Equal(At(4_500, 0), Dash(At(1, 0), At(2_250, -300)).Position);
            Assert.Equal(At(4_500, 0), Dash(At(1, 0), At(1_200, 0), At(2_400, 0)).Position);
            Assert.Equal(At(4_500, 0), Dash(At(1, 0), At(3_500, 0)).Position); // touching at the end is not in him

            // Someone who walks into him on the way neither stops him nor is thrown back. He walks on.
            var arena = new CastingArena();
            arena.Enemy.Position = At(2_250, 900);
            arena.Order(Verb.Move, 2_250, -9_000, seat: 3);
            arena.Press(100, Verb.CastE);
            arena.StepUntil(107);
            Assert.Equal((At(4_500, 0), At(2_250, 900 - 7 * 5_500 / 30)), (arena.Hero.Position, arena.Enemy.Position));
        }

        // Ends 4.5 m away. The other one stands here, and there he comes down.
        [Theory]
        [InlineData(4_500, 0, 5_502)] // exactly there: past him
        [InlineData(4_501, 0, 3_499)] // a hair behind the end: in front of him
        [InlineData(4_300, 0, 5_302)]
        [InlineData(5_000, 0, 3_998)]
        [InlineData(4_500, 800, 5_102)] // the line only touches the edge of his body
        [InlineData(4_500, 1_000, 4_500)]
        public void Lands_beside_whoever_stands_at_its_end(int x, int y, int landsAt)
        {
            Assert.Equal(At(landsAt, 0), Dash(At(1, 0), At(x, y)).Position);
            // The same to the west, with the seats the other way round below, and downwards.
            Assert.Equal(At(-landsAt, 0), Dash(At(-1, 0), At(-x, y)).Position);
            Assert.Equal(At(0, -landsAt), Dash(At(0, -1), At(y, -x)).Position);
        }

        [Fact]
        public void Lands_beside_a_crowd()
        {
            // The place past the first one is taken too, so he comes down in front of both.
            Assert.Equal(At(3_498, 0), Dash(At(1, 0), At(4_500, 0), At(5_600, 0)).Position);
            // In front of them stands someone as well: past them all.
            Assert.Equal(At(6_602, 0), Dash(At(1, 0), At(4_500, 0), At(5_600, 0), At(3_400, 0), At(2_300, 0)).Position);
        }

        [Fact]
        public void Two_teams_mirrored()
        {
            // Both dash at once: through each other, into each other, and to the same place. Whoever they are, one is the mirror of the other.
            foreach (int distance in new[] { 1_000, 4_500, 9_000, 9_400, 8_300 })
            {
                var arena = new CastingArena();
                arena.Hero.Position = At(-distance / 2, 0);
                arena.Enemy.Position = At(distance / 2, 0);
                arena.Order(Verb.CastE, 1_000, seat: 0);
                arena.Order(Verb.CastE, -1_000, seat: 3);
                for (int i = 0; i < 12; i++)
                {
                    arena.Step();
                    Assert.Equal(arena.Hero.Position, At(-arena.Enemy.Position.X, 0));
                }
                Assert.False(Separation(arena.Hero.Position, arena.Enemy.Position));
                // Those who only cross end where they wanted to.
                if (distance <= 4_500) Assert.Equal(At(4_500 - distance / 2, 0), arena.Hero.Position);
            }
        }

        [Fact]
        public void Never_into_a_wall_and_never_moves_the_one_who_stands_there()
        {
            // Someone stands against the east edge of the map, right where the dash ends. There is no place past him.
            var edge = new CastingArena();
            edge.Hero.Position = At(Crossroads.HalfWidthMm - 4_500, 0);
            edge.Enemy.Position = At(Crossroads.HalfWidthMm, 0);
            edge.Press(100, Verb.CastE);
            edge.StepUntil(110);
            Assert.Equal((At(Crossroads.HalfWidthMm - 1_002, 0), At(Crossroads.HalfWidthMm, 0)), (edge.Hero.Position, edge.Enemy.Position));

            // The edge stops him halfway through someone.
            edge = new CastingArena();
            edge.Hero.Position = At(Crossroads.HalfWidthMm - 2_000, 0);
            edge.Enemy.Position = At(Crossroads.HalfWidthMm - 300, 0);
            edge.Press(100, Verb.CastE);
            edge.StepUntil(110);
            Assert.Equal((At(Crossroads.HalfWidthMm - 1_302, 0), At(Crossroads.HalfWidthMm - 300, 0)), (edge.Hero.Position, edge.Enemy.Position));

            // A root in the middle of someone.
            var rooted = new CastingArena();
            rooted.Enemy.Position = At(2_000, 0);
            rooted.Press(100, Verb.CastE);
            rooted.StepUntil(102);
            rooted.Step(() => CastingArena.Give(rooted.Hero, StatusKind.Root, 120)); // he is at 1928 then
            rooted.StepUntil(120);
            Assert.Equal((At(998, 0), At(2_000, 0)), (rooted.Hero.Position, rooted.Enemy.Position));

            // The same with a stun, which ends the whole cast.
            var stunned = new CastingArena();
            stunned.Enemy.Position = At(2_000, 0);
            stunned.Press(100, Verb.CastE);
            stunned.StepUntil(102);
            stunned.Step(() => CastingArena.Give(stunned.Hero, StatusKind.Stun, 120));
            stunned.StepUntil(120);
            Assert.Equal((At(998, 0), At(2_000, 0)), (stunned.Hero.Position, stunned.Enemy.Position));
        }

        /// <summary>On the real ground, from everywhere in every direction with someone at the end: nobody who stands is moved, and nobody ends in a wall.</summary>
        [Fact]
        public void On_the_real_map()
        {
            int dashes = 0, atWalls = 0;
            for (int x = -68_000; x <= 0; x += 4_600)
                for (int y = -36_000; y <= 36_000; y += 2_900)
                    for (int way = 0; way < 8; way++)
                    {
                        if (!RealMap.Grid.Fits(At(x, y))) continue;
                        var aim = At(new[] { 5, 3, 0, -3, -5, -3, 0, 3 }[way], new[] { 0, 4, 5, 4, 0, -4, -5, -4 }[way]);

                        // Where he gets with nobody there. Then someone stands a little beside it.
                        Vec2 wanted = Play(null).Item1, stands = wanted + At(150, -200);
                        if (!RealMap.Grid.Fits(stands) || Separation(At(x, y), stands)) continue;
                        var (hero, enemy) = Play(stands);
                        Assert.Equal(stands, enemy);
                        Assert.False(Separation(hero, stands), $"from {x}, {y} along {aim}: {hero} is in the one at {stands}");
                        dashes++;
                        if ((wanted - At(x, y)).Length < 4_400) atWalls++;

                        // MapMatch checks after every tick that everyone fits where he is.
                        (Vec2, Vec2) Play(Vec2? standing)
                        {
                            var match = new MapMatch().Place(0, x, y);
                            for (int other = 1; other < 6; other++) match[other].Hp = 0;
                            if (standing is Vec2 place)
                            {
                                match[3].Hp = 1_000;
                                match.Place(3, place.X, place.Y);
                            }
                            match.Order(0, Verb.CastE, aim.X, aim.Y).Steps(12);
                            return (match[0].Position, match[3].Position);
                        }
                    }
            Assert.True(dashes > 500 && atWalls > 50, $"{dashes} dashes, {atWalls} of them into a wall");
        }
    }
}
