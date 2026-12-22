using Relay.Sim;

namespace Relay.Sim.Tests.Combat
{
    public class StatusTests
    {
        private static readonly Direction East = Direction.From(new Vec2(1, 0));
        private static readonly Direction West = Direction.From(new Vec2(-1, 0));

        private static HitStatus Slow(int bp, int ticks) => new HitStatus(StatusKind.Slow, bp, ticks);
        private static HitStatus Root(int ticks) => new HitStatus(StatusKind.Root, 0, ticks);
        private static HitStatus Stun(int ticks) => new HitStatus(StatusKind.Stun, 0, ticks);

        [Fact]
        public void Section_05_rules()
        {
            // Speed 5500. The strongest slow counts, and when it ends the weaker one is still there.
            var duel = new Duel(tick: 100);
            duel.HitAt(100, duel.Hit(1, castId: 50, status: Slow(2_000, 30)));
            duel.HitAt(100, duel.Hit(1, castId: 51, status: Slow(3_000, 10)));
            Assert.Equal(5500, HeroEffects.WalkingSpeed(duel.Hero));
            Assert.Equal(3850, HeroEffects.WalkingSpeed(duel.Until(101).Hero));
            duel.Until(110); // what ends on 110 goes when that tick is worked out
            Assert.Equal(2, duel.Hero.Statuses.Length);
            Assert.Equal(4400, HeroEffects.WalkingSpeed(duel.Until(111).Hero));
            Assert.Equal(4400, HeroEffects.WalkingSpeed(duel.Until(130).Hero));
            Assert.Equal(5500, HeroEffects.WalkingSpeed(duel.Until(131).Hero));

            // The other way round: a weaker slow that comes later changes nothing until the stronger one ends.
            duel.HitAt(131, duel.Hit(1, castId: 52, status: Slow(3_000, 4)));
            duel.HitAt(132, duel.Hit(1, castId: 53, status: Slow(2_000, 6)));
            Assert.Equal(3850, HeroEffects.WalkingSpeed(duel.Until(133).Hero));
            Assert.Equal(2, duel.Hero.Statuses.Length);
            Assert.Equal(4400, HeroEffects.WalkingSpeed(duel.Until(136).Hero));
            Assert.Equal(5500, HeroEffects.WalkingSpeed(duel.Until(139).Hero));

            // Never below half, but a root or a stun is no speed at all. All three end on the same tick.
            duel.HitAt(140, duel.Hit(1, castId: 60, status: Slow(9_000, 20)));
            Assert.Equal(2750, HeroEffects.WalkingSpeed(duel.Until(141).Hero));
            duel.HitAt(145, duel.Hit(1, castId: 61, status: Root(15)));
            duel.HitAt(146, duel.Hit(1, castId: 62, status: Stun(14)));
            Assert.Equal(0, HeroEffects.WalkingSpeed(duel.Until(146).Hero));
            duel.Until(160);
            Assert.Equal(new[] { StatusKind.Slow, StatusKind.Root, StatusKind.Stun }, duel.Hero.Statuses.Select(s => s.Kind));
            duel.Until(161);
            Assert.Empty(duel.Hero.Statuses);
            Assert.Equal(5500, HeroEffects.WalkingSpeed(duel.Hero));

            // A push happens in full on the tick of the hit.
            duel.HitAt(161, duel.Hit(1, castId: 63, push: new HitPush(West, 2500)));
            Assert.Equal(new Vec2(-2500, 0), duel.Until(162).Hero.Position);
        }

        [Fact]
        public void Half_of_an_odd_speed_rounds_up()
        {
            var world = new WorldState(1, Enumerable.Repeat(new HeroDef(1200, 5501, 500, HeroDef.Jinwoo.Basic), 6).ToArray());
            world.Heroes[0].Statuses = new[] { new Status(StatusKind.Slow, 4, 10_000, 9) };
            Assert.Equal(2751, HeroEffects.WalkingSpeed(world.Heroes[0]));
        }

        [Fact]
        public void The_same_one_again_only_moves_its_end_later()
        {
            var duel = new Duel(tick: 100);
            duel.HitAt(100, duel.Hit(1, status: Slow(2_500, 30)));
            duel.HitAt(105, duel.Hit(1, status: Slow(2_500, 10)));
            duel.Until(106);
            Assert.Equal(new[] { new Status(StatusKind.Slow, duel.Enemy.EntityId, 2_500, 130) }, duel.Hero.Statuses);

            duel.HitAt(110, duel.Hit(1, status: Slow(2_500, 30)));
            duel.Until(111);
            Assert.Equal(new[] { new Status(StatusKind.Slow, duel.Enemy.EntityId, 2_500, 140) }, duel.Hero.Statuses);

            // Another amount, kind or source is another status.
            duel.HitAt(111, duel.Hit(1, castId: 51, status: Slow(2_000, 30)));
            duel.HitAt(111, duel.Hit(1, castId: 52, status: Root(30)));
            duel.HitAt(111, new PendingHit(53, 5, duel.Hero.EntityId, 1, status: Slow(2_500, 30)));
            duel.Until(112);
            Assert.Equal(new[] { (StatusKind.Slow, 4, 2_500, 140), (StatusKind.Slow, 4, 2_000, 141), (StatusKind.Root, 4, 0, 141), (StatusKind.Slow, 5, 2_500, 141) },
                duel.Hero.Statuses.Select(s => (s.Kind, s.SourceId, s.AmountBp, s.EndTick)));
            Assert.Equal(new[] { 1, 1, 1, 1, 2, 1 }, duel.Events.Where(e => e.Kind == SimEventKind.StatusApplied).Select(e => e.Amount));
        }

        [Fact]
        public void A_shield_does_not_keep_a_status_or_a_push_out()
        {
            var duel = new Duel(tick: 100);
            HeroEffects.GiveShield(duel.World, new TickData(), duel.Hero, 1, 1, 100, 60);
            duel.HitAt(100, duel.Hit(50, status: Stun(15), push: new HitPush(West, 1000)));
            duel.Until(101);
            Assert.True(duel.Hero.Has(StatusKind.Stun));
            Assert.Equal((1200, new Vec2(-1000, 0)), (duel.Hero.Hp, duel.Hero.Position));
        }

        [Fact]
        public void A_stun_cancels_a_windup_and_the_attack_starts_again_after_it()
        {
            var duel = new Duel(tick: 100);
            Duel.Attack(duel.Hero, duel.Enemy);
            duel.HitAt(105, duel.Hit(1, status: Stun(15))); // the punch would land on 106
            duel.Until(107);
            Assert.Null(duel.Hero.Windup);
            Assert.Equal(0, duel.Hero.AttackReadyTick);
            Assert.Equal((OrderKind.Attack, duel.Enemy.EntityId), (duel.Hero.Order, duel.Hero.OrderTargetId));
            Assert.Equal(106, duel.Events.Single(e => e.Kind == SimEventKind.AttackCancelled).Tick);

            duel.Until(130);
            Assert.Equal(new[] { 100, 120 }, duel.Events.Where(e => e.Kind == SimEventKind.AttackStarted).Select(e => e.Tick));
            Assert.Equal(126, duel.Events.Single(e => e.Kind == SimEventKind.Damage && e.TargetId == duel.Enemy.EntityId).Tick);
        }

        [Fact]
        public void A_stun_on_the_tick_of_the_release_is_too_late()
        {
            var duel = new Duel(tick: 100);
            Duel.Attack(duel.Hero, duel.Enemy);
            duel.HitAt(106, duel.Hit(1, castId: 0, status: Stun(15)));
            duel.Until(107);
            Assert.Equal(1100, duel.Enemy.Hp);
        }

        [Fact]
        public void The_stunned_and_the_casting_keep_order_and_goal()
        {
            foreach (bool stunned in new[] { true, false })
            {
                var arena = new Arena();
                if (stunned) arena.Hero.Statuses = new[] { new Status(StatusKind.Stun, 4, 0, 500) };
                else arena.Hero.Cast = new ActiveCast(5, AbilitySlot.R, 100, East); // Q lets him follow (ruling R33)
                Arena.OrderAttack(arena.Hero, arena.Enemy.EntityId);
                var goal = new Vec2(7, 7);
                arena.Hero.MoveGoal = goal;
                arena.Enemy.Hp = 0; // not even a dead target ends the order now

                arena.StepUntil(110);

                Assert.Equal((OrderKind.Attack, arena.Enemy.EntityId, goal), (arena.Hero.Order, arena.Hero.OrderTargetId, arena.Hero.MoveGoal!.Value));
                Assert.Empty(arena.Events);
            }
        }

        [Fact]
        public void The_rooted_and_the_slowed_still_attack()
        {
            var duel = new Duel(tick: 100);
            duel.HitAt(100, duel.Hit(1, castId: 50, status: Root(60)));
            duel.HitAt(100, duel.Hit(1, castId: 51, status: Slow(5_000, 60)));
            duel.BasicAt(110, duel.Hero, duel.Enemy);
            duel.Until(111);
            Assert.Equal(1100, duel.Enemy.Hp);
        }

        [Fact]
        public void A_push_stops_at_the_map_edge()
        {
            var duel = new Duel(tick: 100);
            duel.Hero.Position = new Vec2(-71_000, 3_000);
            duel.HitAt(100, duel.Hit(1, castId: 50, push: new HitPush(West, 2_500)));
            duel.Until(101);
            Assert.Equal(3_000, duel.Hero.Position.Y);
            Assert.InRange(duel.Hero.Position.X, -72_000, -71_999);

            // On the edge already: it stays.
            duel.Hero.Position = new Vec2(-72_000, 3_000);
            duel.HitAt(101, duel.Hit(1, castId: 51, push: new HitPush(West, 2_500)));
            Assert.Equal(new Vec2(-72_000, 3_000), duel.Until(102).Hero.Position);
        }

        [Fact]
        public void A_push_into_another_hero_is_sorted_out_by_the_next_move()
        {
            var duel = new Duel(tick: 100);
            var ally = duel.World.Heroes[1];
            ally.Position = new Vec2(-1_400, 0);
            duel.HitAt(100, duel.Hit(1, push: new HitPush(West, 1_000)));
            duel.Until(101);
            Assert.Equal((new Vec2(-1_000, 0), new Vec2(-1_400, 0)), (duel.Hero.Position, ally.Position));
            duel.Until(102);
            Assert.Equal((new Vec2(-700, 0), new Vec2(-1_700, 0)), (duel.Hero.Position, ally.Position));
        }

        [Fact]
        public void A_push_stops_the_dash_and_nothing_else_of_the_cast()
        {
            var duel = new Duel(tick: 100);
            duel.Hero.Cast = new ActiveCast(5, AbilitySlot.R, 95, East);
            duel.HitAt(100, duel.Hit(1, castId: 50, status: Root(5)));
            duel.Until(101);
            Assert.Equal(new ActiveCast(5, AbilitySlot.R, 95, East), duel.Hero.Cast); // a root is up to the casting stage
            duel.HitAt(101, duel.Hit(1, castId: 51, push: new HitPush(West, 300)));
            duel.Until(102);
            Assert.Equal(new ActiveCast(5, AbilitySlot.R, 95, East, dashStopped: true), duel.Hero.Cast);
        }
    }
}
