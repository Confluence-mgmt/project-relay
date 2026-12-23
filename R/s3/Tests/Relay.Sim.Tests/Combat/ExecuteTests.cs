using Relay.Sim;

namespace Relay.Sim.Tests.Combat
{
    // 15% of 1200 is 180.
    public class ExecuteTests
    {
        private const int Below = 1_500;

        [Theory]
        [InlineData(480, 180, false)]
        [InlineData(479, 179, true)]
        [InlineData(301, 1, true)]
        public void Only_strictly_below_the_threshold(int hpBefore, int hpLeft, bool executed)
        {
            var duel = new Duel(tick: 100);
            duel.Hero.Hp = hpBefore;
            duel.HitAt(100, duel.Hit(300, executeBelowBp: Below));
            duel.Until(101);

            Assert.Equal(executed ? 0 : hpLeft, duel.Hero.Hp);
            var expected = new List<(SimEventKind, int, SimEventFlags)> { (SimEventKind.Damage, 300, SimEventFlags.None) };
            if (executed) expected.Add((SimEventKind.Executed, hpLeft, SimEventFlags.Lethal));
            Assert.Equal(expected, duel.Events.Select(e => (e.Kind, e.Amount, e.Flags)));
        }

        [Fact]
        public void A_hit_that_kills_by_itself_is_no_execute_and_does_nothing_more()
        {
            var duel = new Duel(tick: 100);
            duel.Hero.Hp = 300;
            var push = new HitPush(Direction.From(new Vec2(-1, 0)), 500);
            duel.HitAt(100, duel.Hit(300, castId: 50, executeBelowBp: Below, status: new HitStatus(StatusKind.Stun, 0, 20), push: push));
            duel.HitAt(100, duel.Hit(300, castId: 51));
            duel.Until(101);
            Assert.Equal(new[] { (SimEventKind.Damage, 300, SimEventFlags.Lethal) }, duel.Events.Select(e => (e.Kind, e.Amount, e.Flags)));
            Assert.Empty(duel.Hero.Statuses);
            Assert.Equal(new Vec2(0, 0), duel.Hero.Position);
        }

        [Fact]
        public void The_executed_get_no_status_and_no_push()
        {
            var duel = new Duel(tick: 100);
            duel.Hero.Hp = 200;
            var push = new HitPush(Direction.From(new Vec2(-1, 0)), 500);
            duel.HitAt(100, duel.Hit(100, executeBelowBp: Below, status: new HitStatus(StatusKind.Root, 0, 20), push: push));
            duel.Until(101);
            Assert.Equal((0, new Vec2(0, 0)), (duel.Hero.Hp, duel.Hero.Position));
            Assert.Empty(duel.Hero.Statuses);
            Assert.Single(duel.Events, e => e.Flags == SimEventFlags.Lethal);
        }

        [Theory]
        [InlineData(100, false)] // the shield takes all of it: no HP lost, no execute
        [InlineData(101, true)]
        public void It_needs_lost_hp(int damage, bool executed)
        {
            var duel = new Duel(tick: 100);
            duel.Hero.Hp = 50;
            HeroEffects.GiveShield(duel.World, new TickData(), duel.Hero, 1, 1, 100, 60);
            duel.HitAt(100, duel.Hit(damage, executeBelowBp: Below));
            duel.Until(101);
            Assert.Equal(executed ? 0 : 50, duel.Hero.Hp);
        }
    }
}
