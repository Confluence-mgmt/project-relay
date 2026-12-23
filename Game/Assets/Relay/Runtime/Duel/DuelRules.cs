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
        /// <summary>Makes the map the first time, which takes a moment. So ask before a match, never during one. Any thread may ask.</summary>
        /// <param name="isPractice">See <see cref="LaunchOptions.IsPractice"/>.</param>
        /// <param name="isMatch">With minions, gates and camps, see <see cref="LaunchOptions.IsMatch"/>. That takes some seconds.</param>
        public static OwnHeroRules Of(bool isPractice, bool isMatch = false)
        {
            return Of(isPractice, isMatch ? MatchMaps.FullCrossroads.Map : MatchMaps.Crossroads.Map);
        }

        /// <summary>With any map.</summary>
        public static OwnHeroRules Of(bool isPractice, MatchMap map)
        {
            // Otherwise the picture would stand still when a gate falls, and new ways are made. In a duel none can fall.
            if (map.Field != null) map.MakeAll();
            return new OwnHeroRules(Enumerable.Repeat(isPractice ? JinwooKit.Practice : JinwooKit.Hero, WorldState.SeatCount).ToArray(), map);
        }
    }
}
