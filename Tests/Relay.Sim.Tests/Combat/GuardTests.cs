using Relay.Sim;

namespace Relay.Sim.Tests.Combat
{
    // The guard of SPEC section 12: 6 ticks, 60 degrees to either side, 10% per 75 blocked, at most 40%, for 210 ticks.
    public class GuardTests
    {
        private static readonly Direction East = Direction.From(new Vec2(1, 0));
        private static readonly Direction West = Direction.From(new Vec2(-1, 0));

        public static IEnumerable<object[]> T04Cases()
        {
            foreach (bool shot in new[] { false, true })
            {
                foreach (int tick in new[] { 99, 100, 101, 105, 106 })
                    yield return new object[] { shot, tick, 0, tick >= 100 && tick <= 105 };
                foreach (int degrees in new[] { 1, 59, 60, 61, 90, 180 })
                {
                    yield return new object[] { shot, 100, degrees, degrees <= 60 };
                    yield return new object[] { shot, 105, -degrees, degrees <= 60 };
                }
            }
        }

        [Theory]
        [MemberData(nameof(T04Cases))]
        public void T04_window_and_angle(bool shot, int hitTick, int degrees, bool blocked)
        {
            foreach (bool mirrored in new[] { false, true })
            {
                var duel = new Duel();
                Vec2 from = Duel.AtAngle(degrees, 1500);
                if (mirrored) from = new Vec2(-from.X, from.Y);
                duel.Enemy.Position = from;
                duel.GuardAt(100, duel.Hero, mirrored ? West : East);
                // A shot counts by the way it flies, so this one flies at the hero from there.
                if (shot) duel.HitAt(hitTick, duel.Hit(100, toSource: (-Direction.From(-from)).Offset(1000)));
                else duel.BasicAt(hitTick, duel.Enemy, duel.Hero);

                duel.Until(110);

                var expected = blocked ? SimEventKind.Blocked : SimEventKind.Damage;
                Assert.Equal(new[] { (expected, 100) }, duel.On(duel.Hero));
                Assert.Equal(hitTick, duel.Events.Single(e => e.Kind == expected).Tick);
                Assert.Equal(blocked ? 1200 : 1100, duel.Hero.Hp);
                Assert.Equal(blocked ? 1_000 : (int?)null, duel.Hero.DamageBuff?.BonusBp);
            }
        }

        [Theory]
        [InlineData(1, 0)]
        [InlineData(74, 0)]
        [InlineData(75, 1_000)]
        [InlineData(299, 3_000)]
        [InlineData(300, 4_000)]
        [InlineData(900, 4_000)]
        [InlineData(StatTable.Most, 4_000)] // more than that no hit does
        public void T05_blocked_damage_becomes_power(int blockedDamage, int bonusBp)
        {
            // The block is on tick 105, the last one of the window, and the power counts from there, not from the opening.
            foreach (var (landsOn, buffed) in new[] { (106, true), (314, true), (315, false) })
            {
                var duel = new Duel();
                duel.GuardAt(100, duel.Hero, East);
                duel.HitAt(105, duel.Hit(blockedDamage));
                duel.BasicAt(landsOn, duel.Hero, duel.Enemy);

                duel.Until(106);
                Assert.Equal(1200, duel.Hero.Hp);
                Assert.Equal(new[] { (SimEventKind.Blocked, blockedDamage) }, duel.On(duel.Hero));
                Assert.Equal(bonusBp == 0 ? (DamageBuff?)null : new DamageBuff(bonusBp, 315), duel.Hero.DamageBuff);

                duel.Until(landsOn + 1);
                Assert.Equal(new[] { (SimEventKind.Damage, buffed ? 100 + bonusBp / 100 : 100) }, duel.On(duel.Enemy));
            }
        }

        [Theory]
        [InlineData(150, 2_000)] // the new one counts, also when it is smaller
        [InlineData(74, 0)]      // too small for a step: the old one goes too
        public void A_new_block_replaces_the_old_bonus(int secondBlock, int bonusBp)
        {
            var duel = new Duel();
            duel.GuardAt(100, duel.Hero, East);
            duel.HitAt(100, duel.Hit(300));
            duel.GuardAt(200, duel.Hero, East);
            duel.HitAt(203, duel.Hit(secondBlock, castId: 51));

            duel.Until(203);
            Assert.Equal(new DamageBuff(4_000, 310), duel.Hero.DamageBuff);
            duel.Until(204);
            Assert.Equal(bonusBp == 0 ? (DamageBuff?)null : new DamageBuff(bonusBp, 413), duel.Hero.DamageBuff);
        }

        [Fact]
        public void T06_one_guard_one_hit()
        {
            // The one that arrives first is blocked, whatever the cast ids and the order in the list say.
            var early = Duel.TimeOf(gapMm: 200, stepMm: 600);
            var late = Duel.TimeOf(gapMm: 400, stepMm: 600);
            Assert.True(early < late);

            foreach (bool swapped in new[] { false, true })
            {
                var duel = new Duel();
                var hits = new[] { duel.Hit(80, castId: 60, time: late), duel.Hit(160, castId: 70, time: early) };
                if (swapped) Array.Reverse(hits);
                duel.GuardAt(100, duel.Hero, East);
                foreach (var hit in hits) duel.HitAt(102, hit);

                duel.Until(110);

                Assert.Equal(new[] { (SimEventKind.Blocked, 160), (SimEventKind.Damage, 80) }, duel.On(duel.Hero));
                Assert.Equal(new[] { 70, 60 }, duel.Events.Select(e => e.CastId));
                Assert.Equal(1120, duel.Hero.Hp);
                Assert.Equal(new DamageBuff(2_000, 312), duel.Hero.DamageBuff);
                Assert.Null(duel.Hero.Guard);
            }
        }

        [Fact]
        public void At_the_same_moment_the_older_cast_is_blocked()
        {
            var duel = new Duel();
            var time = Duel.TimeOf(200, 600);
            duel.GuardAt(100, duel.Hero, East);
            duel.HitAt(100, duel.Hit(80, castId: 61, time: time));
            duel.HitAt(100, duel.Hit(90, castId: 60, time: time));
            duel.Until(101);
            Assert.Equal(new[] { (SimEventKind.Blocked, 90), (SimEventKind.Damage, 80) }, duel.On(duel.Hero));
        }

        [Fact]
        public void A_hit_from_behind_lands_and_leaves_the_guard_open()
        {
            var duel = new Duel();
            duel.GuardAt(100, duel.Hero, East);
            duel.HitAt(101, duel.Hit(80, castId: 60, toSource: new Vec2(-1000, 0)));
            duel.HitAt(101, duel.Hit(150, castId: 61));
            duel.Until(102);
            Assert.Equal(new[] { (SimEventKind.Damage, 80), (SimEventKind.Blocked, 150) }, duel.On(duel.Hero));
        }

        [Fact]
        public void The_dead_block_nothing()
        {
            var duel = new Duel();
            duel.Hero.Hp = 10;
            duel.GuardAt(100, duel.Hero, East);
            duel.HitAt(100, duel.Hit(80, castId: 50, toSource: new Vec2(-1000, 0)));
            duel.HitAt(100, duel.Hit(300, castId: 51));
            duel.Until(101);
            var only = Assert.Single(duel.Events);
            Assert.Equal((SimEventKind.Damage, 50, 10, SimEventFlags.Lethal), (only.Kind, only.CastId, only.Amount, only.Flags));
            Assert.Null(duel.Hero.DamageBuff);
        }

        [Fact]
        public void A_block_stops_everything_that_comes_with_the_hit()
        {
            var duel = new Duel();
            duel.Hero.Hp = 10;
            duel.At(100, () => HeroEffects.GiveShield(duel.World, new TickData(), duel.Hero, 1, 1, 100, 60));
            duel.GuardAt(100, duel.Hero, East);
            duel.HitAt(100, duel.Hit(300, executeBelowBp: 1_500, status: new HitStatus(StatusKind.Stun, 0, 30), push: new HitPush(West, 2000)));

            duel.Until(101);

            Assert.Equal(new[] { (SimEventKind.Blocked, 300) }, duel.On(duel.Hero));
            Assert.Equal((10, new Vec2(0, 0)), (duel.Hero.Hp, duel.Hero.Position));
            Assert.Empty(duel.Hero.Statuses);
            Assert.Equal(new[] { new Shield(100, 160) }, duel.Hero.Shields);
        }

        [Fact]
        public void The_block_counts_what_the_hit_would_have_done()
        {
            // 220 with 40% on top is 308: enough for the whole bonus, where 220 alone gives two steps.
            var duel = new Duel();
            duel.GuardAt(100, duel.Hero, East);
            duel.HitAt(100, duel.Hit(220, attackerBp: 14_000));
            duel.Until(101);
            Assert.Equal(new[] { (SimEventKind.Blocked, 308) }, duel.On(duel.Hero));
            Assert.Equal(4_000, duel.Hero.DamageBuff!.Value.BonusBp);
        }

        [Fact]
        public void The_guard_keeps_its_facing_when_the_hero_turns()
        {
            var duel = new Duel();
            duel.GuardAt(100, duel.Hero, East);
            duel.At(101, () => duel.Hero.Facing = West);
            duel.HitAt(102, duel.Hit(75));
            duel.Until(103);
            Assert.Equal(new[] { (SimEventKind.Blocked, 75) }, duel.On(duel.Hero));
        }

        [Fact]
        public void A_hit_from_the_same_spot_is_from_the_front()
        {
            var duel = new Duel();
            duel.GuardAt(100, duel.Hero, West);
            duel.HitAt(100, duel.Hit(75, toSource: new Vec2(0, 0)));
            duel.Until(101);
            Assert.Equal(new[] { (SimEventKind.Blocked, 75) }, duel.On(duel.Hero));
        }

        [Fact]
        public void Damage_is_worked_out_with_the_bonus_at_release()
        {
            // The punch is released on the tick of the block, before it. The next one has the bonus.
            var duel = new Duel();
            duel.GuardAt(100, duel.Hero, East);
            duel.HitAt(100, duel.Hit(300));
            duel.BasicAt(100, duel.Hero, duel.Enemy);
            duel.Until(131);
            Assert.Equal(new[] { (SimEventKind.Damage, 100), (SimEventKind.Damage, 140) }, duel.On(duel.Enemy));
        }
    }
}
