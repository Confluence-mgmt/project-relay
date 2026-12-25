using System.Collections.Generic;
using Relay.Sim;

namespace Relay.Tools.Matrix
{
    /// <summary>One row and one column of the table: a hero, or a hero with a skill tree, which is just other numbers.</summary>
    public sealed record MatrixHero(string Id, HeroDef Def);

    public static class Roster
    {
        /// <summary>
        /// A new hero or a tree joins with one line here. His buttons, their reach, their length and every scene follow from the numbers.
        /// The ultimates are open from the start.
        /// </summary>
        public static readonly IReadOnlyList<MatrixHero> All = new[]
        {
            new MatrixHero("jinwoo", JinwooKit.Practice),
            new MatrixHero("braum", BraumKit.Practice),
            new MatrixHero("kite", KiteKit.Practice),
            new MatrixHero("sable", SableKit.Practice),
            new MatrixHero("vex", VexKit.Practice),
            new MatrixHero("mira", MiraKit.Practice),
        };
    }
}
