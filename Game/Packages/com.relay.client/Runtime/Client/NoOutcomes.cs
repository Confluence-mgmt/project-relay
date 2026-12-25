using Relay.Sim;

namespace Relay.Client
{
    /// <summary>
    /// The real rules for orders, walking, casts and windups, without the part that decides anything: no strike lands, no shot
    /// flies, nobody loses HP or blocks, no wave or camp comes, nobody earns anything or comes back to life, and the match never
    /// ends. A client that runs these cannot make up a result, whatever it guesses.
    /// </summary>
    internal sealed class NoOutcomes : ICastingStage, ICombatStage, IProjectileStage, IRecallStage, ILaneStage, ICampStage, ISmithStage, IEconomyStage, IEndingStage, ISpecStage
    {
        private readonly CastingStage _casting = new CastingStage();
        private readonly CombatStage _combat = new CombatStage();
        private readonly RecallStage _recall = new RecallStage();

        public void StartCasts(WorldState world, TickData tick) => _casting.StartCasts(world, tick);
        public void MoveDashes(WorldState world, TickData tick) => _casting.MoveDashes(world, tick);

        /// <summary>Ground that slows is felt here at once. What hurts, only the server knows.</summary>
        public void ReleaseCasts(WorldState world, TickData tick) => GroundAreas.PlayAhead(world, tick);

        public void UpdateAttacks(WorldState world, TickData tick) => _combat.UpdateAttacks(world, tick);
        public void ReleaseAttacks(WorldState world, TickData tick) => _combat.ReleaseAttacks(world, tick);
        public void ResolveHits(WorldState world, TickData tick) { }

        public void FlyShots(WorldState world, TickData tick)
        {
            // Of a ranged basic. The server tells of the real one.
            foreach (var shot in world.FollowingShots) world.RemoveFollowingShot(shot.Id);
        }

        // It stands still at once. Whether it gets home or is stopped, the server says.
        void IRecallStage.Arrive(WorldState world, TickData tick) { }
        void IRecallStage.Start(WorldState world, TickData tick) => _recall.Start(world, tick);
        void IRecallStage.AfterHits(WorldState world, TickData tick) { }

        // A map with a field has these too. All they do is the server's to say.
        public void SpawnWaves(WorldState world, TickData tick) { }
        void ILaneStage.Act(WorldState world, TickData tick) { }
        void ILaneStage.AfterHits(WorldState world, TickData tick) { }
        void ICampStage.Act(WorldState world, TickData tick) { }
        void ICampStage.AfterHits(WorldState world, TickData tick) { }
        public void Halt(WorldState world, TickData tick) { }
        void ISmithStage.Strike(WorldState world, TickData tick) { }
        void ISmithStage.Claim(WorldState world, TickData tick) { }
        // Who is taunted has his order from the server, and what he orders himself does nothing here either (MovementStage).
        public void Choose(WorldState world, TickData tick) { }
        public void Taunt(WorldState world, TickData tick) { }
        public void Run(WorldState world, TickData tick) { }
        void ISpecStage.Settle(WorldState world, TickData tick) { }
        public void ReturnHeroes(WorldState world, TickData tick) { }
        public void RunFountains(WorldState world, TickData tick) { }
        public void Settle(WorldState world, TickData tick) { }
        public void Judge(WorldState world, TickData tick) { }
    }
}
