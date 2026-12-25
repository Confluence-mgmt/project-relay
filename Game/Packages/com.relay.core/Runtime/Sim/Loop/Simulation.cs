using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// Runs a match, one tick per <see cref="Step"/>, in the order of Stages.cs. Everything the match remembers is in
    /// <see cref="World"/>, so a new simulation on a clone of it, with the same map, continues exactly the same.
    /// </summary>
    public sealed class Simulation
    {
        /// <summary>SPEC section 05.</summary>
        public const int TicksPerSecond = 30;

        private readonly ICommandIntake _intake;
        private readonly IMovementStage _movement;
        private readonly ICombatStage _combat;
        private readonly ICastingStage _casting;
        private readonly IProjectileStage _projectiles;
        private readonly IRecallStage _recall;
        private readonly ILaneStage _lanes;
        private readonly ICampStage _camps;
        private readonly ISmithStage _smith;
        private readonly IEconomyStage _economy;
        private readonly IEndingStage _ending;
        private readonly MatchField? _field;
        private readonly ITerrain[] _terrains; // by WorldState.FallenGates. Only working memory in them ever changes
        private readonly SightMap? _sight;

        /// <summary>A match from its start.</summary>
        /// <param name="seed">The match seed.</param>
        /// <param name="heroDefs">One hero per seat, in seat order.</param>
        /// <param name="map">Without one there are no walls and no brush, only the outer edge.</param>
        public Simulation(ulong seed, IReadOnlyList<HeroDef> heroDefs, MatchMap? map = null) : this(new WorldState(seed, heroDefs), map) { }

        /// <summary>Continues from any state. The world is used as it is, not copied.</summary>
        public Simulation(WorldState world, MatchMap? map = null) : this(world, new StageSet(), map) { }

        /// <summary>With other stages for orders and attacks, for tests. Casts and shots are the real ones. A stage may not remember anything between ticks.</summary>
        public Simulation(WorldState world, ICommandIntake intake, IMovementStage movement, ICombatStage combat, MatchMap? map = null)
            : this(world, intake, movement, combat, new CastingStage(), new ProjectileStage(), map) { }

        /// <summary>With every stage chosen by the caller, for tests.</summary>
        public Simulation(WorldState world, ICommandIntake intake, IMovementStage movement, ICombatStage combat,
            ICastingStage casting, IProjectileStage projectiles, MatchMap? map = null)
            : this(world, new StageSet { Intake = intake, Movement = movement, Combat = combat, Casting = casting, Projectiles = projectiles }, map) { }

        /// <summary>
        /// With any stages, for tests of the ones that need others. A match has minions, structures, camps, gold and an end only with
        /// a field. On tick 0 its structures and camps are put on the map, unless some are there already.
        /// </summary>
        /// <param name="field">The one of the map unless told otherwise, so that a test can have one on open ground.</param>
        public Simulation(WorldState world, StageSet stages, MatchMap? map = null, MatchField? field = null)
        {
            World = world ?? throw new ArgumentNullException(nameof(world));
            if (stages == null) throw new ArgumentNullException(nameof(stages));
            _intake = stages.Intake ?? throw new ArgumentNullException(nameof(stages));
            _movement = stages.Movement ?? throw new ArgumentNullException(nameof(stages));
            _combat = stages.Combat ?? throw new ArgumentNullException(nameof(stages));
            _casting = stages.Casting ?? throw new ArgumentNullException(nameof(stages));
            _projectiles = stages.Projectiles ?? throw new ArgumentNullException(nameof(stages));
            _recall = stages.Recall ?? throw new ArgumentNullException(nameof(stages));
            _lanes = stages.Lanes ?? throw new ArgumentNullException(nameof(stages));
            _camps = stages.Camps ?? throw new ArgumentNullException(nameof(stages));
            _smith = stages.Smith ?? throw new ArgumentNullException(nameof(stages));
            _economy = stages.Economy ?? throw new ArgumentNullException(nameof(stages));
            _ending = stages.Ending ?? throw new ArgumentNullException(nameof(stages));
            _field = field ?? map?.Field;
            if (_field != null && world.Tick == 0 && world.Structures.Length + world.Camps.Length == 0) world.Place(_field);
            _terrains = map?.NewTerrains() ?? new ITerrain[] { OpenTerrain.Instance };
            _sight = map?.Sight;
            if (map == null) return;
            foreach (var hero in world.Heroes)
                if (!Terrain.FitsAlong(hero.Position, hero.Position, hero.Def.RadiusMm))
                    throw new ArgumentException($"The hero of seat {hero.Seat} stands where this map has a wall.", nameof(map));
        }

        /// <summary>The match between two steps. Change it only through <see cref="Step"/>.</summary>
        public WorldState World { get; }

        /// <summary>
        /// True: every <see cref="Step"/> gives back the same object, so that a tick leaves nothing behind for the garbage collector. Only for a caller who has
        /// taken what he needs from it before the next step.
        /// </summary>
        public bool IsTickReused
        {
            get => _work.IsTickReused;
            set => _work.IsTickReused = value;
        }

        private readonly Memory _work = new Memory();

        /// <summary>Only working memory: nothing in it matters to the next tick.</summary>
        private sealed class Memory
        {
            public bool IsTickReused;
            public TickData? Tick;
            public readonly KeptArrays<Status> Statuses = new KeptArrays<Status>();
        }

        private ITerrain Terrain => _sight == null ? _terrains[0] : _terrains[World.FallenGates];

        /// <summary>Works out tick <see cref="WorldState.Tick"/>, then moves on to the next.</summary>
        /// <param name="arrived">What came in since the last step, in any order. Empty when nothing did, the tick still runs.</param>
        /// <returns>What happened on this tick. The next step makes a new one.</returns>
        public TickData Step(IReadOnlyList<StampedCommand> arrived)
        {
            if (arrived == null) throw new ArgumentNullException(nameof(arrived));
            TickData tick;
            if (IsTickReused && _work.Tick != null) (tick = _work.Tick).Restart(World, Terrain);
            else tick = new TickData(World, Terrain, _sight, _field);
            if (IsTickReused && _work.Tick == null) (_work.Tick = tick).MakeRoom();
            tick.Terrain = RampartTerrain.On(tick.Terrain, World, tick.Sight, World.Tick);
            if (World.IsOver)
            {
                World.Tick++;
                return tick;
            }
            World.StartUnits();

            // 1. Intake
            _intake.Accept(World, arrived, tick);
            foreach (var hero in World.Heroes) hero.Expire(World.Tick, _work.Statuses);
            if (_field != null)
            {
                _economy.ReturnHeroes(World, tick);
                _economy.Trade(World, tick);
                _recall.Arrive(World, tick);
                _lanes.SpawnWaves(World, tick);
            }

            // 2. Orders and movement
            _movement.ApplyOrders(World, tick);
            _casting.StartCasts(World, tick);
            if (_field != null)
            {
                _recall.Start(World, tick);
                _smith.Halt(World, tick);
            }
            _combat.UpdateAttacks(World, tick);
            Reveal(tick);
            _casting.MoveDashes(World, tick);
            _movement.Move(World, tick);
            // After everyone has moved and before anyone looks: whoever is still in brush does not disappear in it again.
            if (_sight != null)
                foreach (var hero in World.Heroes)
                    if (hero.IsAlive) hero.BrushRevealEndTick = _sight.Linger(hero.Position, World.Tick, hero.BrushRevealEndTick);
            if (_field != null)
            {
                _lanes.Act(World, tick);
                _camps.Act(World, tick);
                _smith.Strike(World, tick);
            }
            _combat.ReleaseAttacks(World, tick);
            _casting.ReleaseCasts(World, tick);
            RevealReleases(tick);

            // 3. Hits
            _projectiles.FlyShots(World, tick);
            if (_field != null) _economy.RunFountains(World, tick);
            _combat.ResolveHits(World, tick);

            // 4. Close
            if (_field != null)
            {
                _recall.AfterHits(World, tick);
                _lanes.AfterHits(World, tick);
                _camps.AfterHits(World, tick);
                _smith.Claim(World, tick);
                _economy.Settle(World, tick);
                _ending.Judge(World, tick);
            }
            Close(World);
            return tick;
        }

        /// <summary>Whoever starts an attack or a cast in brush is seen for a while (ruling R14). Nobody has moved yet on this tick.</summary>
        private void Reveal(TickData tick)
        {
            foreach (var started in tick.Events)
            {
                if (started.Kind != SimEventKind.AttackStarted && started.Kind != SimEventKind.CastStarted) continue;
                RevealIfInBrush(started.SourceId);
            }
        }

        /// <summary>The same for every hit of a cast and every shot that leaves, from where the hero stands now (ruling R39).</summary>
        private void RevealReleases(TickData tick)
        {
            foreach (var released in tick.Events)
                if (released.Kind == SimEventKind.CastReleased) RevealIfInBrush(released.SourceId);
            foreach (var shot in World.FollowingShots) // of a ranged basic, which has no event of its own
                if (shot.StartTick == World.Tick) RevealIfInBrush(shot.OwnerId);
        }

        private void RevealIfInBrush(int heroId)
        {
            if (_sight != null && World.FindHero(heroId) is HeroState hero)
                hero.BrushRevealEndTick = _sight.RevealEnd(hero.Position, World.Tick, hero.BrushRevealEndTick);
        }

        private static void Close(WorldState world)
        {
            foreach (var hero in world.Heroes)
            {
                if (hero.IsAlive) continue;
                hero.Order = OrderKind.None;
                hero.OrderTargetId = EntityIds.None;
                hero.MoveGoal = null;
                hero.MoveRemainder = default;
                hero.ForgetRoute();
                hero.Windup = null;
                hero.Cast = null;
                hero.BufferedCast = null;
                hero.Guard = null;
                hero.Mark = null;
                hero.Trail = null;
            }
            world.CloseUnits();
            world.Tick++;
        }
    }
}
