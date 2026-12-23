using Relay.Sim;
using Relay.Sim.Tests.World;
using static Relay.Sim.Tests.Projectiles.ShootingRange;

namespace Relay.Sim.Tests.Projectiles
{
    public class ProjectileTests
    {
        private const int Whole = ImpactTime.Denominator;
        private static readonly Vec2 East = new Vec2(1, 0);

        [Fact]
        public void Hits_in_time_order()
        {
            // Both shots fly 600 mm on their first tick and touch at 1500. The one with the later cast id touches first.
            var range = new ShootingRange();
            range.Place(3, 2_100, 0);     // touched after 600 mm, at the very end of the tick
            range.Place(4, 20_000, 1_500); // only its rim is grazed, after 300 mm: the full width counts
            range.Fire(0, default, East, Shot(), castId: 7);
            range.Fire(1, new Vec2(19_700, 0), East, Shot(), castId: 8);
            var hits = range.Step().OrderBy(h => h.Time).ToArray();
            Assert.Equal(new[] { (8, 5, Whole / 2), (7, 4, Whole) }, hits.Select(h => (h.CastId, h.TargetId, h.Time.Numerator)));

            // One millimetre further to the side it passes.
            range = new ShootingRange();
            range.Place(4, 5_000, 1_501);
            range.Fire(1, default, East, Shot());
            range.Finish();
            Assert.Empty(range.Hits);

            // The hero moves in the same tick. Toward the shot they close in at 1200 mm per tick, across at a slant.
            range = new ShootingRange();
            range.Place(3, 2_400, 0);
            range.Fire(0, default, East, Shot());
            Assert.Equal(Whole * 3 / 4, Assert.Single(range.Step(() => range.Place(3, 1_800, 0))).Time.Numerator);

            // Into the path from the side, or out of it just in time.
            range = new ShootingRange();
            range.Place(3, 600, 1_700);
            range.Fire(0, default, East, Shot());
            Assert.Single(range.Step(() => range.Place(3, 600, 1_500)));
            range = new ShootingRange();
            range.Place(3, 1_700, 0);
            range.Fire(0, default, East, Shot());
            Assert.Empty(range.Step(() => range.Place(3, 2_300, 0)));

            // One piercing shot gives its hits in order of time, and by target id when the time is the same.
            range = new ShootingRange();
            range.Place(5, 1_800, 0);
            range.Place(4, 1_900, 0);
            range.Place(3, 1_900, 0);
            var shot = range.Fire(0, default, East, Shot(pierces: true));
            Assert.Equal(new[] { 6, 4, 5 }, range.Step().Select(h => h.TargetId));
            Assert.Equal(new[] { 6, 4, 5 }, shot.HitIds);

            // What a hit carries.
            range = new ShootingRange();
            range.Place(3, 1_800, 0);
            range.World.Heroes[1].DamageBuff = new DamageBuff(4_000, 200);
            range.Fire(1, default, East, Shot(), castId: 9);
            range.World.Heroes[1].DamageBuff = null;
            var hit = Assert.Single(range.Step());
            Assert.Equal((9, 2, 4), (hit.CastId, hit.SourceId, hit.TargetId));
            Assert.Equal((300, 14_000, 1_500), (hit.BaseDamage, hit.AttackerBp, hit.ExecuteBelowBp));
            Assert.Equal(new Vec2(-1_000, 0), hit.ToSource);
            Assert.True(hit.Status == null && hit.Push == null);
        }

        [Fact]
        public void Stops_where_it_should()
        {
            // At its range: 15 m at 600 mm per tick is 25 ticks. It still touches at 15 m plus 1500 mm, and not 1 mm further.
            foreach (int extra in new[] { 0, 1 })
            {
                var range = new ShootingRange();
                range.Place(3, 16_500 + extra, 0);
                range.Fire(0, default, East, Shot());
                range.Finish();
                Assert.Equal(125, range.World.Tick);
                Assert.Equal(extra == 0 ? new[] { (124, Whole) } : Array.Empty<(int, int)>(),
                    range.Hits.Select(h => (h.Tick, h.Hit.Time.Numerator)));
            }

            // A range that ends inside a tick: 700 mm is one whole step and a short one.
            var shortRange = new ShootingRange();
            shortRange.Place(3, 2_201, 0);
            shortRange.Fire(0, default, East, Shot(range: 700));
            shortRange.Finish();
            Assert.Equal(102, shortRange.World.Tick);
            Assert.Empty(shortRange.Hits);

            // At the first target it touches. Of two at the same moment the lowest id. The other is left alone.
            foreach (var (x3, x4, expected) in new[] { (5_000, 4_999, 5), (4_999, 5_000, 4), (5_000, 5_000, 4) })
            {
                var range = new ShootingRange();
                range.Place(3, x3, 600);
                range.Place(4, x4, -600);
                range.Fire(0, default, East, Shot());
                range.Finish();
                Assert.Equal(expected, Assert.Single(range.Hits).Hit.TargetId);
                Assert.True(range.World.Tick < 110);
            }

            // Friends, its owner and the dead do not stop it.
            var crowd = new ShootingRange();
            crowd.Place(0, 0, 0);
            crowd.Place(1, 1_000, 0);
            crowd.Place(3, 2_000, 0);
            crowd.World.Heroes[3].Hp = 0;
            crowd.Place(4, 3_000, 0);
            crowd.Fire(0, default, East, Shot());
            crowd.Finish();
            Assert.Equal(5, Assert.Single(crowd.Hits).Hit.TargetId);

            // Walls: the center line stops at 3300, inside the sixth step. A target behind the wall is still hit when the
            // full width reaches it before that, or at that very moment.
            foreach (bool pierces in new[] { false, true })
            foreach (var (x, isHit) in new[] { (4_700, true), (4_800, true), (4_801, false) })
            {
                var range = new ShootingRange(new Walls(3_300));
                range.Place(3, x, 0);
                range.Fire(0, default, East, Shot(pierces: pierces));
                range.Finish();
                Assert.Equal(isHit ? 1 : 0, range.Hits.Count);
                Assert.Equal(106, range.World.Tick);
            }

            // A wall that only the side of the shot would touch does not stop it (ruling R18).
            var along = new ShootingRange(new Walls(3_300));
            along.Fire(0, new Vec2(3_200, 0), new Vec2(0, 1), Shot());
            along.Finish();
            Assert.Equal(125, along.World.Tick);

            // The map edge is a wall too, also when the owner stands on it.
            var edge = new ShootingRange();
            edge.Fire(0, new Vec2(Crossroads.HalfWidthMm, 20_000), East, Shot());
            edge.Step();
            Assert.Empty(edge.World.Projectiles);

            // A piercing shot goes on to its range and hits each target once, also one that runs along with it.
            var pierce = new ShootingRange();
            pierce.Place(3, 2_000, 0);
            pierce.Place(4, 6_000, 0);
            pierce.Place(5, 9_000, 1_000);
            pierce.Fire(0, default, East, Shot(pierces: true));
            pierce.Finish(() => pierce.World.Heroes[3].Position += new Vec2(500, 0));
            Assert.Equal(new[] { 4, 5, 6 }, pierce.Hits.Select(h => h.Hit.TargetId));
            Assert.Equal(125, pierce.World.Tick);

            // Two shots into one target on one tick are both spent, whatever the first one does to it.
            var both = new ShootingRange();
            both.Place(3, 1_800, 0);
            both.World.Heroes[3].Hp = 1;
            both.Fire(0, default, East, Shot(), castId: 1);
            both.Fire(1, default, East, Shot(), castId: 2);
            Assert.Equal(2, both.Step().Count);
            Assert.Empty(both.World.Projectiles);
        }

        [Fact]
        public void No_tunnelling()
        {
            // The test works out the closest approach of each tick on its own, with real numbers, and compares.
            // Widths down to 2 mm, so that at 60 m/s one step is twice as long as the shot and the hero are wide.
            var moves = new[] { default, new Vec2(-643, 0), new Vec2(183, 0), new Vec2(0, 183), new Vec2(-130, -130), new Vec2(400, -500) };
            var aims = new[] { East, new Vec2(3, 4), new Vec2(-7, 1) };
            int hits = 0, passes = 0;
            foreach (int speed in new[] { 3_000, 7_000, 18_000, 20_000, 41_111, 60_000 })
            foreach (int width in new[] { 2, 1_000, 2_500 })
            foreach (var move in moves)
            foreach (var aim in aims)
            for (int side = -2_000; side <= 2_000; side += 307)
            {
                var range = new ShootingRange();
                var shot = range.Fire(0, default, aim, Shot(speed, width, range: 6_000));
                // They meet about halfway, give or take the distance to the side.
                int ticks = 3_000 * 30 / speed;
                var along = Direction.From(aim);
                var meeting = along.Offset(3_000) + Direction.From(new Vec2(-aim.Y, aim.X)).Offset(side);
                var hero = range.World.Heroes[3];
                hero.Position = meeting - new Vec2(move.X * ticks, move.Y * ticks);
                double reach = width / 2 + 500;

                bool isDone = false;
                while (range.World.Projectiles.Length > 0)
                {
                    int tick = range.World.Tick;
                    Vec2 start = shot.PositionAt(tick) - hero.Position;
                    Vec2 end = shot.PositionAt(tick + 1) - hero.Position - move;
                    double closest = Closest(start, end);
                    int count = range.Step(() => hero.Position += move).Count;
                    if (Math.Abs(closest - reach) > 0.001) Assert.Equal(closest < reach ? 1 : 0, count);
                    isDone |= count == 1;
                }
                if (isDone) hits++;
                else passes++;
            }
            Assert.True(hits > 1_000 && passes > 1_000, $"{hits} hits and {passes} passes: the test tries too little of one.");
        }

        private static double Closest(Vec2 start, Vec2 end)
        {
            double x = end.X - start.X, y = end.Y - start.Y, square = x * x + y * y;
            double part = square == 0 ? 0 : Math.Clamp(-(start.X * x + start.Y * y) / square, 0, 1);
            return Math.Sqrt(Math.Pow(start.X + x * part, 2) + Math.Pow(start.Y + y * part, 2));
        }

        [Fact]
        public void Teleporting_through_a_shot_is_not_crossing_it()
        {
            // The hero is on one side of the shot when the tick begins and on the other when it ends.
            foreach (var (side, isHit) in new[] { (1_000, false), (900, true) })
            {
                // A shot of 2 mm touches at 501. Both places are further away than that.
                var range = new ShootingRange();
                range.Place(3, 300, -side - 1);
                range.Fire(0, default, East, Shot(width: 2));
                Assert.Equal(isHit ? 1 : 0, range.Step(() => range.Place(3, 300, side)).Count);
            }

            // Whoever arrives in front of it is hit where he arrives.
            var arrival = new ShootingRange();
            arrival.Place(3, 60_000, 30_000);
            arrival.Fire(0, default, East, Shot());
            Assert.Equal(Whole / 2, Assert.Single(arrival.Step(() => arrival.Place(3, 1_800, 0))).Time.Numerator);
        }

        [Fact]
        public void Outlives_its_owner()
        {
            var range = new ShootingRange();
            range.Place(3, 9_000, 0);
            range.Fire(0, default, East, Shot(), castId: 5);
            range.Step();
            Assert.Empty(range.Hits);
            range.World.Heroes[0].Hp = 0;
            range.Finish();
            var (tick, hit) = Assert.Single(range.Hits);
            // It has to fly 7500 mm at 600 per tick.
            Assert.Equal((112, 5, 1, 4), (tick, hit.CastId, hit.SourceId, hit.TargetId));

            // On the very tick it was fired as well.
            range = new ShootingRange();
            range.Place(3, 1_800, 0);
            range.Fire(0, default, East, Shot());
            range.World.Heroes[0].Hp = 0;
            Assert.Single(range.Step());
        }

        [Fact]
        public void Mirror_is_fair()
        {
            // Everyone shoots at everyone at once, while they walk. Swapping the teams and mirroring x must change nothing else.
            var random = new RandomStream(25, "projectile tests");
            int hits = 0;
            for (int round = 0; round < 200; round++)
            {
                var places = new Vec2[6];
                var moves = new Vec2[6];
                var aims = new Vec2[6];
                for (int seat = 0; seat < 6; seat++)
                {
                    places[seat] = new Vec2(Pick(random, 4_000), Pick(random, 4_000));
                    moves[seat] = new Vec2(Pick(random, 180), Pick(random, 180));
                    aims[seat] = new Vec2(Pick(random, 6_000), 1 + Pick(random, 6_000) * 2);
                }

                var one = Fight(places, moves, aims, round, mirrored: false);
                var two = Fight(places, moves, aims, round, mirrored: true);
                Assert.Equal(one, two);
                hits += one.Count;
            }
            Assert.True(hits > 300, $"Only {hits} hits.");
        }

        [Fact]
        public void A_restored_match_goes_on_the_same()
        {
            var range = new ShootingRange();
            for (int seat = 0; seat < 6; seat++)
            {
                range.Place(seat, seat < 3 ? -4_000 : 4_000, 1_000 * (seat % 3));
                range.Fire(seat, range.World.Heroes[seat].Position, new Vec2(seat < 3 ? 1 : -1, 0), Shot(pierces: seat % 2 == 0), seat + 1);
            }
            for (int i = 0; i < 12; i++) range.Step();
            Assert.Contains(range.World.Projectiles, p => p.HitIds.Length > 0);

            // Another stage object on a copy: nothing may be kept outside the world.
            var copy = range.World.Clone();
            var stage = new ProjectileStage();
            while (range.World.Projectiles.Length > 0)
            {
                var hits = range.Step();
                var tick = new TickData(copy, OpenTerrain.Instance);
                stage.FlyShots(copy, tick);
                copy.Tick++;
                Assert.Equal(hits, tick.Hits);
                Assert.Equal(TestWorlds.Checksum(range.World), TestWorlds.Checksum(copy));
            }
        }

        private static int Pick(RandomStream random, int limit) => random.Next(2 * limit + 1) - limit;

        /// <summary>The hits, written down as the unmirrored side would see them.</summary>
        private static List<(int Tick, int Cast, int Source, int Target, int Time, Vec2 ToSource)> Fight(
            Vec2[] places, Vec2[] moves, Vec2[] aims, int round, bool mirrored)
        {
            int Seat(int seat) => mirrored ? (seat + 3) % 6 : seat;
            Vec2 Turn(Vec2 v) => mirrored ? new Vec2(-v.X, v.Y) : v;

            var range = new ShootingRange(new Walls(-5_000, 5_000));
            for (int seat = 0; seat < 6; seat++)
            {
                var hero = range.World.Heroes[Seat(seat)];
                hero.Position = Turn(places[seat]);
                var shot = Shot(18_000 + round * 100, 1_000, 9_000, pierces: (seat + round) % 2 == 0);
                range.Fire(hero.Seat, hero.Position, Turn(aims[seat]), shot, castId: seat + 1);
            }
            range.Finish(() =>
            {
                for (int seat = 0; seat < 6; seat++) range.World.Heroes[Seat(seat)].Position += Turn(moves[seat]);
            });
            return range.Hits.Select(h => (h.Tick, h.Hit.CastId, Seat(h.Hit.SourceId - 1), Seat(h.Hit.TargetId - 1),
                    h.Hit.Time.Numerator, Turn(h.Hit.ToSource)))
                .OrderBy(h => h.CastId).ThenBy(h => h.Item4).ToList();
        }
    }
}
