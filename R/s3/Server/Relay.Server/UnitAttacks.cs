using System.Collections.Generic;
using System.Linq;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Server
{
    /// <summary>
    /// Which minions, gates and cores are winding up for whom. It reads that from the events of each tick. A camp has it in its own state.
    /// It holds the truth: <see cref="TeamView"/> decides who hears of it.
    /// </summary>
    internal sealed class UnitAttacks
    {
        private readonly Dictionary<int, UnitAttack> _running = new Dictionary<int, UnitAttack>();

        /// <summary>Call it after every step.</summary>
        public void Take(WorldState world, IReadOnlyList<SimEvent> events)
        {
            foreach (var e in events)
            {
                if (!EntityIds.IsMinion(e.SourceId) && !EntityIds.IsStructure(e.SourceId)) continue;
                if (e.Kind == SimEventKind.AttackStarted) _running[e.SourceId] = new UnitAttack(e.TargetId, e.Tick + LaneNumbers.WindupTicks);
                else if (e.Kind == SimEventKind.AttackCancelled) _running.Remove(e.SourceId);
            }
            // It has landed, or whoever did it is dead.
            foreach (int id in _running.Where(a => a.Value.LandTick < world.Tick).Select(a => a.Key).ToArray()) _running.Remove(id);
        }

        public UnitAttack? Of(int unitId) => _running.TryGetValue(unitId, out var attack) ? attack : (UnitAttack?)null;
    }
}
