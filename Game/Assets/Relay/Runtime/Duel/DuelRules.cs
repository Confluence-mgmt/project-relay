using System.Linq;
using Relay.Client;
using Relay.Content;
using Relay.Sim;

namespace Relay.Game
{
    /// <summary>
    /// The heroes and the map that the server of a duel plays with, for the own hero to walk by. The server does not say which kit
    /// it has, so scripts/play-duel.ps1 tells both the same (<see cref="LaunchOptions.IsPractice"/>).
    /// </summary>
    public static class DuelRules
    {
        /// <summary>Makes the map the first time, which takes a moment. So ask before a match, never during one.</summary>
        public static OwnHeroRules Of(bool isPractice) =>
            new OwnHeroRules(Enumerable.Repeat(isPractice ? JinwooKit.Practice : JinwooKit.Hero, WorldState.SeatCount).ToArray(), MatchMaps.Crossroads.Map);
    }
}
