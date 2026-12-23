using Relay.Sim;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Combat
{
    /// <summary>
    /// A match from tick 0 on the real loop, with gates, cores, camps and the minions a test puts in. Units stand still, and what
    /// they do to heroes comes from the test (<see cref="Units"/>). On open ground unless there is a map. Nobody is in the middle.
    /// </summary>
    internal sealed class UnitBattle
    {
        private readonly Simulation _simulation;
        private readonly List<StampedCommand> _next = new List<StampedCommand>();
        private int _sequence;

        public UnitBattle(MatchMap? map = null, HeroDef? hero = null, ICombatStage? combat = null)
        {
            var world = new WorldState(7, Enumerable.Repeat(hero ?? TestWorlds.Fighter(), 6).ToArray());
            var idle = new IdleStages(); // no gold, ranks or end gets in the way
            _simulation = new Simulation(world, new StageSet { Lanes = Units, Camps = Units, Economy = idle, Ending = idle, Combat = combat ?? new CombatStage() }, map, TestField.Crossroads);
        }

        public StandingUnits Units { get; } = new StandingUnits();
        public WorldState World => _simulation.World;
        public List<SimEvent> Events { get; } = new List<SimEvent>();
        public List<UnitDeath> Deaths { get; } = new List<UnitDeath>();
        public List<MatchEvent> Announcements { get; } = new List<MatchEvent>();

        /// <summary>Every kind, victim, tick and amount of the events that change something.</summary>
        public (SimEventKind Kind, int Target, int Tick, int Amount)[] Hits => Events
            .Where(e => e.Kind is SimEventKind.Damage or SimEventKind.Blocked or SimEventKind.ShieldDamaged or SimEventKind.Miss)
            .Select(e => (e.Kind, e.TargetId, e.Tick, e.Amount)).ToArray();

        public UnitBattle Place(int seat, int x, int y)
        {
            World.Heroes[seat].Position = new Vec2(x, y);
            return this;
        }

        public int Minion(Team team, int x, int y, UnitKind kind = UnitKind.MeleeMinion) =>
            World.SpawnMinion(kind, team, SmithLane.Upper, new Vec2(x, y), Direction.From(new Vec2(1, 0)));

        public int HpOf(int id) => World.TryFind(id, out var unit) ? unit.Hp : 0;

        public UnitBattle Send(int seat, Verb verb, int target = EntityIds.None, int x = 0, int y = 0)
        {
            _next.Add(new StampedCommand(World.Tick, new Command(seat, ++_sequence, 0, verb, target, x, y)));
            return this;
        }

        /// <summary>Works out every tick before this one.</summary>
        public UnitBattle Until(int tick)
        {
            while (World.Tick < tick)
            {
                var done = _simulation.Step(_next.ToArray());
                _next.Clear();
                Events.AddRange(done.Events);
                Deaths.AddRange(done.Deaths);
                Announcements.AddRange(done.Announcements);
            }
            return this;
        }
    }
}
