using Relay.Sim;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Projectiles
{
    /// <summary>
    /// A match on the real tick loop with all real stages, in which the test also moves heroes by hand. Everyone has a ranged
    /// basic of 76 damage with a windup of 6 ticks. Nobody but those who are placed is near.
    /// </summary>
    internal sealed class Hunt : IMovementStage
    {
        /// <summary>The tick on which <see cref="Shoot"/> releases, when it was called at the start.</summary>
        public const int Release = 106;

        private readonly MovementStage _walking = new MovementStage();
        private readonly Simulation _simulation;
        private readonly List<(int Tick, Action Do)> _moves = new List<(int, Action)>();
        private readonly List<StampedCommand> _next = new List<StampedCommand>();
        private int _sequence;

        public Hunt(int speed, MatchMap? map = null)
        {
            var world = NewWorld(speed);
            world.Tick = 100;
            foreach (var hero in world.Heroes)
                hero.Position = map == null ? new Vec2(hero.Team == Team.Blue ? -70_000 : 70_000, 30_000 - 2_000 * hero.Seat) : new Vec2(-7_000 + 1_200 * hero.Seat, 5_200);
            _simulation = new Simulation(world, new CommandIntake(), this, new CombatStage(), map);
        }

        public static HeroDef Archer(int speed, int maxHp = 1_200)
        {
            var jinwoo = TestWorlds.JinwooWithAbilities();
            return new HeroDef(maxHp, 5_400, 500, new BasicAttackDef(76, 7_000, 26, 6, speed), jinwoo.Q, jinwoo.W, jinwoo.E, jinwoo.R);
        }

        public static WorldState NewWorld(int speed) => new WorldState(7, Enumerable.Range(0, 6).Select(_ => Archer(speed)).ToArray());

        public WorldState World => _simulation.World;

        /// <summary>Blue, the archer of most tests.</summary>
        public HeroState Archer1 => World.Heroes[0];

        /// <summary>Red, who is shot at.</summary>
        public HeroState Prey => World.Heroes[3];

        public List<SimEvent> Events { get; } = new List<SimEvent>();

        /// <summary>What became of the shots: kind, tick and amount.</summary>
        public (SimEventKind Kind, int Tick, int Amount)[] Ends => Events
            .Where(e => e.Kind is SimEventKind.Damage or SimEventKind.Blocked or SimEventKind.Miss).Select(e => (e.Kind, e.Tick, e.Amount)).ToArray();

        public Hunt Place(int seat, int x, int y)
        {
            World.Heroes[seat].Position = new Vec2(x, y);
            return this;
        }

        /// <summary>Runs on this tick after everyone has walked.</summary>
        public Hunt MoveAt(int tick, Action move)
        {
            _moves.Add((tick, move));
            return this;
        }

        public Hunt Send(int seat, Verb verb, int target = EntityIds.None, Vec2 aim = default)
        {
            _next.Add(new StampedCommand(World.Tick, new Command(seat, ++_sequence, 0, verb, target, aim.X, aim.Y)));
            return this;
        }

        /// <summary>One basic: the order to stop comes after the release.</summary>
        public Hunt Shoot(int seat = 0, int target = 4)
        {
            Send(seat, Verb.AttackTarget, target).Step();
            return this;
        }

        public TickData Step()
        {
            var tick = _simulation.Step(_next.ToArray());
            _next.Clear();
            Events.AddRange(tick.Events);
            return tick;
        }

        /// <summary>Works out every tick before this one. The archer stops after his first shot.</summary>
        public Hunt Until(int tick)
        {
            while (World.Tick < tick)
            {
                if (World.Tick == Release + 1) Send(0, Verb.Stop);
                Step();
            }
            return this;
        }

        void IMovementStage.ApplyOrders(WorldState world, TickData tick) => _walking.ApplyOrders(world, tick);

        void IMovementStage.Move(WorldState world, TickData tick)
        {
            _walking.Move(world, tick);
            foreach (var (when, move) in _moves)
                if (when == world.Tick) move();
        }
    }
}
