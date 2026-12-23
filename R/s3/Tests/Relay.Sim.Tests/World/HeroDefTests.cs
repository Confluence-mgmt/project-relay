using Relay.Sim;

namespace Relay.Sim.Tests.World
{
    public class HeroDefTests
    {
        [Fact]
        public void Jinwoo_matches_section_11()
        {
            var jinwoo = HeroDef.Jinwoo;
            Assert.Equal(1200, jinwoo.MaxHp);
            Assert.Equal(5500, jinwoo.SpeedMmPerSec);
            Assert.Equal(500, jinwoo.RadiusMm);
            Assert.Equal(100, jinwoo.Basic.Damage);
            Assert.Equal(2000, jinwoo.Basic.RangeMm);
            Assert.Equal(30, jinwoo.Basic.PeriodTicks);
            Assert.Equal(6, jinwoo.Basic.WindupTicks);
            Assert.Equal(0, jinwoo.Basic.ProjectileSpeedMmPerSec);
        }

        [Fact]
        public void Impossible_values_are_refused()
        {
            var basic = HeroDef.Jinwoo.Basic;
            Assert.Throws<ArgumentOutOfRangeException>(() => new HeroDef(0, 5500, 500, basic));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HeroDef(1200, -1, 500, basic));
            Assert.Throws<ArgumentOutOfRangeException>(() => new HeroDef(1200, 5500, 0, basic));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BasicAttackDef(0, 2000, 30, 6, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BasicAttackDef(100, 0, 30, 6, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BasicAttackDef(100, 2000, 6, 6, 0)); // the hit must come before the next start
            Assert.Throws<ArgumentOutOfRangeException>(() => new BasicAttackDef(100, 2000, 30, -1, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BasicAttackDef(100, 2000, 30, 6, -1));
        }
    }
}
