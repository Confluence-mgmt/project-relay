using Relay.Sim;

namespace Relay.Sim.Tests.World
{
    public class ProjectileStateTests
    {
        private static ShotDef Dragon(WorldState world) => world.Heroes[0].Def.R!.Shot!.Value;

        [Fact]
        public void Ordered_by_id()
        {
            var world = TestWorlds.New();
            Assert.Empty(world.Projectiles);
            for (int i = 0; i < 5; i++) world.FireShot(world.Heroes[5 - i], 10 + i, Dragon(world));
            Assert.Equal(new[] { 1, 2, 3, 4, 5 }, world.Projectiles.Select(p => p.Id));
            Assert.Equal(new[] { 6, 5, 4, 3, 2 }, world.Projectiles.Select(p => p.OwnerId));

            // Taking one away while looping over the array is safe, and ids are never used twice, also not in a restored match.
            var before = world.Projectiles;
            foreach (var shot in before)
            {
                if (shot.Id == 2 || shot.Id == 5) world.RemoveProjectile(shot.Id);
            }
            Assert.Equal(5, before.Length);
            world = world.Clone();
            world.FireShot(world.Heroes[0], 20, Dragon(world));
            Assert.Equal(new[] { 1, 3, 4, 6 }, world.Projectiles.Select(p => p.Id));
            Assert.Throws<ArgumentException>(() => world.RemoveProjectile(2));
        }

        [Fact]
        public void Shots_that_follow_share_the_count()
        {
            var world = TestWorlds.New();
            Assert.Empty(world.FollowingShots);
            world.FireShot(world.Heroes[0], 10, Dragon(world));
            for (int i = 0; i < 3; i++) world.FireFollowingShot(world.Heroes[i], 11 + i, 4 + i);
            world.FireShot(world.Heroes[0], 14, Dragon(world));
            Assert.Equal(new[] { 1, 5 }, world.Projectiles.Select(p => p.Id));
            Assert.Equal(new[] { (2, 1, 11, 4), (3, 2, 12, 5), (4, 3, 13, 6) },
                world.FollowingShots.Select(s => (s.Id, s.OwnerId, s.CastId, s.TargetId)));

            var before = world.FollowingShots;
            world.RemoveFollowingShot(3);
            Assert.Equal(3, before.Length);
            Assert.Equal(new[] { 2, 4 }, world.FollowingShots.Select(s => s.Id));
            Assert.Throws<ArgumentException>(() => world.RemoveFollowingShot(1)); // that one flies straight
            Assert.Throws<ArgumentException>(() => world.RemoveProjectile(2));
        }

        [Fact]
        public void Remembers_everything_from_its_release()
        {
            var world = TestWorlds.New();
            world.Tick = 127;
            var hero = world.Heroes[4];
            var aim = Direction.From(new Vec2(-3, 4));
            hero.Position = new Vec2(100, 200);
            hero.Cast = new ActiveCast(9, AbilitySlot.R, 100, aim);
            hero.DamageBuff = new DamageBuff(4_000, 130);

            var shot = world.FireShot(hero, 9, Dragon(world));
            // What happens to the owner afterwards does not matter any more.
            hero.Position = default;
            hero.DamageBuff = null;
            hero.Cast = null;
            hero.Hp = 0;

            Assert.Same(shot, Assert.Single(world.Projectiles));
            Assert.Equal((5, 9, 127), (shot.OwnerId, shot.CastId, shot.StartTick));
            Assert.Equal((new Vec2(100, 200), aim), (shot.Origin, shot.Direction));
            Assert.Equal(14_000, shot.AttackerBp);
            Assert.Equal(Team.Blue, shot.TargetTeam);
            Assert.Equal(Dragon(world), shot.Shot);
            Assert.Empty(shot.HitIds);
        }

        [Fact]
        public void Without_a_cast_it_flies_where_the_hero_faces()
        {
            var world = TestWorlds.New();
            Assert.Equal(world.Heroes[3].Facing, world.FireShot(world.Heroes[3], 1, Dragon(world)).Direction);
        }

        [Fact]
        public void Its_place_follows_from_the_tick()
        {
            var world = TestWorlds.New();
            world.Tick = 100;
            var hero = world.Heroes[0]; // looks east
            hero.Position = default;
            // 7 m/s is 233.33 mm per tick. Whole seconds come out exact, and it never flies past its range.
            var shot = world.FireShot(hero, 1, new ShotDef(0, 10, 1_000, 7_100, 7_000, false, 0));
            Assert.Equal(new[] { 0, 233, 466, 700 }, Enumerable.Range(100, 4).Select(t => shot.PositionAt(t).X));
            Assert.Equal(new Vec2(7_000, 0), shot.PositionAt(130));
            Assert.Equal(7_100, shot.DistanceAt(131));
            Assert.Equal(new Vec2(7_100, 0), shot.PositionAt(10_000));

            // A mirrored shot is always in the mirrored place.
            var slanted = Direction.From(new Vec2(3, 7));
            hero.Cast = new ActiveCast(2, AbilitySlot.R, 90, slanted);
            var east = world.FireShot(hero, 2, Dragon(world));
            hero.Cast = new ActiveCast(3, AbilitySlot.R, 90, Direction.From(new Vec2(-3, 7)));
            var west = world.FireShot(hero, 3, Dragon(world));
            for (int tick = 100; tick < 130; tick++)
                Assert.Equal(east.PositionAt(tick), new Vec2(-west.PositionAt(tick).X, west.PositionAt(tick).Y));
        }
    }
}
