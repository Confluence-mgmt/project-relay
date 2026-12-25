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
            Assert.Null(world.FindHero(EntityIds.FirstStructure));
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
            var start = TestWorlds.New();
            start.Place(TestField.Crossroads); // or what the stages of a full match remember would not count
            foreach (var world in new[] { start, TestWorlds.Busy() })
            {
                var tried = new List<string>();
                var empty = new List<string>();
                var missed = StateFields.NotInChecksum(world, () => TestWorlds.Checksum(world), tried, empty);
                if (world != start) TestWorlds.AssertBusy(empty);

                Assert.True(missed.Count == 0, "Not in WriteTo: " + string.Join(", ", missed));
                // Proof that the search reached every depth.
                Assert.Contains("WorldState.Seed", tried);
                Assert.Contains("WorldState.Seats[5].LastSequence", tried);
                Assert.Contains("WorldState.Heroes[5].MoveRemainder.Y", tried);
                Assert.Contains("WorldState.Heroes[0].MoveGoal.X", tried);
                Assert.Contains("WorldState.FallenGates", tried);
                Assert.Contains("WorldState.Heroes[0].RouteGoal.Y", tried);
                Assert.Contains("WorldState.Heroes[0].Windup.StartTick", tried);
                Assert.Contains("WorldState.Heroes[0].Def.Basic.WindupTicks", tried);
                Assert.Contains("WorldState.Heroes[0].Def.Q.Finisher.Damage", tried);
                Assert.Contains("WorldState.Heroes[0].Def.R.Shot.ExecuteBelowBp", tried);
                Assert.Contains("WorldState.Heroes[5].Abilities[3].NextChargeTick", tried);
                Assert.Contains("WorldState.Heroes[0].Cast.Aim.Y", tried);
                Assert.Contains("WorldState.Heroes[0].BufferedCast.Aim.Y", tried);
                Assert.Contains("WorldState.Heroes[0].Guard.EndTick", tried);
                Assert.Contains("WorldState.Heroes[0].DamageBuff.BonusBp", tried);
                Assert.Contains("WorldState.Heroes[0].BrushRevealEndTick", tried);
                if (world == start) continue;
                Assert.Contains("WorldState.Heroes[0].Route[1].Y", tried);
                Assert.Contains("WorldState.Heroes[0].Shields[1].EndTick", tried);
                Assert.Contains("WorldState.Heroes[0].Statuses[1].AmountBp", tried);
                Assert.Contains("WorldState.Projectiles[1].Shot.WidthMm", tried);
                Assert.Contains("WorldState.Projectiles[1].HitIds[0]", tried);
                Assert.Contains("WorldState.FollowingShots[1].Place.Y", tried);
                Assert.Contains("WorldState.Ramparts[1].Aim.Y", tried);
                Assert.Contains("WorldState.Minions[1].State._attack._readyTick", tried);
                Assert.Contains("WorldState.Camps[1].State._damage[0].Tick", tried);
            }
        }

        // Without a length, one more item and a changed next field could give the same bytes.
        [Fact]
        public void The_length_of_every_list_changes_the_checksum()
        {
            var world = TestWorlds.New();
            var seen = new HashSet<ulong> { TestWorlds.Checksum(world) };
            var hero = world.Heroes[0];
            hero.Route = new Vec2[1];
            Assert.True(seen.Add(TestWorlds.Checksum(world)));
            hero.Shields = new Shield[1];
            Assert.True(seen.Add(TestWorlds.Checksum(world)));
            hero.Statuses = new Status[1];
            Assert.True(seen.Add(TestWorlds.Checksum(world)));
            hero.Hastes = new SpeedBuff[1];
            Assert.True(seen.Add(TestWorlds.Checksum(world)));
            var shot = world.FireShot(hero, 1, hero.Def.R!.Shot!.Value);
            Assert.True(seen.Add(TestWorlds.Checksum(world)));
            shot.RememberHit(4);
            Assert.True(seen.Add(TestWorlds.Checksum(world)));
            world.FireFollowingShot(hero, 1, 4);
            Assert.True(seen.Add(TestWorlds.Checksum(world)));
            world.SetRamparts(new Rampart[1]);
            Assert.True(seen.Add(TestWorlds.Checksum(world)));
        }

        [Fact]
        public void Abilities_start_ready_and_nothing_else_is_on()
        {
            var hero = TestWorlds.New().Heroes[3];
            Assert.Equal(new[] { 1, 1, 2, 1 }, hero.Abilities.Select(a => a.Charges));
            Assert.All(hero.Abilities, a => Assert.Equal((0, 0), (a.NextChargeTick, a.NextCastTick)));
            Assert.Null(hero.Cast);
            Assert.Null(hero.BufferedCast);
            Assert.Null(hero.Guard);
            Assert.Null(hero.DamageBuff);
            Assert.Empty(hero.Shields);
            Assert.Empty(hero.Statuses);
            Assert.Equal(0, hero.BrushRevealEndTick);
            Assert.Equal(10_000, hero.AttackerBp);

            // One that comes with a level has no charge until then, and none on its way. With the level all of them are there.
            var late = new HeroDef(1, 1, 1, HeroDef.Jinwoo.Basic, e: new AbilityDef(9, 9, charges: 3, dash: new DashDef(0, 1, 1), fromLevel: 4));
            var locked = new WorldState(1, Enumerable.Repeat(late, 6).ToArray()).Heroes[4];
            Assert.Equal(new AbilityState(0, 0, 0), locked.Abilities[(int)AbilitySlot.E]);
            locked.RaiseTo(3);
            Assert.True(locked.Abilities[(int)AbilitySlot.E].IsLocked);
            locked.RaiseTo(5);
            Assert.Equal(new AbilityState(3, 0, 0), locked.Abilities[(int)AbilitySlot.E]);

            // A hero without abilities has no charges, so no cast can ever be ready.
            var plain = new WorldState(1, Enumerable.Repeat(HeroDef.Jinwoo, 6).ToArray()).Heroes[0];
            Assert.Equal(new[] { 0, 0, 0, 0 }, plain.Abilities.Select(a => a.Charges));
        }

        [Fact]
        public void Timed_things_end_on_their_end_tick()
        {
            var hero = TestWorlds.New().Heroes[0];
            hero.Shields = new[] { new Shield(10, 100), new Shield(20, 101), new Shield(30, 102) };
            hero.Statuses = new[] { new Status(StatusKind.Stun, 4, 0, 102), new Status(StatusKind.Slow, 4, 2_500, 101) };
            hero.Guard = new GuardWindow(101, hero.Facing);
            hero.DamageBuff = new DamageBuff(3_000, 101);

            hero.Expire(100);
            Assert.Equal(new[] { 20, 30 }, hero.Shields.Select(s => s.Amount));
            Assert.Equal(2, hero.Statuses.Length);
            Assert.NotNull(hero.Guard);
            Assert.Equal(13_000, hero.AttackerBp);
            Assert.True(hero.Has(StatusKind.Slow));
            Assert.False(hero.Has(StatusKind.Root));

            hero.Expire(101);
            Assert.Equal(30, Assert.Single(hero.Shields).Amount);
            Assert.Equal(StatusKind.Stun, Assert.Single(hero.Statuses).Kind);
            Assert.False(hero.Has(StatusKind.Slow));
            Assert.Null(hero.Guard);
            Assert.Null(hero.DamageBuff);
            Assert.Equal(10_000, hero.AttackerBp);
        }

        /// <summary>The strongest counts, and a weaker one that lasts longer is there when it ends. It does not matter which came first.</summary>
        [Fact]
        public void A_weaker_haste_waits_for_the_end_of_a_stronger_one()
        {
            SpeedBuff strong = new(2_500, 30), weak = new(1_000, 90), useless = new(900, 80), same = new(1_000, 40), best = new(3_000, 90);
            foreach (var given in new[] { new[] { strong, weak, useless, same }, new[] { same, useless, weak, strong }, new[] { useless, strong, same, weak } })
            {
                var hero = TestWorlds.New().Heroes[0];
                foreach (var haste in given) hero.GiveHaste(haste);
                Assert.Equal(new[] { strong, weak }, hero.Hastes);
                hero.Expire(29);
                Assert.Equal(strong, hero.SpeedBuff);
                hero.Expire(30);
                Assert.Equal(weak, hero.SpeedBuff);
                hero.GiveHaste(best);
                Assert.Equal(best, Assert.Single(hero.Hastes));
                hero.Expire(90);
                Assert.Null(hero.SpeedBuff);
            }
        }

        [Fact]
        public void What_stops_a_hero_from_walking()
        {
            var hero = TestWorlds.New().Heroes[0];
            Assert.True(hero.CanWalk);
            hero.Statuses = new[] { new Status(StatusKind.Slow, 4, 2_500, 9) };
            hero.Guard = new GuardWindow(6, hero.Facing);
            Assert.True(hero.CanWalk);
            hero.Cast = new ActiveCast(1, AbilitySlot.Q, 0, hero.Facing); // ruling R33
            Assert.True(hero.CanWalk);
            foreach (var slot in new[] { AbilitySlot.E, AbilitySlot.R })
            {
                hero.Cast = new ActiveCast(1, slot, 0, hero.Facing);
                Assert.False(hero.CanWalk);
            }
            hero.Cast = null;
            foreach (var kind in new[] { StatusKind.Root, StatusKind.Stun })
            {
                hero.Statuses = new[] { new Status(kind, 4, 0, 9) };
                Assert.False(hero.CanWalk);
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
            // Neither does a CampState: every call on it makes a new one.
            var campStates = world.Camps.SelectMany(c => StateFields.References(c.State)).ToHashSet(ReferenceEqualityComparer.Instance);
            // And a ChoiceState never writes into the list it has.
            Assert.All(shared.Where(o => !campStates.Contains(o) && !(o is SeatChoices[])), o => Assert.True(StateFields.IsImmutable(o), $"The clone shares a {o.GetType().Name}"));

            var before = TestWorlds.Checksum(world);
            clone.Tick++;
            clone.TakeCastId();
            clone.Heroes[0].Hp = 1;
            clone.Heroes[1].MoveGoal = null;
            clone.Seats[2].LastSequence++;
            clone.Heroes[3] = clone.Heroes[4];
            clone.Heroes[0].Abilities[2] = default;
            clone.Heroes[0].Route[0] = default;
            clone.Heroes[0].Shields[0] = default;
            clone.Heroes[0].Statuses[0] = default;
            clone.Heroes[0].Hastes[0] = default;
            clone.Projectiles[0].RememberHit(5);
            clone.Projectiles[1].HitIds[0] = 6;
            clone.RemoveProjectile(clone.Projectiles[0].Id);
            clone.RemoveFollowingShot(clone.FollowingShots[0].Id);
            clone.Minions[0].Place = default;
            clone.Structures[0].CastId = 0;
            clone.Camps[0].CastId = 0;
            clone.SpawnMinion(UnitKind.SiegeRam, Team.Red, SmithLane.Upper, default, clone.Heroes[0].Facing);
            Assert.Equal(before, TestWorlds.Checksum(world));
            Assert.NotEqual(before, TestWorlds.Checksum(clone));
        }
    }
}
