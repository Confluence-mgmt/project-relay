using System;
using System.Collections.Generic;
using System.Linq;
using Relay.Sim;

namespace Relay.Server
{
    /// <summary>
    /// Which hero stands in which seat, by name. Seats 0 to 2 are blue: upper lane, jungle, lower lane, and 3 to 5 the same for red.
    /// The snapshots do not say who a hero is, so whoever draws or predicts a match has to be started with the same names.
    /// </summary>
    public static class Lineup
    {
        /// <summary>
        /// Three different ones a team, each where he is at home: Jinwoo above, Braum in the jungle he was made for (ruling R97), and the
        /// archer below. Whoever plays alone and takes seat 0 is Jinwoo.
        /// </summary>
        public const string Usual = "jinwoo,braum,kite";

        private static readonly (string Name, HeroDef Real, HeroDef Practice)[] All =
        {
            ("jinwoo", JinwooKit.Hero, JinwooKit.Practice), ("braum", BraumKit.Hero, BraumKit.Hero), ("kite", KiteKit.Hero, KiteKit.Practice),
        };

        /// <summary>One hero per seat.</summary>
        /// <param name="names">Six names with commas, or three for both teams. The same hero may be there twice.</param>
        /// <param name="isPractice">With the ultimate from the start, for those who have such a kit.</param>
        public static IReadOnlyList<HeroDef> Of(string names, bool isPractice = false)
        {
            var found = names.Split(',').Select(name =>
            {
                int index = Array.FindIndex(All, h => h.Name == name);
                if (index < 0) throw new ArgumentException($"There is no hero \"{name}\". There are {string.Join(", ", All.Select(h => h.Name))}.");
                return isPractice ? All[index].Practice : All[index].Real;
            }).ToArray();
            if (found.Length == WorldState.SeatCount / 2) return found.Concat(found).ToArray();
            return found.Length == WorldState.SeatCount ? found : throw new ArgumentException($"Name 3 heroes for both teams, or {WorldState.SeatCount}, one per seat.");
        }

        public static string NameOf(HeroDef hero) => Array.Find(All, h => h.Real == hero || h.Practice == hero).Name ?? "someone";
    }
}
