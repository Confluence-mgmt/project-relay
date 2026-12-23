using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// The places where a shortest walk can turn, and which of them can see each other. Made once with a <see cref="NavGrid"/>.
    /// <para>A shortest walk is a tight string: it only bends around corners that stick out of the forest, one body radius
    /// away from them. Around each such corner this puts a few points on that quarter circle, 22.5 degrees apart and a
    /// little outside it, so that the straight line between two neighbours is clear too. Walking over the points costs at
    /// most 2% more than the curve itself, and much less over a whole route.</para>
    /// <para>So a gap must be about 2% of the radius wider than the body, or no point fits in it and the walk goes another
    /// way. Between cells a body can stand on there is always that much for a radius of 350 (minions) and 500 (heroes).
    /// Check it before using another size, 395 for example does not have it. PathTests.Never_longer_than_the_grid_route does.</para>
    /// <para>For 350 and 500 no two points are ever in the same place. For another size that must be true as well, or
    /// equal walks could be settled differently for the two sides.</para>
    /// <para>Two points are joined when the body fits all the way between them and the line only brushes the corner at both
    /// ends. Any other line would not be part of a tight string.</para>
    /// </summary>
    internal sealed class TurnMap
    {
        /// <summary>Lengths are counted in this many parts of a millimetre.</summary>
        public const int PartsPerMm = 1000;

        // The cosine of 0, 22.5, 45, 67.5 and 90 degrees in ten-thousandths. Read backwards it is the sine.
        private static readonly int[] Cosine = { 10_000, 9_239, 7_071, 3_827, 0 };

        private readonly NavGrid _grid;
        private readonly Vec2[] _points;
        private readonly Vec2[] _corners; // the corner that each point goes around
        private readonly int[] _first;
        private readonly int[] _links;
        private readonly long[] _lengths;

        /// <param name="before">
        /// The one of a grid that differs only in squares between these two corners, or null to make it from nothing. The result
        /// is the same. It is only quicker, because just the lines that can pass there are looked at again.
        /// </param>
        public TurnMap(NavGrid grid, TurnMap? before = null, Vec2 southWest = default, Vec2 northEast = default)
        {
            _grid = grid;
            var points = new List<Vec2>();
            var corners = new List<Vec2>();
            for (int row = 0; row <= grid.Height; row++)
                for (int column = 0; column <= grid.Width; column++) AddCorner(column, row, points, corners);
            _points = points.ToArray();
            _corners = corners.ToArray();

            var from = new List<int>();
            var to = new List<int>();
            var lengths = new List<long>();
            _first = new int[_points.Length + 1];
            if (before == null) JoinAll(from, to, lengths);
            else JoinAgain(before, new Change(southWest, northEast, grid.BodyRadiusMm), from, to, lengths);

            foreach (int a in from) _first[a + 1]++;
            foreach (int b in to) _first[b + 1]++;
            for (int i = 0; i < _points.Length; i++) _first[i + 1] += _first[i];
            _links = new int[from.Count * 2];
            _lengths = new long[_links.Length];
            var filled = new int[_points.Length];
            for (int i = 0; i < from.Count; i++)
            {
                int a = from[i], b = to[i], ab = _first[a] + filled[a]++, ba = _first[b] + filled[b]++;
                _links[ab] = b;
                _links[ba] = a;
                _lengths[ab] = _lengths[ba] = lengths[i];
            }
        }

        /// <summary>Goes through every pair. The pairs come out in order of the first point, then of the second.</summary>
        private void JoinAll(List<int> from, List<int> to, List<long> lengths)
        {
            var all = new int[_points.Length];
            for (int i = 0; i < all.Length; i++) all[i] = i;
            var links = new List<(int To, long Length)>();
            for (int a = 0; a < _points.Length; a++)
            {
                Look(a, all, null, links);
                Keep(a, links, from, to, lengths);
            }
        }

        /// <summary>
        /// The same pairs as <see cref="JoinAll"/>, in the same order. A pair of old points whose line cannot pass the changed
        /// squares is joined exactly when it was before.
        /// </summary>
        private void JoinAgain(TurnMap before, Change change, List<int> from, List<int> to, List<long> lengths)
        {
            int[] now = MatchPoints(before, out int[] old), all = new int[_points.Length];
            var near = new bool[_points.Length]; // old, but a line from here may pass the changed squares
            List<int> nearOrNew = new List<int>(), added = new List<int>();
            for (int i = 0; i < _points.Length; i++)
            {
                all[i] = i;
                near[i] = old[i] >= 0 && change.CanBePassedFrom(_points[i], _points[i] - _corners[i]);
                if (old[i] < 0) added.Add(i);
                if (old[i] < 0 || near[i]) nearOrNew.Add(i);
            }
            int[] someOthers = nearOrNew.ToArray(), newOthers = added.ToArray();

            var links = new List<(int To, long Length)>();
            for (int a = 0; a < _points.Length; a++)
            {
                if (old[a] < 0) Look(a, all, null, links);
                else
                {
                    for (int link = before._first[old[a]]; link < before._first[old[a] + 1]; link++)
                    {
                        int b = now[before._links[link]];
                        if (b > a && !(near[a] && near[b] && change.IsNear(_points[a], _points[b]))) links.Add((b, before._lengths[link]));
                    }
                    if (near[a]) Look(a, someOthers, (change, near), links);
                    else Look(a, newOthers, null, links);
                    links.Sort((x, y) => x.To.CompareTo(y.To)); // no two are equal
                }
                Keep(a, links, from, to, lengths);
            }
        }

        private static void Keep(int a, List<(int To, long Length)> links, List<int> from, List<int> to, List<long> lengths)
        {
            foreach (var (b, length) in links)
            {
                from.Add(a);
                to.Add(b);
                lengths.Add(length);
            }
            links.Clear();
        }

        /// <summary>Adds the links from a point to those of the others that come after it.</summary>
        /// <param name="others">In order.</param>
        /// <param name="only">Leaves out the lines between two marked points that this change does not touch.</param>
        private void Look(int a, int[] others, (Change Change, bool[] Marked)? only, List<(int To, long Length)> links)
        {
            Vec2[] points = _points;
            long x = points[a].X, y = points[a].Y, armX = x - _corners[a].X, armY = y - _corners[a].Y;
            long radiusSquared = (long)_grid.BodyRadiusMm * _grid.BodyRadiusMm;
            int first = Array.BinarySearch(others, a);
            for (int i = first < 0 ? ~first : first + 1; i < others.Length; i++)
            {
                // This is Brushes(a, b) written out. It turns nearly all of the millions of pairs away.
                int b = others[i];
                long lineX = points[b].X - x, lineY = points[b].Y - y, cross = lineX * armY - lineY * armX;
                if (cross * cross < radiusSquared * (lineX * lineX + lineY * lineY)) continue;
                if (points[a] == points[b] || !Brushes(b, points[a])) continue;
                if (only is var (change, marked) && marked[b] && !change.IsNear(points[a], points[b])) continue;
                if (_grid.FitsAlong(points[a], points[b])) links.Add((b, LengthUp(points[a], points[b])));
            }
        }

        /// <summary>Which old point is which new one, and the other way round. -1 for those that are only in one of the two.</summary>
        private int[] MatchPoints(TurnMap before, out int[] old)
        {
            var now = new int[before.Count];
            old = new int[Count];
            Array.Fill(now, -1);
            Array.Fill(old, -1);
            // Both are in the order in which AddCorner is called.
            for (int i = 0, first = 0; i < Count; i++)
            {
                Vec2 corner = _corners[i];
                while (first < before.Count && (before._corners[first].Y < corner.Y
                    || (before._corners[first].Y == corner.Y && before._corners[first].X < corner.X))) first++;
                for (int j = first; j < before.Count && before._corners[j] == corner; j++)
                    if (before._points[j] == _points[i]) (now[j], old[i]) = (i, j);
            }
            return now;
        }

        /// <summary>The squares that changed, as one rectangle. When in doubt a line is near it.</summary>
        private readonly struct Change
        {
            private readonly Vec2 _middle;
            private readonly long _near; // no square in it stops a line whose nearest place to the middle is this far away
            private readonly int _radius;

            public Change(Vec2 southWest, Vec2 northEast, int bodyRadiusMm)
            {
                Vec2 size = northEast - southWest;
                _middle = new Vec2(southWest.X + size.X / 2, southWest.Y + size.Y / 2);
                _near = size.Length / 2 + bodyRadiusMm + 3;
                _radius = bodyRadiusMm;
            }

            /// <summary>False when no line that brushes the corner of this point is near. The arm goes from the corner to the point.</summary>
            public bool CanBePassedFrom(Vec2 point, Vec2 arm)
            {
                Vec2 way = _middle - point;
                long distance = way.Length + 1, armLength = arm.Length + 1;
                if (distance <= _near) return true;
                // A line that brushes runs almost square to the arm. The cosine of what it can be off by is radius / arm. For
                // directions of length 1 that is a step of at most the root of 2 - 2 * cosine, here in ten-thousandths. So at the
                // squares it is off by at most that times the distance.
                long off = IntMath.Sqrt(200_000_000 * Math.Max(armLength - _radius, 0) / armLength) + 1;
                return Math.Abs(Vec2.Dot(arm, way)) <= armLength * (_near + off * distance / 10_000 + 1);
            }

            /// <summary>False when the straight line between two points is not near.</summary>
            public bool IsNear(Vec2 a, Vec2 b)
            {
                if (Math.Max(a.X, b.X) < _middle.X - _near || Math.Min(a.X, b.X) > _middle.X + _near
                    || Math.Max(a.Y, b.Y) < _middle.Y - _near || Math.Min(a.Y, b.Y) > _middle.Y + _near) return false;
                long lineX = (long)b.X - a.X, lineY = (long)b.Y - a.Y;
                long cross = lineX * ((long)_middle.Y - a.Y) - lineY * ((long)_middle.X - a.X);
                // The line is no longer than its two sides together, and that needs no root.
                return Math.Abs(cross) <= _near * (Math.Abs(lineX) + Math.Abs(lineY));
            }
        }

        public int Count => _points.Length;
        public Vec2 Point(int i) => _points[i];

        /// <summary>The links of point i are from FirstLink[i] up to FirstLink[i + 1]. These three are for reading only.</summary>
        public int[] FirstLink => _first;
        public int[] Links => _links;
        public long[] LinkLengths => _lengths;

        /// <summary>Whole parts, rounded up. Mirrored lines have equal lengths.</summary>
        public static long LengthUp(Vec2 a, Vec2 b)
        {
            long squared = (b - a).LengthSquared * (PartsPerMm * PartsPerMm), root = IntMath.Sqrt(squared);
            return root * root == squared ? root : root + 1;
        }

        /// <summary>Whole parts, rounded down. So it is never more than any walk between the two with its lines rounded up.</summary>
        public static long LengthDown(Vec2 a, Vec2 b) => IntMath.Sqrt((b - a).LengthSquared * (PartsPerMm * PartsPerMm));

        /// <summary>
        /// True when a walk along the line from the other place can bend around the corner of this point: the line, drawn on in
        /// both directions, passes the corner without coming too close. Further out it could have cut this turn short.
        /// </summary>
        public bool Brushes(int i, Vec2 other)
        {
            Vec2 line = other - _points[i], arm = _points[i] - _corners[i];
            long cross = (long)line.X * arm.Y - (long)line.Y * arm.X, radius = _grid.BodyRadiusMm;
            return cross * cross >= radius * radius * line.LengthSquared;
        }

        private void AddCorner(int column, int row, List<Vec2> points, List<Vec2> corners)
        {
            // Of the four squares around this place exactly one must be solid. The open side is opposite to it.
            int solid = 0, east = 0, north = 0;
            for (int i = 0; i < 4; i++)
            {
                int x = column - (i & 1), y = row - (i >> 1);
                if (x < 0 || y < 0 || x >= _grid.Width || y >= _grid.Height || _grid.IsGround(y * _grid.Width + x)) continue;
                solid++;
                east = (i & 1) == 0 ? -1 : 1;
                north = i >> 1 == 0 ? -1 : 1;
            }
            if (solid != 1) return;

            var corner = new Vec2(_grid.Origin.X + column * NavGrid.CellMm, _grid.Origin.Y + row * NavGrid.CellMm);
            // 1 / cos(11.25 degrees) is 1.0196, and the rest makes up for rounding.
            int radius = _grid.BodyRadiusMm, distance = radius == 0 ? 0 : radius + radius / 50 + 2;
            int count = radius == 0 ? 1 : Cosine.Length;
            for (int i = 0; i < count; i++)
            {
                // Counted from the east-west line on every side, so mirrored corners get mirrored points.
                var point = corner + new Vec2(
                    east * (int)IntMath.DivRound((long)distance * Cosine[i], 10_000),
                    north * (int)IntMath.DivRound((long)distance * Cosine[Cosine.Length - 1 - i], 10_000));
                if (!_grid.Fits(point)) continue;
                points.Add(point);
                corners.Add(corner);
            }
        }
    }
}
