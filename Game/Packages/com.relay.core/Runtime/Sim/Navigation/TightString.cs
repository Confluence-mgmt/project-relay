using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// Pulls a walk tight without changing which way it goes around things. The points of a <see cref="TurnMap"/> lie a few
    /// millimetres outside the true curve. That is nothing on a long walk, but too much between two places right against the
    /// same corner. This moves each turn inwards and cuts it off, as far as the body fits, until there is little left to win.
    /// </summary>
    internal static class TightString
    {
        private const int MostRounds = 8;

        /// <summary>
        /// Longer walks only lose the turns they do not need. The points cost them a few centimetres at most, and looking along
        /// long lines again and again costs more time than the whole search.
        /// </summary>
        private const long LongWalkMm = 10_000;

        /// <summary>Every leg must be clear. The end stays where it is.</summary>
        /// <returns>The number of lines looked along.</returns>
        public static int Pull(NavGrid grid, Vec2 start, List<Vec2> waypoints)
        {
            long total = 0;
            for (int i = 0; i < waypoints.Count; i++) total += TurnMap.LengthUp(i == 0 ? start : waypoints[i - 1], waypoints[i]);
            long worthIt = total / 4000; // a change that wins less than this only adds work and legs

            int looks = 0, idle = 0;
            bool isLong = total > LongWalkMm * TurnMap.PartsPerMm;
            for (int round = 0; round < (isLong ? 1 : MostRounds) && idle < 2; round++)
            {
                bool changed = false;
                for (int i = 0; i + 1 < waypoints.Count; i++)
                {
                    Vec2 before = i == 0 ? start : waypoints[i - 1], turn = waypoints[i], after = waypoints[i + 1];
                    looks++;
                    if (grid.FitsAlong(before, after))
                    {
                        waypoints.RemoveAt(i--);
                        changed = true;
                        continue;
                    }
                    if (isLong) continue;

                    // Two better places for the turn, in turns, because where one is stuck the other often is not.
                    Vec2 closest = round % 2 == 0 ? Inwards(grid, before, turn, after, ref looks) : FromMiddle(grid, before, turn, after, ref looks);
                    if (Length(before, turn, after) - Length(before, closest, after) > worthIt)
                    {
                        waypoints[i] = turn = closest;
                        changed = true;
                    }

                    // Then cut it off, the same distance from the turn on both legs. A leg that is too short is cut off whole.
                    Vec2 first = turn, second = turn;
                    int clear = 0, blocked = (int)Math.Max((turn - before).Length, (after - turn).Length) + 1;
                    while (blocked - clear > 1)
                    {
                        int distance = (clear + blocked) / 2;
                        Vec2 a = Along(turn, before, after, distance), b = Along(turn, after, before, distance);
                        looks += 3;
                        if (grid.FitsAlong(a, b) && grid.FitsAlong(before, a) && grid.FitsAlong(b, after)) (clear, first, second) = (distance, a, b);
                        else blocked = distance;
                    }
                    if (Length(before, turn, after) - Length(before, first, second) - TurnMap.LengthUp(second, after) <= worthIt) continue;
                    waypoints[i] = second;
                    if (first != before) waypoints.Insert(i++, first);
                    if (second == after) waypoints.RemoveAt(i--);
                    changed = true;
                }
                idle = changed ? 0 : idle + 1;
            }
            return looks;
        }

        private static long Length(Vec2 a, Vec2 b, Vec2 c) => TurnMap.LengthUp(a, b) + TurnMap.LengthUp(b, c);

        /// <summary>The turn, brought as close to the line between its neighbours as it can be. Any place further out is clear too.</summary>
        private static Vec2 Inwards(NavGrid grid, Vec2 before, Vec2 turn, Vec2 after, ref int looks)
        {
            Vec2 onLine = NearestOnLine(before, after, turn), closest = turn;
            int clear = 0, blocked = (int)(onLine - turn).Length + 1;
            while (blocked - clear > 1)
            {
                int distance = (clear + blocked) / 2;
                Vec2 moved = Along(turn, onLine, onLine, distance);
                looks += 2;
                if (grid.FitsAlong(before, moved) && grid.FitsAlong(moved, after)) (clear, closest) = (distance, moved);
                else blocked = distance;
            }
            return closest;
        }

        /// <summary>
        /// The first clear place to turn, going from the middle between the neighbours straight out to the side of the turn, or
        /// the turn itself. It helps when the turn hooks around an end that is right against a corner.
        /// </summary>
        private static Vec2 FromMiddle(NavGrid grid, Vec2 before, Vec2 turn, Vec2 after, ref int looks)
        {
            Vec2 line = after - before, arm = turn - before, closest = turn;
            int turnsTo = Math.Sign((long)line.X * arm.Y - (long)line.Y * arm.X);
            long length = line.Length;
            if (turnsTo == 0 || length == 0) return turn;
            var middle = new Vec2(before.X + line.X / 2, before.Y + line.Y / 2);
            // Twice as far each time until it is clear, and then back to the nearest place that is.
            long blocked = 0, clear = length;
            for (long distance = 1; distance < clear; distance = clear == length ? distance * 2 : (blocked + clear) / 2)
            {
                long x = -line.Y * distance * turnsTo, y = line.X * distance * turnsTo;
                Vec2 moved = middle + new Vec2(Outward(x, length, -x), Outward(y, length, -y));
                looks += 2;
                if (grid.FitsAlong(before, moved) && grid.FitsAlong(moved, after)) (clear, closest) = (distance, moved);
                else blocked = distance;
                if (clear - blocked <= 1) break;
            }
            return closest;
        }

        private static Vec2 NearestOnLine(Vec2 a, Vec2 b, Vec2 point)
        {
            Vec2 line = b - a;
            long squared = line.LengthSquared, along = Math.Min(Math.Max(Vec2.Dot(point - a, line), 0), squared);
            return squared == 0 ? a : a + new Vec2((int)(line.X * along / squared), (int)(line.Y * along / squared));
        }

        /// <summary>
        /// The place this far from the turn on the way to another place, or that other place when it is nearer. Rounded to the outside of the turn, away from the corner,
        /// and so in the same way on both sides of the map.
        /// </summary>
        private static Vec2 Along(Vec2 turn, Vec2 to, Vec2 other, int distance)
        {
            Vec2 leg = to - turn, otherLeg = other - turn;
            long length = leg.Length, otherLength = otherLeg.Length;
            if (distance >= length) return to;
            // Halfway between the two directions, so both legs count the same however long they are.
            long insideX = leg.X * otherLength + otherLeg.X * length, insideY = leg.Y * otherLength + otherLeg.Y * length;
            return turn + new Vec2(Outward((long)leg.X * distance, length, insideX), Outward((long)leg.Y * distance, length, insideY));
        }

        private static int Outward(long value, long divisor, long inside)
        {
            long down = value / divisor;
            if (value % divisor != 0)
            {
                if (value < 0 && inside > 0) down--;
                if (value > 0 && inside < 0) down++;
            }
            return (int)down;
        }
    }
}
