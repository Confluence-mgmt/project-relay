using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>Where minions may be: on their own road and in the two bases. Everything else is jungle to them (SPEC section 07).</summary>
    internal static class LaneGround
    {
        public static bool IsOnRoad(MatchField field, IReadOnlyList<Vec2> road, Vec2 place) => LaneRoad.IsWithin(road, place, field.RoadWidthMm / 2);

        public static bool IsInBase(MatchField field, Vec2 place) =>
            Ranges.InRange(field.Core(Team.Blue), place, field.BaseRadiusMm) || Ranges.InRange(field.Core(Team.Red), place, field.BaseRadiusMm);

        /// <summary>On no road and in no base.</summary>
        public static bool IsJungle(MatchField field, Vec2 place) => !IsInBase(field, place)
            && !IsOnRoad(field, field.Road(Team.Blue, SmithLane.Upper), place) && !IsOnRoad(field, field.Road(Team.Blue, SmithLane.Lower), place);

        public static bool Allows(MatchField field, IReadOnlyList<Vec2> road, Vec2 place) => IsOnRoad(field, road, place) || IsInBase(field, place);

        /// <summary>The wanted place, or the nearest allowed one to it.</summary>
        public static Vec2 Keep(MatchField field, IReadOnlyList<Vec2> road, Vec2 wanted)
        {
            if (Allows(field, road, wanted)) return wanted;
            Vec2 best = Toward(LaneRoad.Nearest(road, wanted, out _), field.RoadWidthMm / 2);
            TryBase(Team.Blue);
            TryBase(Team.Red);
            return best;

            void TryBase(Team team)
            {
                Vec2 edge = Toward(field.Core(team), field.BaseRadiusMm);
                if ((edge - wanted).LengthSquared < (best - wanted).LengthSquared) best = edge;
            }

            // Two millimetres inside, so that rounding never puts it outside.
            Vec2 Toward(Vec2 middle, int radius) => middle + Direction.From(wanted - middle).Offset(radius - 2);
        }
    }
}
