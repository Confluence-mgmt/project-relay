using Relay.Sim;

namespace Relay.Sim.Tests.World
{
    public class WorldStateTests
    {
        [Fact]
        public void Six_seats_in_fixed_order()
        {
            var world = TestWorlds.New(seed: 99);

            Assert.Equal(0, world.Tick);
            Assert.Equal(99UL, world.Seed);
            Assert.Equal(6, world.Seats.Length);
            Assert.Equal(new[] { 1, 2, 3, 4, 5, 6 }, world.Heroes.Select(h => h.EntityId));
            Assert.Equal(new[] { 0, 1, 2, 3, 4, 5 }, world.Heroes.Select(h => h.Seat));
            Assert.Equal(new[] { Team.Blue, Team.Blue, Team.Blue, Team.Red, Team.Red, Team.Red }, world.Heroes.Select(h => h.Team));

            // SPEC section 06: solo, jungle, carry. Red mirrors x.
            Assert.Equal(new[]
            {
                new Vec2(-68_000, 2_000), new Vec2(-68_000, 0), new Vec2(-68_000, -2_000),
                new Vec2(68_000, 2_000), new Vec2(68_000, 0), new Vec2(68_000, -2_000),
            }, world.Heroes.Select(h => h.Position));

            // Both teams look at the middle of the map.
            var east = Direction.From(new Vec2(1, 0));
            Assert.Equal(new[] { east, east, east, -east, -east, -east }, world.Heroes.Select(h => h.Facing));

            Assert.All(world.Heroes, h =>
            {
                Assert.Equal(1200, h.Hp);
                Assert.True(h.IsAlive);
                Assert.Equal(OrderKind.None, h.Order);
                Assert.Null(h.MoveGoal);
                Assert.Null(h.Windup);
            });
        }

        [Fact]
        public void A_match_needs_six_heroes()
        {
            var five = Enumerable.Repeat(HeroDef.Jinwoo, 5).ToArray();
            Assert.Throws<ArgumentException>(() => new WorldState(1, five));
        }

        [Fact]
        public void Heroes_are_found_by_entity_id()
        {
            var world = TestWorlds.New();
            Assert.Same(world.Heroes[3], world.FindHero(4));
            Assert.Null(world.FindHero(EntityIds.None));
            Assert.Null(world.FindHero(7));
            Assert.Null(world.FindHero(-1));
        }

        [Fact]
        public void No_hp_means_dead()
        {
            var hero = TestWorlds.New().Heroes[0];
            hero.Hp = 1;
            Assert.True(hero.IsAlive);
            hero.Hp = 0;
            Assert.False(hero.IsAlive);
        }

        [Fact]
        public void Every_field_changes_the_checksum()
        {
            foreach (var world in new[] { TestWorlds.New(), TestWorlds.Busy() })
            {
                var tried = new List<string>();
                var missed = StateFields.NotInChecksum(world, () => TestWorlds.Checksum(world), tried);

                Assert.True(missed.Count == 0, "Not in WriteTo: " + string.Join(", ", missed));
                // Proof that the search reached every depth.
                Assert.Contains("WorldState.Seed", tried);
                Assert.Contains("WorldState.Seats[5].LastSequence", tried);
                Assert.Contains("WorldState.Heroes[5].MoveRemainder.Y", tried);
                Assert.Contains("WorldState.Heroes[0].MoveGoal.X", tried);
                Assert.Contains("WorldState.Heroes[0].Windup.StartTick", tried);
                Assert.Contains("WorldState.Heroes[0].Def.Basic.WindupTicks", tried);
            }
        }

        private sealed class Forgetful
        {
            public int Hashed { get; set; }
            public Vec2? Forgotten { get; set; }
        }

        [Fact]
        public void The_checksum_test_catches_a_forgotten_field()
        {
            var state = new Forgetful();
            var missed = StateFields.NotInChecksum(state, () =>
            {
                var hasher = new StateHasher();
                hasher.Add(state.Hashed);
                return hasher.Checksum;
            }, new List<string>());

            Assert.Equal(new[] { "Forgetful.Forgotten", "Forgetful.Forgotten.X", "Forgetful.Forgotten.Y" }, missed);
        }

        [Fact]
        public void Clone_is_independent()
        {
            var world = TestWorlds.Busy();
            var clone = world.Clone();

            // Same content. The checksum covers every field, so nothing was left behind.
            Assert.Equal(TestWorlds.Checksum(world), TestWorlds.Checksum(clone));

            // Hero definitions never change, so both may point at the same one. Nothing else is shared.
            var shared = StateFields.References(world);
            shared.IntersectWith(StateFields.References(clone));
            Assert.All(shared, o => Assert.True(StateFields.IsImmutable(o), $"The clone shares a {o.GetType().Name}"));

            var before = TestWorlds.Checksum(world);
            clone.Tick++;
            clone.TakeCastId();
            clone.Heroes[0].Hp = 1;
            clone.Heroes[1].MoveGoal = null;
            clone.Seats[2].LastSequence++;
            clone.Heroes[3] = clone.Heroes[4];
            Assert.Equal(before, TestWorlds.Checksum(world));
            Assert.NotEqual(before, TestWorlds.Checksum(clone));
        }
    }
}
