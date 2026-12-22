using System;
using System.Collections.Generic;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Server
{
    /// <summary>What the stages keep in their own memory and players are shown: gold, returns and the ring.</summary>
    internal static class MatchBooks
    {
        public static int GoldOf(WorldState world, int seat) => 0;

        public static IReadOnlyList<HeroReturn> ReturnsOf(WorldState world) => Array.Empty<HeroReturn>();

        public static MatchPhase PhaseOf(WorldState world) => new MatchPhase(world.Status);
    }
}
