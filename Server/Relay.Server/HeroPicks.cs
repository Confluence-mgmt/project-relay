using System;
using System.Collections.Generic;
using System.Linq;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Server
{
    /// <summary>
    /// Which hero stands in which seat, by name. Seats 0 to 2 are blue: upper lane, jungle, lower lane, and 3 to 5 the same for red.
    /// Every client is told in the answer to its join (<see cref="LineUp"/>).
    /// </summary>
    public static class HeroPicks
    {
        /// <summary>
        /// Three different ones a team, each where he is at home: Jinwoo above, Braum in the jungle he was made for (ruling R97), and the
        /// archer below. Whoever plays alone and takes seat 0 is Jinwoo.
        /// </summary>
        public const string Usual = "jinwoo,braum,kite";

        /// <summary>One hero per seat.</summary>
        /// <param name="names">Six names with commas, or three for both teams. The same hero may be there twice.</param>
        /// <param name="isPractice">With the ultimate from the start, for those who have such a kit.</param>
        public static IReadOnlyList<HeroDef> Of(string names, bool isPractice = false)
        {
            var found = names.Split(',').Select(name =>
            {
                var kind = HeroKinds.Named(name) ?? throw new ArgumentException($"There is no hero \"{name}\". There are {string.Join(", ", Enum.GetNames<HeroKind>()).ToLowerInvariant()}.");
                return HeroKinds.DefOf(kind, isPractice)!;
            }).ToArray();
            if (found.Length == WorldState.SeatCount / 2) return found.Concat(found).ToArray();
            return found.Length == WorldState.SeatCount ? found : throw new ArgumentException($"Name 3 heroes for both teams, or {WorldState.SeatCount}, one per seat.");
        }

        public static string NameOf(HeroDef hero) => HeroKinds.Of(hero)?.ToString() ?? "someone";
    }
}
