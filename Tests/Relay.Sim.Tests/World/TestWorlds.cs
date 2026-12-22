using Relay.Sim;

namespace Relay.Sim.Tests.World
{
    internal static class TestWorlds
    {
        /// <summary>A match at its start. Each hero has its own definition, so a test may change one by reflection.</summary>
        public static WorldState New(ulong seed = 7) =>
            new WorldState(seed, Enumerable.Range(0, WorldState.SeatCount).Select(_ => NewJinwoo()).ToArray());

        /// <summary>Mid-match: no optional field is empty, and no value that can differ from its default is at its default.</summary>
        public static WorldState Busy()
        {
            var world = New();
            world.Tick = 120;
            world.TakeCastId();
            new TickData().AddEvent(world, SimEventKind.AttackStarted, 1, 1, 4);
            foreach (var hero in world.Heroes)
            {
                hero.Hp -= 100 + hero.Seat;
                hero.Position += new Vec2(10 + hero.Seat, 20);
                hero.MoveRemainder = new Vec2(11, -7);
                hero.Order = OrderKind.Attack;
                hero.OrderTargetId = 3;
                hero.MoveGoal = new Vec2(500, 600);
                hero.Windup = new AttackWindup(9, 3, 118);
                hero.AttackReadyTick = 148;
            }
            foreach (var seat in world.Seats)
            {
                seat.LastSequence = 40;
                seat.CommandLoad = 5;
            }
            return world;
        }

        public static ulong Checksum(WorldState world)
        {
            var hasher = new StateHasher();
            world.WriteTo(hasher);
            return hasher.Checksum;
        }

        private static HeroDef NewJinwoo() => new HeroDef(1200, 5500, 500, new BasicAttackDef(100, 2000, 30, 6, 0));
    }
}
