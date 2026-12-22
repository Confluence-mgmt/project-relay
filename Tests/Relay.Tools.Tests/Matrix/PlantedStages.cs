using Relay.Sim;

namespace Relay.Tools.Tests.Matrix
{
    /// <summary>The real rules of attacks and hits, with one mistake put in before or after the hits of each tick.</summary>
    internal sealed class PlantedStages : ICombatStage
    {
        private readonly CombatStage _real = new CombatStage();
        private readonly Action<WorldState, TickData> _before, _after;

        private PlantedStages(Action<WorldState, TickData>? before, Action<WorldState, TickData>? after) =>
            (_before, _after) = (before ?? ((_, _) => { }), after ?? ((_, _) => { }));

        public static Func<StageSet> Before(Action<WorldState, TickData> mistake) => () => new StageSet { Combat = new PlantedStages(mistake, null) };
        public static Func<StageSet> After(Action<WorldState, TickData> mistake) => () => new StageSet { Combat = new PlantedStages(null, mistake) };

        public void UpdateAttacks(WorldState world, TickData tick) => _real.UpdateAttacks(world, tick);
        public void ReleaseAttacks(WorldState world, TickData tick) => _real.ReleaseAttacks(world, tick);

        public void ResolveHits(WorldState world, TickData tick)
        {
            _before(world, tick);
            _real.ResolveHits(world, tick);
            _after(world, tick);
        }
    }
}
