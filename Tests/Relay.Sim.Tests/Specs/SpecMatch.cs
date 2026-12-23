using Relay.Sim;
using Relay.Sim.Tests.World;

namespace Relay.Sim.Tests.Specs
{
    /// <summary>
    /// A match on the real loop with real hits, casts, shots, choices and gold. Three of a kind on each side, on open ground. Everyone waits at home until a test puts him
    /// somewhere, and the clock can start late.
    /// </summary>
    internal sealed class SpecMatch
    {
        private readonly Simulation _simulation;
        private readonly Script? _late;
        private readonly StandingUnits _units = new();
        private readonly List<StampedCommand> _next = new();
        private readonly int[] _sequence = new int[WorldState.SeatCount];

        /// <param name="blue">Of seat 0, the kit with everything from the start.</param>
        /// <param name="tick">The first one to play.</param>
        public SpecMatch(HeroDef? blue = null, HeroDef? red = null, int tick = 0, bool isDuel = false)
        {
            var world = new WorldState(7, new[] { blue, blue, blue, red, red, red }.Select(d => d ?? JinwooKit.Practice).ToArray());
            // Units have to live from the first tick on. In a match that begins later nothing of them moves, and nobody may hit them.
            _late = tick > 0 ? new Script() : null;
            _simulation = new Simulation(world, Stages(), field: isDuel ? null : TestField.Crossroads);
            world.Tick = tick;
        }

        private SpecMatch(WorldState world)
        {
            _late = new Script();
            _simulation = new Simulation(world, Stages(), field: TestField.Crossroads);
            for (int seat = 0; seat < _sequence.Length; seat++) _sequence[seat] = world.Seats[seat].LastSequence;
        }

        private StageSet Stages() => _late == null ? new StageSet { Lanes = _units, Camps = _units, Ending = new IdleStages() } : new StageSet { Lanes = _late, Camps = _late, Ending = new IdleStages() };

        public WorldState World => _simulation.World;
        public List<TickData> Ticks { get; } = new();
        public TickData Last => Ticks[^1];
        public IEnumerable<SimEvent> Events => Ticks.SelectMany(t => t.Events);
        public HeroState this[int id] => World.Heroes[id - 1];

        public SpecMatch Copy() => new(World.Clone());

        public SpecMatch Put(int id, int x, int y = 0)
        {
            this[id].Position = new Vec2(x, y);
            this[id].MoveGoal = null;
            return this;
        }

        public SpecMatch Take(int id, SpecId spec, UpgradeId upgrade = UpgradeId.None)
        {
            this[id].Take(new HeroSpec(spec, upgrade), World.Tick);
            return this;
        }

        public SpecMatch Send(int id, Verb verb, int target = EntityIds.None, int x = 0, int y = 0)
        {
            _next.Add(new StampedCommand(World.Tick, new Command(id - 1, ++_sequence[id - 1], 0, verb, target, x, y)));
            return this;
        }

        /// <summary>A hit out of nowhere, by the real rules of hits. A basic unless it is a part of a button.</summary>
        public SpecMatch Hit(int tick, int source, int target, int damage, AmountId part = default, int cast = 0, HitStatus? status = null, HitPush? push = null, HitKind kind = HitKind.Physical)
        {
            void Add(TickData t) => t.Hits.Add(new PendingHit(cast == 0 ? World.TakeCastId() : cast, source, target, damage, toSource: new Vec2(1, 0), status: status, push: push, kind: kind,
                way: part == default ? HitWay.Basic : HitWay.Ability, amount: part, distanceSquared: 1));
            if (_late != null) _late.Lines.Add((tick, Add));
            else _units.At(tick, Add);
            return this;
        }

        public SpecMatch Step()
        {
            Ticks.Add(_simulation.Step(_next.ToArray()));
            _next.Clear();
            return this;
        }

        /// <summary>Works out every tick before this one.</summary>
        public SpecMatch Until(int tick)
        {
            while (World.Tick < tick) Step();
            return this;
        }

        /// <summary>The health that one hero took from another, hit by hit.</summary>
        public (int Tick, int Amount)[] Damage(int source, int target) =>
            Events.Where(e => e.Kind == SimEventKind.Damage && e.SourceId == source && e.TargetId == target).Select(e => (e.Tick, e.Amount)).ToArray();

        /// <summary>What so much before defence does to him now.</summary>
        public int On(int target, int damage, HitKind kind = HitKind.Physical, int attackerBp = 10_000) => StatFormulas.Damage(damage, attackerBp, 10_000, this[target].ResistTo(kind));

        private sealed class Script : ILaneStage, ICampStage
        {
            public List<(int Tick, Action<TickData> Do)> Lines { get; } = new();

            void ICampStage.Act(WorldState world, TickData tick)
            {
                foreach (var (when, action) in Lines)
                    if (when == world.Tick) action(tick);
            }

            void ILaneStage.SpawnWaves(WorldState world, TickData tick) { }
            void ILaneStage.Act(WorldState world, TickData tick) { }
            void ILaneStage.AfterHits(WorldState world, TickData tick) { }
            void ICampStage.AfterHits(WorldState world, TickData tick) { }
        }
    }
}
