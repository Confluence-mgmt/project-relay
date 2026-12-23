using Relay.Sim;

namespace Relay.Sim.Tests.Combat
{
    // Jinwoo on both sides: 1200 HP, 100 damage, range 2000 mm, period 30 ticks, windup 6 ticks.
    public class BasicAttackTests
    {
        [Fact]
        public void Windup_and_period()
        {
            var arena = new Arena();
            Arena.OrderAttack(arena.Hero, arena.Enemy.EntityId);

            arena.StepUntil(106);
            Assert.Equal(1200, arena.Enemy.Hp);
            Assert.Equal(0, arena.Hero.AttackReadyTick);

            arena.Step();
            Assert.Equal(1100, arena.Enemy.Hp);
            Assert.Null(arena.Hero.Windup);
            Assert.Equal(130, arena.Hero.AttackReadyTick);

            arena.StepUntil(137);
            Assert.Equal(new[] { 100, 130 }, arena.TicksOf(SimEventKind.AttackStarted));
            Assert.Equal(new[] { 106, 136 }, arena.TicksOf(SimEventKind.Damage));
            Assert.Equal(1000, arena.Enemy.Hp);

            // Every event of one attack carries its cast id, and the next attack has a new one.
            Assert.Equal(new[] { 1, 1, 2, 2 }, arena.Events.Select(e => e.CastId));
            var hit = arena.Events[1];
            Assert.Equal((arena.Hero.EntityId, arena.Enemy.EntityId, 100, SimEventFlags.None), (hit.SourceId, hit.TargetId, hit.Amount, hit.Flags));
        }

        [Fact]
        public void T09_cancel_before_release()
        {
            var arena = new Arena();
            Arena.OrderAttack(arena.Hero, arena.Enemy.EntityId);

            // The last moment to stop: the order is obeyed before the release of tick 106.
            arena.StepUntil(106);
            Arena.OrderStop(arena.Hero);
            arena.Step();
            Assert.Null(arena.Hero.Windup);
            Assert.Equal(0, arena.Hero.AttackReadyTick);
            Assert.Equal(1200, arena.Enemy.Hp);
            Assert.Equal(new[] { 106 }, arena.TicksOf(SimEventKind.AttackCancelled));

            // No timer, so the second attack starts at once. Moving away right after it lands takes nothing back.
            Arena.OrderAttack(arena.Hero, arena.Enemy.EntityId);
            arena.StepUntil(114);
            var goal = new Vec2(-5000, 0);
            Arena.OrderMove(arena.Hero, goal);
            arena.StepUntil(200);

            Assert.Equal(new[] { 100, 107 }, arena.TicksOf(SimEventKind.AttackStarted));
            Assert.Equal(new[] { 113 }, arena.TicksOf(SimEventKind.Damage));
            Assert.Equal(new[] { 106 }, arena.TicksOf(SimEventKind.AttackCancelled));
            Assert.Equal(1100, arena.Enemy.Hp);
            Assert.Equal(137, arena.Hero.AttackReadyTick);
            Assert.Equal(goal, arena.Hero.MoveGoal);
        }

        [Fact]
        public void Moving_cancels_and_keeps_the_new_goal()
        {
            var arena = new Arena();
            Arena.OrderAttack(arena.Hero, arena.Enemy.EntityId);
            arena.StepUntil(103);

            var goal = new Vec2(0, 5000);
            Arena.OrderMove(arena.Hero, goal);
            arena.StepUntil(120);

            Assert.Equal(new[] { 103 }, arena.TicksOf(SimEventKind.AttackCancelled));
            Assert.Empty(arena.TicksOf(SimEventKind.Damage));
            Assert.Equal((OrderKind.Move, goal), (arena.Hero.Order, arena.Hero.MoveGoal!.Value));
        }

        [Fact]
        public void Another_target_restarts_the_windup_and_the_same_one_does_not()
        {
            var arena = new Arena();
            var other = arena.World.Heroes[4];
            other.Position = new Vec2(0, 1000);
            Arena.OrderAttack(arena.Hero, arena.Enemy.EntityId);
            arena.StepUntil(102);

            // Clicking the same enemy again changes nothing.
            Arena.OrderAttack(arena.Hero, arena.Enemy.EntityId);
            arena.StepUntil(104);
            Assert.Equal(100, arena.Hero.Windup!.Value.StartTick);

            Arena.OrderAttack(arena.Hero, other.EntityId);
            arena.StepUntil(111);

            Assert.Equal(new[] { 104 }, arena.TicksOf(SimEventKind.AttackCancelled));
            Assert.Equal(new[] { 100, 104 }, arena.TicksOf(SimEventKind.AttackStarted));
            Assert.Equal((1200, 1100), (arena.Enemy.Hp, other.Hp));
            Assert.Equal(new[] { 1, 1, 2, 2 }, arena.Events.Select(e => e.CastId));
        }

        [Fact]
        public void Chases_into_range()
        {
            var arena = new Arena();
            arena.Enemy.Position = new Vec2(2001, 0);
            Arena.OrderAttack(arena.Hero, arena.Enemy.EntityId);

            arena.Step();
            Assert.Equal(arena.Enemy.Position, arena.Hero.MoveGoal);
            Assert.Null(arena.Hero.Windup);

            // The goal follows the target every tick.
            arena.Enemy.Position = new Vec2(2500, 700);
            arena.Step();
            Assert.Equal(arena.Enemy.Position, arena.Hero.MoveGoal);
            Assert.Empty(arena.Events);

            // The edge of the range is in range: stop, turn and start.
            arena.Enemy.Position = new Vec2(0, 2000);
            arena.Step();
            Assert.Null(arena.Hero.MoveGoal);
            Assert.Equal(new AttackWindup(1, arena.Enemy.EntityId, 102, 6), arena.Hero.Windup);
            Assert.Equal(Direction.From(new Vec2(0, 1)), arena.Hero.Facing);
            Assert.Equal(new[] { 102 }, arena.TicksOf(SimEventKind.AttackStarted));
        }

        [Fact]
        public void Waiting_for_the_timer_still_follows_the_target()
        {
            var arena = new Arena();
            arena.Hero.AttackReadyTick = 103;
            Arena.OrderAttack(arena.Hero, arena.Enemy.EntityId);

            arena.Step();
            Assert.Null(arena.Hero.MoveGoal);
            Assert.Null(arena.Hero.Windup);

            arena.Enemy.Position = new Vec2(3000, 0);
            arena.Step();
            Assert.Equal(arena.Enemy.Position, arena.Hero.MoveGoal);

            arena.Enemy.Position = new Vec2(1000, 0);
            arena.StepUntil(104);
            Assert.Equal(new[] { 103 }, arena.TicksOf(SimEventKind.AttackStarted));
            Assert.Null(arena.Hero.MoveGoal);
        }

        [Theory]
        [InlineData(2350, true)]
        [InlineData(2351, false)]
        public void Whiff_uses_the_period(int distanceMm, bool lands)
        {
            var arena = new Arena();
            Arena.OrderAttack(arena.Hero, arena.Enemy.EntityId);
            arena.StepUntil(106);

            // The target gets away during the movement of the release tick itself.
            arena.Step(move: () => arena.Enemy.Position = new Vec2(distanceMm, 0));

            Assert.Equal(lands ? 1100 : 1200, arena.Enemy.Hp);
            Assert.Equal(lands ? new[] { 106 } : new int[0], arena.TicksOf(SimEventKind.Damage));
            Assert.Equal(lands ? new int[0] : new[] { 106 }, arena.TicksOf(SimEventKind.Miss));
            Assert.Null(arena.Hero.Windup);
            Assert.Equal(130, arena.Hero.AttackReadyTick);

            arena.Enemy.Position = new Vec2(1000, 0);
            arena.StepUntil(131);
            Assert.Equal(new[] { 100, 130 }, arena.TicksOf(SimEventKind.AttackStarted));
        }

        [Fact]
        public void A_target_that_leaves_and_returns_during_the_windup_is_hit()
        {
            var arena = new Arena();
            Arena.OrderAttack(arena.Hero, arena.Enemy.EntityId);
            arena.Step();

            arena.Enemy.Position = new Vec2(9000, 0);
            arena.StepUntil(106);
            Assert.Equal(arena.Enemy.Position, arena.Hero.MoveGoal); // he steps after him

            arena.Enemy.Position = new Vec2(1000, 0);
            arena.Step();
            Assert.Equal(1100, arena.Enemy.Hp);
        }

        [Fact]
        public void Same_tick_trade()
        {
            var arena = new Arena();
            var late = arena.World.Heroes[1];
            late.Position = new Vec2(1000, 1000);
            arena.Hero.Hp = 100;
            arena.Enemy.Hp = 30;
            Arena.OrderAttack(arena.Hero, arena.Enemy.EntityId);
            Arena.OrderAttack(late, arena.Enemy.EntityId);
            Arena.OrderAttack(arena.Enemy, arena.Hero.EntityId);

            arena.StepUntil(107);

            Assert.Equal((0, 0), (arena.Hero.Hp, arena.Enemy.Hp));
            // The second hit on the dead enemy does nothing, and each death has one killer.
            var damage = arena.Events.Where(e => e.Kind == SimEventKind.Damage).ToArray();
            Assert.Equal(new[] { (1, 4, 30), (4, 1, 100) }, damage.Select(e => (e.SourceId, e.TargetId, e.Amount)));
            Assert.All(damage, e => Assert.Equal((106, SimEventFlags.Lethal), (e.Tick, e.Flags)));

            // The dead do nothing more, and the one still standing lets go of the dead target.
            arena.StepUntil(200);
            Assert.Equal(new[] { 100, 100, 100 }, arena.TicksOf(SimEventKind.AttackStarted));
            Assert.Equal((OrderKind.None, EntityIds.None), (late.Order, late.OrderTargetId));
        }

        [Fact]
        public void Hits_resolve_by_cast_then_target()
        {
            var arena = new Arena();
            var tick = new TickData();
            tick.Hits.Add(new PendingHit(8, 1, 4, 10));
            tick.Hits.Add(new PendingHit(7, 2, 5, 10));
            tick.Hits.Add(new PendingHit(7, 2, 4, 10));

            new CombatStage().ResolveHits(arena.World, tick);

            Assert.Equal(new[] { (7, 4), (7, 5), (8, 4) }, tick.Events.Select(e => (e.CastId, e.TargetId)));
        }

        [Theory]
        [InlineData(1)] // the hero itself
        [InlineData(2)] // a team mate
        [InlineData(EntityIds.None)]
        [InlineData(99)]
        public void Allies_are_rejected(int targetId)
        {
            var arena = new Arena();
            arena.World.Heroes[1].Position = new Vec2(500, 0);
            Arena.OrderAttack(arena.Hero, targetId);
            arena.Hero.MoveGoal = new Vec2(1, 1);

            arena.Step();
            Assert.Equal((OrderKind.None, EntityIds.None), (arena.Hero.Order, arena.Hero.OrderTargetId));
            Assert.Null(arena.Hero.MoveGoal);

            arena.StepUntil(140);
            Assert.Empty(arena.Events);
            Assert.All(arena.World.Heroes, h => Assert.Equal(1200, h.Hp));
        }

        [Fact]
        public void A_target_that_dies_during_the_windup_cancels_it()
        {
            var arena = new Arena();
            Arena.OrderAttack(arena.Hero, arena.Enemy.EntityId);
            arena.StepUntil(103);
            arena.Enemy.Hp = 0;
            arena.StepUntil(110);

            Assert.Equal(new[] { 103 }, arena.TicksOf(SimEventKind.AttackCancelled));
            Assert.Equal(0, arena.Hero.AttackReadyTick);
            Assert.Equal(OrderKind.None, arena.Hero.Order);
        }

        [Fact]
        public void On_the_same_spot_the_facing_stays()
        {
            var arena = new Arena();
            var before = arena.Hero.Facing;
            arena.Enemy.Position = arena.Hero.Position;
            Arena.OrderAttack(arena.Hero, arena.Enemy.EntityId);

            arena.StepUntil(107);
            Assert.Equal(before, arena.Hero.Facing);
            Assert.Equal(1100, arena.Enemy.Hp);
        }
    }
}
