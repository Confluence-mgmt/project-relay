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

        // He starts 10 cm from the edge of the map and is stopped by it. Someone stands in him, and the whole way back is taken. So he comes down to a
        // side, on the nearest free place, and nobody else is moved. The same mirrored for the other team.
        [Theory]
        [InlineData(1, 0, false, 0, 996)] // up and down are equally far: up
        [InlineData(0, 1, true, 996, 0)] // both sides are equally far: to where the foes start
        [InlineData(1, 1, false, 0, 896)] // along the wall to the north, which is nearer than back to the west
        [InlineData(1, 1, true, 896, 0)] // at the north edge the other way round
        public void Lands_to_the_side_when_a_wall_and_a_crowd_leave_no_place_on_his_line(int aimX, int aimY, bool isNorth, int x, int y)
        {
            foreach (int east in new[] { 1, -1 })
            {
                var arena = new CastingArena();
                HeroState hero = arena.World.Heroes[east > 0 ? 0 : 3];
                Vec2 aim = At(east * aimX, aimY);
                int back = aimX != 0 && aimY != 0 ? 742 : 1_050; // 1.05 m along the line
                hero.Position = isNorth ? At(0, Crossroads.HalfHeightMm - 100) : At(aim.X * (Crossroads.HalfWidthMm - 100), 0);
                Vec2 start = hero.Position;
                var others = arena.World.Heroes.Where(h => h != hero).ToArray();
                for (int i = 0; i < others.Length; i++) others[i].Position = start - At(aim.X * back * i, aim.Y * back * i);
                var before = others.Select(h => h.Position).ToArray();
                arena.Order(Verb.CastE, aim.X * 1_000, aim.Y * 1_000, seat: hero.Seat);
                arena.Step();
                Assert.Equal(before, others.Select(h => h.Position));
                Vec2 wall = isNorth ? At(aim.X * 100, Crossroads.HalfHeightMm) : At(aim.X * Crossroads.HalfWidthMm, aimY * 100);
                Assert.Equal(At(east * x, y), hero.Position - wall);
            }
        }

        [Fact]
        public void No_foe_comes_down_in_the_middle_of_a_charge()
        {
            // Braum charges east, and Jinwoo's dash ends in his back. He comes down beside him, and the charge goes on. A friend
            // of Braum's lands where he wants, because a charge goes through friends.
            foreach (bool isFoe in new[] { true, false })
            {
                var kits = Enumerable.Repeat(JinwooKit.Practice, 6).ToArray();
                kits[0] = BraumKit.Hero;
                var arena = new CastingArena(new WorldState(1, kits) { Tick = 100 });
                for (int i = 0; i < 6; i++) arena.World.Heroes[i].Position = At(-60_000, -39_000 + 2_000 * i);
                HeroState braum = arena.Hero, other = arena.World.Heroes[isFoe ? 3 : 1];
                braum.Position = At(0, 0);
                other.Position = At(100, 4_500);
                arena.Order(Verb.CastE, 0, -1_000, seat: other.Seat);
                arena.StepUntil(102);
                arena.Press(102, Verb.CastE); // on 106, the last step of the other one, he has made two
                arena.StepUntil(107);
                Assert.Equal(At(888, 0), braum.Position);
                Assert.Equal(isFoe, !Separation(braum.Position, other.Position));
                if (!isFoe) Assert.Equal(At(100, 0), other.Position);
            }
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

        /// <summary>
        /// He comes down once. After that he is a body like any other, also while the cast still holds him: whoever walks into him pushes
        /// him as if he had never dashed, and does not make him jump.
        /// </summary>
        [Fact]
        public void Lands_only_once()
        {
            const int wall = Crossroads.HalfWidthMm;
            // At the wall from the first step, on the second one, and stopped by a root in the open.
            foreach (var (start, rootOn) in new[] { (At(wall, 0), 0), (At(wall - 900, 0), 0), (At(0, 0), 101), (At(0, 0), 102) })
                foreach (var from in new[] { At(-1_300, 700), At(-1_100, 0), At(-1_000, -900) })
                {
                    var arena = new CastingArena();
                    arena.Hero.Position = start;
                    arena.Enemy.Position = At(-60_000, -39_000);
                    arena.Press(100, Verb.CastE);
                    while (arena.World.Tick < 102 || arena.World.Tick <= rootOn)
                    {
                        if (arena.World.Tick == rootOn) CastingArena.Give(arena.Hero, StatusKind.Root, 140);
                        arena.Step();
                    }
                    Assert.True(arena.Hero.Cast!.Value.DashStopped);

                    // The same with someone who has only stood there.
                    var stands = new CastingArena();
                    stands.StepUntil(arena.World.Tick);
                    stands.Hero.Position = arena.Hero.Position;
                    foreach (var a in new[] { arena, stands })
                    {
                        a.Enemy.Position = arena.Hero.Position + from;
                        a.Order(Verb.Move, stands.Hero.Position.X, stands.Hero.Position.Y, seat: 3);
                    }
                    Vec2 before = stands.Hero.Position;
                    for (int i = 0; i < 12; i++)
                    {
                        arena.Step();
                        stands.Step();
                        Assert.Equal((stands.World.Tick, stands.Hero.Position, stands.Enemy.Position), (arena.World.Tick, arena.Hero.Position, arena.Enemy.Position));
                    }
                    if (from.Y != 0) Assert.NotEqual(before, stands.Hero.Position); // he was pushed, unless straight into the wall
                }
        }

        [Fact]
        public void A_landing_goes_no_further_than_the_dash()
        {
            // A hop of 0.7 m that ends exactly in someone. The nearest free place is 1 m away, further than he can hop: so both make room, as always.
            var hop = new HeroDef(1_000, 5_000, 500, new BasicAttackDef(100, 2_000, 30, 6, 0), e: new AbilityDef(100, 2, dash: new DashDef(0, 1, 700)));
            var arena = new CastingArena(new WorldState(1, Enumerable.Repeat(hop, 6).ToArray()) { Tick = 100 });
            arena.Hero.Position = At(0, 0);
            arena.Enemy.Position = At(700, 0);
            arena.Press(100, Verb.CastE);
            Assert.Equal((At(200, 0), At(1_200, 0)), (arena.Hero.Position, arena.Enemy.Position));

            // From 1.1 m there is a place in front of him.
            hop = new HeroDef(1_000, 5_000, 500, hop.Basic, e: new AbilityDef(100, 2, dash: new DashDef(0, 1, 1_100)));
            arena = new CastingArena(new WorldState(1, Enumerable.Repeat(hop, 6).ToArray()) { Tick = 100 });
            arena.Hero.Position = At(0, 0);
            arena.Enemy.Position = At(1_200, 0);
            arena.Press(100, Verb.CastE);
            Assert.Equal((At(198, 0), At(1_200, 0)), (arena.Hero.Position, arena.Enemy.Position));
        }

        [Fact]
        public void Stunned_in_the_air_he_makes_no_room_for_someone_in_the_air()
        {
            // He is at 1928 when the stun ends his dash on 103, and at that moment the other one flies right through that place.
            var arena = new CastingArena();
            arena.Enemy.Position = At(1_928, -2_571);
            arena.Order(Verb.CastE, 0, 1_000, seat: 3);
            arena.Press(100, Verb.CastE);
            arena.StepUntil(102);
            arena.Step(() => CastingArena.Give(arena.Hero, StatusKind.Stun, 120));
            arena.Step();
            Assert.True(Separation(arena.Hero.Position, arena.Enemy.Position));
            Assert.Equal(At(1_928, 0), arena.Hero.Position);
            arena.StepUntil(115);
            Assert.Equal((At(1_928, 0), At(1_928, 1_929)), (arena.Hero.Position, arena.Enemy.Position));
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
