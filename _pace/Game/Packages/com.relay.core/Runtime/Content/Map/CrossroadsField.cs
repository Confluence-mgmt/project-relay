using System.Linq;
using Relay.Sim;

namespace Relay.Content
{
    /// <summary>The places of <see cref="CrossroadsMap"/> that a match with minions, structures and camps needs, in the form the simulation takes.</summary>
    internal static class CrossroadsField
    {
        public static MatchField Make()
        {
            var structures = new[] { Team.Blue, Team.Red }.SelectMany(team => CrossroadsMap.Gates.Where(g => g.Team == team)
                .Select(g => new StructurePlace(team, UnitKind.Gate, g.Footprint.Center, (SmithLane)g.Lane, (int)g.Flag))
                .Prepend(new StructurePlace(team, UnitKind.Core, CrossroadsMap.Cores[(int)team].Center))).ToArray();
            var camps = CrossroadsMap.Camps
                .Select(c => new CampPlace((CampKind)c.Number, c.Home, Direction.From(new Vec2(-c.Home.X, 0)))).ToArray(); // toward the middle
            MapPath upper = CrossroadsMap.Road(Lane.Upper), lower = CrossroadsMap.Road(Lane.Lower);
            return new MatchField(structures, camps, upper.Points, lower.Points, upper.WidthMm,
                CrossroadsMap.Fountains[0].Center, CrossroadsMap.Fountains[1].Center, CrossroadsMap.BaseRadius);
        }
    }
}
