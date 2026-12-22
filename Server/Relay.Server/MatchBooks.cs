using System.Collections.Generic;
using System.Linq;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Server
{
    /// <summary>What the stages keep in their own memory and players are shown: gold, returns and the ring.</summary>
    internal static class MatchBooks
    {
        /// <summary>For the player of this seat alone (SPEC section 16 shows it to him and to nobody else).</summary>
        public static int GoldOf(WorldState world, int seat) => world.EconomyMemory.GoldOf(seat);

        /// <summary>For everybody: a death is announced to all, and how long it takes to return is a rule of the game.</summary>
        public static IReadOnlyList<HeroReturn> ReturnsOf(WorldState world) => world.Heroes
            .Where(h => !h.IsAlive && world.EconomyMemory.ReturnTickOf(h.Seat) > 0)
            .Select(h => new HeroReturn(h.EntityId, world.EconomyMemory.ReturnTickOf(h.Seat))).ToArray();

        /// <summary>For everybody (ruling R61), also when the heroes in the ring are not seen.</summary>
        public static MatchPhase PhaseOf(WorldState world) =>
            new MatchPhase(world.Status, world.EndingMemory.Ring.Holder, world.EndingMemory.Ring.Ticks);
    }
}
