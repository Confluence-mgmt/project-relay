using Relay.Sim;

namespace Relay.Sim.Tests.Combat
{
    // 1200 HP, so all shields together hold at most 360.
    public class ShieldTests
    {
        private static TickData Give(Duel duel, int amount, int ticks)
        {
            var tick = new TickData();
            HeroEffects.GiveShield(duel.World, tick, duel.Hero, castId: 9, sourceId: 2, amount, ticks);
            return tick;
        }

        [Fact]
        public void Oldest_first_and_capped()
        {
            var duel = new Duel(tick: 100);
            Give(duel, 100, 60);
            Give(duel, 50, 20);
            var last = Give(duel, 1000, 40); // only 210 still fit
            Assert.Equal(new[] { new Shield(50, 120), new Shield(210, 140), new Shield(100, 160) }, duel.Hero.Shields);
            var gained = Assert.Single(last.Events);
            Assert.Equal((SimEventKind.ShieldGained, 9, 2, duel.Hero.EntityId, 210), (gained.Kind, gained.CastId, gained.SourceId, gained.TargetId, gained.Amount));

            // Full: nothing more goes in, and nothing is said.
            Assert.Empty(Give(duel, 1, 500).Events);
            Assert.Equal(3, duel.Hero.Shields.Length);

            // The first to end breaks first, the next one part-way.
            duel.HitAt(100, duel.Hit(80));
            duel.Until(101);
            Assert.Equal(new[] { new Shield(180, 140), new Shield(100, 160) }, duel.Hero.Shields);
            Assert.Equal((1200, (SimEventKind.ShieldDamaged, 80)), (duel.Hero.Hp, duel.On(duel.Hero).Single()));

            // What broke makes room again.
            Give(duel, 1000, 100);
            Assert.Equal(360, duel.Hero.Shields.Sum(s => s.Amount));

            // More than all of them: the rest goes to HP.
            duel.HitAt(101, duel.Hit(400));
            duel.Until(102);
            Assert.Empty(duel.Hero.Shields);
            Assert.Equal(1160, duel.Hero.Hp);
            Assert.Equal(new[] { (SimEventKind.ShieldDamaged, 80), (SimEventKind.ShieldDamaged, 360), (SimEventKind.Damage, 40) }, duel.On(duel.Hero));
        }

        [Fact]
        public void With_equal_ends_the_older_one_is_first()
        {
            var duel = new Duel(tick: 100);
            Give(duel, 30, 20);
            Give(duel, 40, 20);
            Give(duel, 50, 10);
            Assert.Equal(new[] { new Shield(50, 110), new Shield(30, 120), new Shield(40, 120) }, duel.Hero.Shields);
        }

        [Theory]
        [InlineData(119, 1200)]
        [InlineData(120, 1190)]
        public void Protects_up_to_its_last_tick(int hitTick, int hp)
        {
            var duel = new Duel(tick: 100);
            Give(duel, 50, 20);
            duel.HitAt(hitTick, duel.Hit(10));
            duel.Until(hitTick + 1);
            Assert.Equal(hp, duel.Hero.Hp);
        }

        [Fact]
        public void A_hit_of_exactly_the_shield_costs_no_hp()
        {
            var duel = new Duel(tick: 100);
            Give(duel, 50, 20);
            duel.HitAt(100, duel.Hit(50));
            duel.Until(101);
            Assert.Empty(duel.Hero.Shields);
            Assert.Equal(new[] { (SimEventKind.ShieldDamaged, 50) }, duel.On(duel.Hero));
        }

        [Fact]
        public void The_limit_rounds_down_and_holds_for_any_max_hp()
        {
            var duel = new Duel(tick: 100);
            foreach (int maxHp in new[] { 1, 3, 4, 1201, int.MaxValue })
            {
                var world = new WorldState(1, Enumerable.Repeat(new HeroDef(maxHp, 5000, 500, HeroDef.Jinwoo.Basic), 6).ToArray());
                HeroEffects.GiveShield(world, new TickData(), world.Heroes[0], 1, 1, int.MaxValue, 10);
                HeroEffects.GiveShield(world, new TickData(), world.Heroes[0], 1, 1, int.MaxValue, 5);
                Assert.Equal((int)(maxHp * 3L / 10), world.Heroes[0].Shields.Sum(s => s.Amount));
            }
        }

        [Fact]
        public void The_dead_get_none_and_nonsense_is_refused()
        {
            var duel = new Duel(tick: 100);
            Assert.Throws<ArgumentOutOfRangeException>(() => Give(duel, 0, 10));
            Assert.Throws<ArgumentOutOfRangeException>(() => Give(duel, 10, 0));
            duel.Hero.Hp = 0;
            Assert.Empty(Give(duel, 100, 10).Events);
            Assert.Empty(duel.Hero.Shields);
        }
    }
}
