using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// Pushes overlapping heroes apart without pushing anyone into a wall (SPEC section 05).
    /// <para>In each round every hero moves away from all it overlaps, by half of what is missing, and slides along terrain that
    /// is in the way. That goes on until nobody overlaps. In a place too tight for all of them something is left when the rounds
    /// run out, and the next tick goes on from there.</para>
    /// <para>Everything in a round is worked out from the same places and rounded the same way on both sides of zero, so neither
    /// the order of the heroes nor the side of the map matters.</para>
    /// </summary>
    internal static class Separation
    {
        /// <summary>Changing this changes replays.</summary>
        private const int MostRounds = 200;

        /// <summary>Pushes are added up in this many parts of a millimetre.</summary>
        private const long Fine = 1_024;

        /// <summary>Touching is not overlapping.</summary>
        public static bool Overlap(Vec2 a, Vec2 b, int reachMm) => (a - b).LengthSquared < (long)reachMm * reachMm;

        /// <summary>Where they stand when nobody overlaps any more, by the same index. It moves nobody itself.</summary>
        public static Vec2[] Resolve(IReadOnlyList<HeroState> heroes, ITerrain terrain)
        {
            var places = new Vec2[heroes.Count];
            for (int i = 0; i < places.Length; i++) places[i] = heroes[i].Position;
            Vec2[] before = Array.Empty<Vec2>();
            for (int round = 0; round < MostRounds; round++)
            {
                Vec2[] earlier = before;
                before = (Vec2[])places.Clone();
                for (int i = 0; i < places.Length; i++)
                {
                    if (TryPush(heroes, before, i, out Vec2 push))
                        places[i] = terrain.SlideTo(before[i], before[i] + push, heroes[i].Def.RadiusMm);
                }
                // Nobody overlaps or nobody has room. Someone between two walls can also go back and forth by a millimetre.
                if (AreSame(places, before) || (round > 0 && AreSame(places, earlier))) break;
            }
            return places;
        }

        private static bool AreSame(Vec2[] a, Vec2[] b)
        {
            for (int i = 0; i < a.Length; i++)
                if (a[i] != b[i]) return false;
            return true;
        }

        /// <summary>
        /// The average of the pushes from everyone this hero overlaps, because the sum would throw a crowd much too far apart.
        /// False when it overlaps nobody.
        /// </summary>
        private static bool TryPush(IReadOnlyList<HeroState> heroes, Vec2[] places, int self, out Vec2 push)
        {
            long x = 0, y = 0;
            int pushes = 0;
            for (int other = 0; other < places.Length; other++)
            {
                int reach = heroes[self].Def.RadiusMm + heroes[other].Def.RadiusMm;
                if (other == self || !Overlap(places[self], places[other], reach)) continue;
                pushes++;

                Vec2 away = places[self] - places[other];
                long distance = IntMath.Sqrt(away.LengthSquared * Fine * Fine);
                if (distance == 0)
                {
                    away = AwayOnSameSpot(heroes[self], heroes[other]);
                    x += away.X * reach * Fine / 2;
                    y += away.Y * reach * Fine / 2;
                    continue;
                }
                // Half of what is missing, in parts of Fine. Rounded away from zero, so that one round is always enough for a pair.
                long missing = reach * Fine - distance;
                x += DivAway(away.X * missing * Fine, 2 * distance);
                y += DivAway(away.Y * missing * Fine, 2 * distance);
            }
            push = pushes == 0 ? default : new Vec2((int)DivAway(x, pushes * Fine), (int)DivAway(y, pushes * Fine));
            return pushes > 0;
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

        /// <summary>Divides and rounds away from zero.</summary>
        private static long DivAway(long value, long divisor) =>
            (value >= 0 ? value + divisor - 1 : value - divisor + 1) / divisor;
    }
}
