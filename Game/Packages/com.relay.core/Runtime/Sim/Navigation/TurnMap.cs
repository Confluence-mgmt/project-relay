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

        public TurnMap(NavGrid grid)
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
            _first = new int[_points.Length + 1];
            long radiusSquared = (long)grid.BodyRadiusMm * grid.BodyRadiusMm;
            for (int a = 0; a < _points.Length; a++)
            {
                long x = _points[a].X, y = _points[a].Y, armX = x - _corners[a].X, armY = y - _corners[a].Y;
                for (int b = a + 1; b < _points.Length; b++)
                {
                    // This is Brushes(a, b) written out. It turns nearly all of the millions of pairs away.
                    long lineX = _points[b].X - x, lineY = _points[b].Y - y, cross = lineX * armY - lineY * armX;
                    if (cross * cross < radiusSquared * (lineX * lineX + lineY * lineY)) continue;
                    if (_points[a] == _points[b] || !Brushes(b, _points[a])) continue;
                    if (!grid.FitsAlong(_points[a], _points[b])) continue;
                    from.Add(a);
                    to.Add(b);
                    _first[a + 1]++;
                    _first[b + 1]++;
                }
            }
            for (int i = 0; i < _points.Length; i++) _first[i + 1] += _first[i];
            _links = new int[from.Count * 2];
            _lengths = new long[_links.Length];
            var filled = new int[_points.Length];
            for (int i = 0; i < from.Count; i++)
            {
                int a = from[i], b = to[i], ab = _first[a] + filled[a]++, ba = _first[b] + filled[b]++;
                _links[ab] = b;
                _links[ba] = a;
                _lengths[ab] = _lengths[ba] = LengthUp(_points[a], _points[b]);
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
