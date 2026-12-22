using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// Pushes overlapping heroes apart and keeps them on the map (SPEC section 05, ruling R10).
    /// <para>It works on groups: heroes that overlap, directly or through others. A group is pushed apart as if there were no
    /// map edge, then moved back onto the map as a whole, which keeps its distances. If two groups overlap after that they
    /// become one and start over from where they stood. Each turn leaves fewer groups, so there are fewer turns than heroes.</para>
    /// <para>Everything is worked out from the same places and rounded the same way on both sides of zero, so neither the
    /// order of the heroes nor the side of the map matters.</para>
    /// </summary>
    internal static class Separation
    {
        /// <summary>Rounds of pushing before <see cref="Grow"/> takes over. Changing this changes replays.</summary>
        private const int Rounds = 32;

        /// <summary>Pushes are added up in this many parts of a millimetre.</summary>
        private const long Fine = 1_024;
        private const long FineSquared = Fine * Fine;

        public static Vec2 OntoMap(Vec2 point) => new Vec2(
            Math.Clamp(point.X, -Crossroads.HalfWidthMm, Crossroads.HalfWidthMm),
            Math.Clamp(point.Y, -Crossroads.HalfHeightMm, Crossroads.HalfHeightMm));

        /// <summary>Touching is not overlapping.</summary>
        public static bool Overlap(Vec2 a, Vec2 b, int reachMm) => (a - b).LengthSquared < (long)reachMm * reachMm;

        /// <summary>Changes <paramref name="places"/> so that nobody overlaps. All three lists go by the same index.</summary>
        public static void Resolve(IReadOnlyList<HeroState> heroes, int[] radii, Vec2[] places)
        {
            int count = places.Length;
            for (int i = 0; i < count; i++) places[i] = OntoMap(places[i]);
            var from = (Vec2[])places.Clone();
            var group = new int[count];
            for (int i = 0; i < count; i++) group[i] = i;

            while (JoinOverlapping(group, radii, places))
            {
                for (int id = 0; id < count; id++)
                {
                    var members = new List<int>(count);
                    for (int i = 0; i < count; i++)
                    {
                        if (group[i] == id) members.Add(i);
                    }
                    if (members.Count < 2) continue;
                    foreach (int i in members) places[i] = from[i];

                    int round = 0;
                    while (round < Rounds && PushOnce(heroes, members, radii, places)) round++;
                    if (round == Rounds) Grow(members, radii, places);
                    MoveOntoMap(members, places);
                }
            }
        }

        /// <summary>Makes one group of any two that overlap. False when none do.</summary>
        private static bool JoinOverlapping(int[] group, int[] radii, Vec2[] places)
        {
            bool joined = false;
            for (int i = 0; i < places.Length; i++)
            {
                for (int j = i + 1; j < places.Length; j++)
                {
                    if (group[i] == group[j] || !Overlap(places[i], places[j], radii[i] + radii[j])) continue;
                    int gone = group[j];
                    for (int k = 0; k < group.Length; k++)
                    {
                        if (group[k] == gone) group[k] = group[i];
                    }
                    joined = true;
                }
            }
            return joined;
        }

        /// <summary>
        /// One round: each pair moves apart by the same amount on both sides. A hero that overlaps several others moves by the
        /// average of their pushes, because the sum would throw a crowd much too far apart. False when nobody overlaps.
        /// </summary>
        private static bool PushOnce(IReadOnlyList<HeroState> heroes, List<int> members, int[] radii, Vec2[] places)
        {
            bool any = false;
            var before = (Vec2[])places.Clone();
            foreach (int i in members)
            {
                long x = 0, y = 0;
                int pushes = 0;
                foreach (int j in members)
                {
                    int reach = radii[i] + radii[j];
                    if (i == j || !Overlap(before[i], before[j], reach)) continue;
                    pushes++;

                    Vec2 away = before[i] - before[j];
                    long distance = FineLength(away);
                    if (distance == 0)
                    {
                        away = AwayOnSameSpot(heroes[i], heroes[j]);
                        x += away.X * reach * Fine / 2;
                        y += away.Y * reach * Fine / 2;
                        continue;
                    }
                    // Half of what is missing, in parts of Fine. Rounded away from zero, so that one round is always enough for a pair.
                    long missing = reach * Fine - distance;
                    x += DivAway(away.X * missing * Fine, 2 * distance);
                    y += DivAway(away.Y * missing * Fine, 2 * distance);
                }
                if (pushes == 0) continue;
                any = true;
                places[i] = before[i] + new Vec2((int)DivAway(x, pushes * Fine), (int)DivAway(y, pushes * Fine));
            }
            return any;
        }

        /// <summary>
        /// Two heroes on the exact same point have no direction between them, so their seats give one. The same role on both
        /// teams: blue goes west, red east. Otherwise the first in the order solo, jungle, carry goes north, as they spawn.
        /// Swapping east and west together with the teams gives the swapped result.
        /// </summary>
        private static Vec2 AwayOnSameSpot(HeroState self, HeroState other)
        {
            const int roles = WorldState.SeatCount / 2;
            int role = self.Seat % roles, otherRole = other.Seat % roles;
            if (role == otherRole) return new Vec2(self.Team == Team.Blue ? -1 : 1, 0);
            return new Vec2(0, role < otherRole ? 1 : -1);
        }

        /// <summary>
        /// Ends what the rounds left over, mostly long rows. The group grows from its middle until its tightest pair fits.
        /// Two cases would still leave an overlap for the next tick: two heroes on the exact same point after all the rounds, and
        /// a group that is larger than the map once grown. Neither came up in 1.7 million random crowds. The most a group had
        /// to grow was a tenth.
        /// </summary>
        private static void Grow(List<int> members, int[] radii, Vec2[] places)
        {
            int size = members.Count;
            long sumX = 0, sumY = 0;
            long factor = Fine; // in parts of Fine
            foreach (int i in members)
            {
                sumX += places[i].X;
                sumY += places[i].Y;
                foreach (int j in members)
                {
                    long distance = FineLength(places[i] - places[j]);
                    // Rounding to whole millimetres can bring two heroes up to 1.42 mm nearer. Two more covers that.
                    if (distance > 0) factor = Math.Max(factor, DivAway((radii[i] + radii[j] + 2) * FineSquared, distance));
                }
            }
            foreach (int i in members)
            {
                long x = IntMath.DivRound((places[i].X * size - sumX) * (factor - Fine), size * Fine);
                long y = IntMath.DivRound((places[i].Y * size - sumY) * (factor - Fine), size * Fine);
                places[i] += new Vec2((int)x, (int)y);
            }
        }

        private static void MoveOntoMap(List<int> members, Vec2[] places)
        {
            int west = 0, east = 0, south = 0, north = 0; // how far the group sticks out on each side
            foreach (int i in members)
            {
                west = Math.Max(west, -Crossroads.HalfWidthMm - places[i].X);
                east = Math.Max(east, places[i].X - Crossroads.HalfWidthMm);
                south = Math.Max(south, -Crossroads.HalfHeightMm - places[i].Y);
                north = Math.Max(north, places[i].Y - Crossroads.HalfHeightMm);
            }
            var back = new Vec2(west - east, south - north);
            foreach (int i in members) places[i] = OntoMap(places[i] + back);
        }

        /// <summary>Length in parts of <see cref="Fine"/>, rounded down.</summary>
        private static long FineLength(Vec2 v) => IntMath.Sqrt(v.LengthSquared * FineSquared);

        /// <summary>Divides and rounds away from zero.</summary>
        private static long DivAway(long value, long divisor) =>
            (value >= 0 ? value + divisor - 1 : value - divisor + 1) / divisor;
    }
}
