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

        /// <summary>A match from its start.</summary>
        /// <param name="seed">The match seed.</param>
        /// <param name="heroDefs">One hero per seat, in seat order.</param>
        public Simulation(ulong seed, IReadOnlyList<HeroDef> heroDefs) : this(new WorldState(seed, heroDefs)) { }

        /// <summary>Continues from any state. The world is used as it is, not copied.</summary>
        public Simulation(WorldState world) : this(world, new CommandIntake(), new MovementStage(), new CombatStage()) { }

        /// <summary>With other stages, for tests. A stage may not remember anything between ticks.</summary>
        public Simulation(WorldState world, ICommandIntake intake, IMovementStage movement, ICombatStage combat)
        {
            World = world ?? throw new ArgumentNullException(nameof(world));
            _intake = intake ?? throw new ArgumentNullException(nameof(intake));
            _movement = movement ?? throw new ArgumentNullException(nameof(movement));
            _combat = combat ?? throw new ArgumentNullException(nameof(combat));
        }

        /// <summary>The match between two steps. Change it only through <see cref="Step"/>.</summary>
        public WorldState World { get; }

        /// <summary>Works out tick <see cref="WorldState.Tick"/>, then moves on to the next.</summary>
        /// <param name="arrived">What came in since the last step, in any order. Empty when nothing did, the tick still runs.</param>
        /// <returns>What happened on this tick. The next step makes a new one.</returns>
        public TickData Step(IReadOnlyList<StampedCommand> arrived)
        {
            if (arrived == null) throw new ArgumentNullException(nameof(arrived));
            var tick = new TickData();

            // 1. Intake
            _intake.Accept(World, arrived, tick);

            // 2. Orders and movement
            _movement.ApplyOrders(World, tick);
            _combat.UpdateAttacks(World, tick);
            _movement.Move(World, tick);
            _combat.ReleaseAttacks(World, tick);

            // 3. Hits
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
            }
            world.Tick++;
        }
    }
}
