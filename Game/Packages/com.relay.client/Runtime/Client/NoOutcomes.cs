using Relay.Sim;

namespace Relay.Client
{
    /// <summary>
    /// The real rules for orders, walking, casts and windups, without the part that decides anything: no strike lands, no shot
    /// flies, nobody loses HP or blocks. A client that runs these cannot make up a result, whatever it guesses.
    /// </summary>
    internal sealed class NoOutcomes : ICastingStage, ICombatStage, IProjectileStage
    {
        private readonly CastingStage _casting = new CastingStage();
        private readonly CombatStage _combat = new CombatStage();

        public void StartCasts(WorldState world, TickData tick) => _casting.StartCasts(world, tick);
        public void MoveDashes(WorldState world, TickData tick) => _casting.MoveDashes(world, tick);
        public void ReleaseCasts(WorldState world, TickData tick) { }

        public void UpdateAttacks(WorldState world, TickData tick) => _combat.UpdateAttacks(world, tick);
        public void ReleaseAttacks(WorldState world, TickData tick) => _combat.ReleaseAttacks(world, tick);
        public void ResolveHits(WorldState world, TickData tick) { }

        public void FlyShots(WorldState world, TickData tick)
        {
            // Of a ranged basic. The server tells of the real one.
            foreach (var shot in world.FollowingShots) world.RemoveFollowingShot(shot.Id);
        }
    }
}
