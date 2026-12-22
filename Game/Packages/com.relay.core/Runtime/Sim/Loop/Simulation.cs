using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// Runs a match, one tick per <see cref="Step"/>, in the order of Stages.cs. Everything the match remembers is in
    /// <see cref="World"/>, so a new simulation on a clone of it continues exactly the same.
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

        /// <summary>A match from its start.</summary>
        /// <param name="seed">The match seed.</param>
        /// <param name="heroDefs">One hero per seat, in seat order.</param>
        public Simulation(ulong seed, IReadOnlyList<HeroDef> heroDefs) : this(new WorldState(seed, heroDefs)) { }

        /// <summary>Continues from any state. The world is used as it is, not copied.</summary>
        public Simulation(WorldState world) : this(world, new CommandIntake(), new MovementStage(), new CombatStage()) { }

        /// <summary>With other stages for orders and attacks, for tests. Casts and shots are the real ones. A stage may not remember anything between ticks.</summary>
        public Simulation(WorldState world, ICommandIntake intake, IMovementStage movement, ICombatStage combat)
            : this(world, intake, movement, combat, new CastingStage(), new ProjectileStage()) { }

        /// <summary>With every stage chosen by the caller, for tests.</summary>
        public Simulation(WorldState world, ICommandIntake intake, IMovementStage movement, ICombatStage combat,
            ICastingStage casting, IProjectileStage projectiles)
        {
            World = world ?? throw new ArgumentNullException(nameof(world));
            _intake = intake ?? throw new ArgumentNullException(nameof(intake));
            _movement = movement ?? throw new ArgumentNullException(nameof(movement));
            _combat = combat ?? throw new ArgumentNullException(nameof(combat));
            _casting = casting ?? throw new ArgumentNullException(nameof(casting));
            _projectiles = projectiles ?? throw new ArgumentNullException(nameof(projectiles));
        }

        /// <summary>The match between two steps. Change it only through <see cref="Step"/>.</summary>
        public WorldState World { get; }

        /// <summary>Works out tick <see cref="WorldState.Tick"/>, then moves on to the next.</summary>
        /// <param name="arrived">What came in since the last step, in any order. Empty when nothing did, the tick still runs.</param>
        /// <returns>What happened on this tick. The next step makes a new one.</returns>
        public TickData Step(IReadOnlyList<StampedCommand> arrived)
        {
            if (arrived == null) throw new ArgumentNullException(nameof(arrived));
            var tick = new TickData(World, OpenTerrain.Instance);

            // 1. Intake
            _intake.Accept(World, arrived, tick);
            foreach (var hero in World.Heroes) hero.Expire(World.Tick);

            // 2. Orders and movement
            _movement.ApplyOrders(World, tick);
            _casting.StartCasts(World, tick);
            _combat.UpdateAttacks(World, tick);
            _casting.MoveDashes(World, tick);
            _movement.Move(World, tick);
            _combat.ReleaseAttacks(World, tick);
            _casting.ReleaseCasts(World, tick);

            // 3. Hits
            _projectiles.FlyShots(World, tick);
            _combat.ResolveHits(World, tick);

            // 4. Close
            Close(World);
            return tick;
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
                hero.Windup = null;
                hero.Cast = null;
                hero.BufferedCast = null;
                hero.Guard = null;
            }
            world.Tick++;
        }
    }
}
