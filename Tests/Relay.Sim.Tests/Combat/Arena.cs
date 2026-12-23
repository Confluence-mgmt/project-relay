using Relay.Sim;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Combat
{
    /// <summary>
    /// A match with only the combat stage in it. Orders and positions are set by hand, the way the movement stage
    /// would leave them. A tick is worked out in the order of Stages.cs, close included.
    /// </summary>
    internal sealed class Arena
    {
        private readonly ICombatStage _combat = new CombatStage();

        /// <summary>Blue, at zero. Everyone not named here is far away.</summary>
        public HeroState Hero => World.Heroes[0];

        /// <summary>Red, one metre east of <see cref="Hero"/>.</summary>
        public HeroState Enemy => World.Heroes[3];

        public WorldState World { get; }

        /// <summary>Every event of every tick so far.</summary>
        public List<SimEvent> Events { get; } = new List<SimEvent>();

        public Arena(WorldState? world = null)
        {
            World = world ?? TestWorlds.New();
            World.Tick = 100;
            Hero.Position = new Vec2(0, 0);
            Enemy.Position = new Vec2(1000, 0);
        }

        public static void OrderAttack(HeroState hero, int targetId) => Order(hero, OrderKind.Attack, targetId, null);
        public static void OrderStop(HeroState hero) => Order(hero, OrderKind.None, EntityIds.None, null);
        public static void OrderMove(HeroState hero, Vec2 goal) => Order(hero, OrderKind.Move, EntityIds.None, goal);

        /// <summary>Works out one tick. <paramref name="move"/> runs where movement would.</summary>
        public TickData Step(Action? move = null)
        {
            var tick = new TickData();
            _combat.UpdateAttacks(World, tick);
            move?.Invoke();
            _combat.ReleaseAttacks(World, tick);
            _combat.ResolveHits(World, tick);
            foreach (var hero in World.Heroes.Where(h => !h.IsAlive))
            {
                OrderStop(hero);
                hero.Windup = null;
            }
            Events.AddRange(tick.Events);
            World.Tick++;
            return tick;
        }

        /// <summary>Works out every tick before this one, so that the next step is this one.</summary>
        public void StepUntil(int tick)
        {
            while (World.Tick < tick) Step();
        }

        public int[] TicksOf(SimEventKind kind) => Events.Where(e => e.Kind == kind).Select(e => e.Tick).ToArray();

        private static void Order(HeroState hero, OrderKind kind, int targetId, Vec2? goal)
        {
            hero.Order = kind;
            hero.OrderTargetId = targetId;
            hero.MoveGoal = goal;
        }
    }
}
