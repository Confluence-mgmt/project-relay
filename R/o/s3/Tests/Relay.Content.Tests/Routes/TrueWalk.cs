using Relay.Sim;

namespace Relay.Content.Tests
{
    /// <summary>
    /// The true shortest walk of a round body, found slowly and with decimals, to judge the real route search by. It shares
    /// nothing with it: it only reads which squares are ground.
    /// <para>The centre of the body must stay one radius away from everything solid. So the shortest walk is a tight string:
    /// straight lines that touch circles around the corners of the forest, and arcs along those circles. This lists every
    /// line that touches two circles, once, and then searches over lines and arcs. Nothing is rounded to a grid or to a set
    /// of directions.</para>
    /// </summary>
    internal sealed class TrueWalk
    {
        private const double Cell = NavGrid.CellMm, Tiny = 1e-4;

        private readonly NavGrid _grid;
        private readonly double _radius;
        private readonly List<Corner> _corners = new List<Corner>();
        private readonly List<int>[] _near;    // per cell, the corners a body in that cell could touch
        private readonly List<Stop> _stops = new List<Stop>();
        private readonly int[][] _onCircle;    // stops per corner and way round, in the order they are passed

        /// <summary>A corner that sticks out of the forest. SignX and SignY point to the open side.</summary>
        private readonly record struct Corner(double X, double Y, int SignX, int SignY, List<(double From, double To)> Free);

        /// <summary>A place where a straight line touches a circle. Turn is 1 for counter-clockwise walking, -1 for clockwise.</summary>
        private sealed class Stop
        {
            public int Corner, Turn, Partner = -1; // the other end of the line, walked from here to there. -1 when the line comes in
            public double Angle, X, Y, Line;
        }

        public TrueWalk(NavGrid grid)
        {
            _grid = grid;
            _radius = grid.BodyRadiusMm;
            _near = Enumerable.Range(0, grid.CellCount).Select(_ => new List<int>()).ToArray();
            FindCorners();
            FindLines();
            _onCircle = Enumerable.Range(0, _corners.Count * 2).Select(_ => Array.Empty<int>()).ToArray();
            foreach (var group in Enumerable.Range(0, _stops.Count).GroupBy(i => Circle(_stops[i].Corner, _stops[i].Turn)))
                _onCircle[group.Key] = group.OrderBy(i => _stops[i].Angle * _stops[i].Turn).ToArray();
        }

        private static int Circle(int corner, int turn) => corner * 2 + (turn > 0 ? 1 : 0);

        private bool Solid(int column, int row) =>
            column >= 0 && row >= 0 && column < _grid.Width && row < _grid.Height && !_grid.IsGround(row * _grid.Width + column);

        private void FindCorners()
        {
            for (int row = 0; row <= _grid.Height; row++)
            {
                for (int column = 0; column <= _grid.Width; column++)
                {
                    var solid = new[] { (-1, -1), (0, -1), (-1, 0), (0, 0) }.Where(q => Solid(column + q.Item1, row + q.Item2)).ToArray();
                    if (solid.Length == 2 && solid[0].Item1 != solid[1].Item1 && solid[0].Item2 != solid[1].Item2)
                        throw new NotSupportedException("Two squares that touch only at a corner.");
                    if (solid.Length != 1) continue;
                    double x = _grid.Origin.X + column * Cell, y = _grid.Origin.Y + row * Cell;
                    int reach = (int)(_radius / Cell) + 2;
                    for (int r = Math.Max(row - reach, 0); r < Math.Min(row + reach, _grid.Height); r++)
                        for (int c = Math.Max(column - reach, 0); c < Math.Min(column + reach, _grid.Width); c++)
                            _near[r * _grid.Width + c].Add(_corners.Count);
                    _corners.Add(new Corner(x, y, solid[0].Item1 < 0 ? 1 : -1, solid[0].Item2 < 0 ? 1 : -1, new List<(double, double)>()));
                }
            }
            // Which parts of each quarter circle can be walked: cut out what is too close to something else solid.
            int limit = (int)(2 * _radius / Cell) + 2;
            foreach (Corner corner in _corners)
            {
                double first = QuarterStart(corner);
                var blocked = new List<(double From, double To)>();
                int column = (int)Math.Round((corner.X - _grid.Origin.X) / Cell), row = (int)Math.Round((corner.Y - _grid.Origin.Y) / Cell);
                for (int r = row - limit; r < row + limit; r++)
                {
                    for (int c = column - limit; c < column + limit; c++)
                    {
                        if (!Solid(c, r)) continue;
                        // The distance from the arc to one square is below the radius on one stretch, or on none. Find it by trying.
                        const int tries = 360;
                        int low = -1, high = -1;
                        for (int i = 0; i <= tries; i++)
                        {
                            if (!TooClose(corner, first + i * Math.PI / 2 / tries, c, r)) continue;
                            if (low < 0) low = i;
                            high = i;
                        }
                        if (low < 0) continue;
                        double At(double i) => first + i * Math.PI / 2 / tries;
                        double Edge(double open, double shut)
                        {
                            for (int i = 0; i < 40; i++)
                            {
                                double middle = (open + shut) / 2;
                                if (TooClose(corner, At(middle), c, r)) shut = middle;
                                else open = middle;
                            }
                            return At(open);
                        }
                        blocked.Add((low == 0 ? At(0) : Edge(low - 1, low), high == tries ? At(tries) : Edge(high + 1, high)));
                    }
                }
                double from = first;
                foreach (var (start, end) in blocked.OrderBy(b => b.From))
                {
                    if (start > from) corner.Free.Add((from, start));
                    from = Math.Max(from, end);
                }
                if (from < first + Math.PI / 2) corner.Free.Add((from, first + Math.PI / 2));
            }
        }

        private static double QuarterStart(Corner corner) => (corner.SignX > 0 ? (corner.SignY > 0 ? 0 : 3) : corner.SignY > 0 ? 1 : 2) * Math.PI / 2;

        private bool TooClose(Corner corner, double angle, int column, int row)
        {
            double x = corner.X + _radius * Math.Cos(angle) - _grid.Origin.X, y = corner.Y + _radius * Math.Sin(angle) - _grid.Origin.Y;
            double dx = Math.Max(Math.Abs(x - (column + 0.5) * Cell) - Cell / 2, 0), dy = Math.Max(Math.Abs(y - (row + 0.5) * Cell) - Cell / 2, 0);
            return dx * dx + dy * dy < (_radius - Tiny) * (_radius - Tiny);
        }

        /// <summary>The angle, brought into the quarter of this corner, and the walkable stretch it is on, or -1.</summary>
        private int Stretch(Corner corner, ref double angle)
        {
            double first = QuarterStart(corner);
            while (angle < first - 1e-7) angle += 2 * Math.PI;
            while (angle > first + 2 * Math.PI - 1e-7) angle -= 2 * Math.PI;
            for (int i = 0; i < corner.Free.Count; i++)
                if (angle >= corner.Free[i].From - 1e-7 && angle <= corner.Free[i].To + 1e-7) return i;
            return -1;
        }

        private void FindLines()
        {
            for (int a = 0; a < _corners.Count; a++)
            {
                for (int b = a + 1; b < _corners.Count; b++)
                {
                    double dx = _corners[b].X - _corners[a].X, dy = _corners[b].Y - _corners[a].Y, apart = Math.Sqrt(dx * dx + dy * dy);
                    double way = Math.Atan2(dy, dx);
                    foreach (int turnA in new[] { 1, -1 })
                    {
                        // Walking counter-clockwise, the circle is on the left, so its touching point is a quarter turn to the right.
                        AddLine(a, turnA, way - turnA * Math.PI / 2, b, turnA, way - turnA * Math.PI / 2);
                        if (apart < 2 * _radius) continue; // no crossing line between circles that overlap
                        double lean = way + turnA * Math.Asin(2 * _radius / apart);
                        AddLine(a, turnA, lean - turnA * Math.PI / 2, b, -turnA, lean + turnA * Math.PI / 2);
                    }
                }
            }
        }

        private void AddLine(int a, int turnA, double angleA, int b, int turnB, double angleB)
        {
            if (Stretch(_corners[a], ref angleA) < 0 || Stretch(_corners[b], ref angleB) < 0) return;
            var (ax, ay) = On(a, angleA);
            var (bx, by) = On(b, angleB);
            if (!Clear(ax, ay, bx, by)) return;
            double line = Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay));
            foreach (var (from, to) in new[] { (0, 1), (1, 0) })
            {
                // The way back is the same line, with both circles walked the other way round.
                int sign = from == 0 ? 1 : -1, count = _stops.Count;
                var ends = new[] { (Corner: a, Turn: turnA, Angle: angleA, X: ax, Y: ay), (Corner: b, Turn: turnB, Angle: angleB, X: bx, Y: by) };
                _stops.Add(new Stop { Corner = ends[from].Corner, Turn = sign * ends[from].Turn, Angle = ends[from].Angle, X = ends[from].X, Y = ends[from].Y, Line = line, Partner = count + 1 });
                _stops.Add(new Stop { Corner = ends[to].Corner, Turn = sign * ends[to].Turn, Angle = ends[to].Angle, X = ends[to].X, Y = ends[to].Y });
            }
        }

        private (double X, double Y) On(int corner, double angle) =>
            (_corners[corner].X + _radius * Math.Cos(angle), _corners[corner].Y + _radius * Math.Sin(angle));

        /// <summary>
        /// A straight walk between two places where the body fits. If it is too close to something in between, then either a
        /// corner is too close, or the line runs right through solid squares, at least 250 mm of it.
        /// </summary>
        private bool Clear(double ax, double ay, double bx, double by)
        {
            double dx = bx - ax, dy = by - ay, squared = dx * dx + dy * dy;
            int samples = (int)(Math.Sqrt(squared) / (Cell / 2)) + 1, last = -1;
            for (int i = 0; i <= samples; i++)
            {
                double x = ax + dx * i / samples, y = ay + dy * i / samples;
                int column = Math.Clamp((int)((x - _grid.Origin.X) / Cell), 0, _grid.Width - 1), row = Math.Clamp((int)((y - _grid.Origin.Y) / Cell), 0, _grid.Height - 1);
                int cell = row * _grid.Width + column;
                if (cell == last) continue;
                last = cell;
                if (!_grid.IsGround(cell)) return false;
                foreach (int near in _near[cell])
                {
                    double cx = _corners[near].X - ax, cy = _corners[near].Y - ay;
                    double t = squared == 0 ? 0 : Math.Clamp((cx * dx + cy * dy) / squared, 0, 1);
                    cx -= t * dx;
                    cy -= t * dy;
                    if (cx * cx + cy * cy < (_radius - Tiny) * (_radius - Tiny)) return false;
                }
            }
            return true;
        }

        /// <summary>Lines from a point that touch a circle and go on around it.</summary>
        private List<Stop> Touching(double x, double y, Func<double, double, bool> useful)
        {
            var found = new List<Stop>();
            for (int i = 0; i < _corners.Count; i++)
            {
                double dx = _corners[i].X - x, dy = _corners[i].Y - y, apart = Math.Sqrt(dx * dx + dy * dy);
                if (apart < _radius - Tiny) throw new ArgumentException("The body does not fit there.");
                foreach (int turn in new[] { 1, -1 })
                {
                    // The circle is on the left when it is walked counter-clockwise, so the line passes to the right of its middle.
                    double angle = Math.Atan2(dy, dx) - turn * Math.Asin(Math.Min(_radius / apart, 1)) - turn * Math.PI / 2;
                    if (Stretch(_corners[i], ref angle) < 0) continue;
                    var (tx, ty) = On(i, angle);
                    if (!useful(tx, ty) || !Clear(x, y, tx, ty)) continue;
                    found.Add(new Stop { Corner = i, Turn = turn, Angle = angle, X = tx, Y = ty, Line = Math.Sqrt((tx - x) * (tx - x) + (ty - y) * (ty - y)) });
                }
            }
            return found;
        }

        /// <summary>The length of the shortest walk, or infinity when there is none that is not longer than the limit.</summary>
        public double Length(Vec2 from, Vec2 to, double limit)
        {
            if (Clear(from.X, from.Y, to.X, to.Y)) return Math.Sqrt((to - from).LengthSquared);
            limit += 1e-3;
            double Left(double x, double y) => Math.Sqrt((x - to.X) * (x - to.X) + (y - to.Y) * (y - to.Y));
            bool Useful(double x, double y) => Left(x, y) + Math.Sqrt((x - from.X) * (x - from.X) + (y - from.Y) * (y - from.Y)) <= limit;

            // A walk out of the goal is a walk to the goal with every circle the other way round.
            var arrivals = Touching(to.X, to.Y, Useful).ToLookup(s => Circle(s.Corner, -s.Turn));
            double best = double.PositiveInfinity;
            var cost = new Dictionary<int, double>();
            var queue = new PriorityQueue<int, double>();
            void Reach(int stop, double length)
            {
                double total = length + Left(_stops[stop].X, _stops[stop].Y);
                if (total > limit || total >= best || (cost.TryGetValue(stop, out double known) && known <= length)) return;
                cost[stop] = length;
                queue.Enqueue(stop, total);
            }
            // From a place on a circle: on to the goal, or to the next stop on the same circle.
            void GoRound(int corner, int turn, double angle, double length, int after)
            {
                double at = angle;
                int stretch = Stretch(_corners[corner], ref at), circle = Circle(corner, turn);
                foreach (Stop leave in arrivals[circle])
                {
                    double other = leave.Angle;
                    if (Stretch(_corners[corner], ref other) == stretch && (other - at) * turn >= -1e-7)
                        best = Math.Min(best, length + Math.Abs(other - at) * _radius + leave.Line);
                }
                int[] stops = _onCircle[circle];
                int next = after;
                if (next < 0)
                {
                    next = 0;
                    while (next < stops.Length && (_stops[stops[next]].Angle - at) * turn < -1e-7) next++;
                }
                if (next >= stops.Length) return;
                double nextAngle = _stops[stops[next]].Angle;
                if (Stretch(_corners[corner], ref nextAngle) == stretch) Reach(stops[next], length + Math.Abs(nextAngle - at) * _radius);
            }
            foreach (Stop first in Touching(from.X, from.Y, Useful)) GoRound(first.Corner, first.Turn, first.Angle, first.Line, -1);
            while (queue.TryDequeue(out int at, out double total) && total < best)
            {
                Stop stop = _stops[at];
                double length = cost[at];
                if (total > length + Left(stop.X, stop.Y) + 1e-9) continue;
                if (stop.Partner >= 0) Reach(stop.Partner, length + stop.Line);
                GoRound(stop.Corner, stop.Turn, stop.Angle, length, Position(at) + 1);
            }
            return best;
        }

        private int Position(int stop) => Array.IndexOf(_onCircle[Circle(_stops[stop].Corner, _stops[stop].Turn)], stop);

        public string Size => $"{_corners.Count} corners, {_stops.Count / 4} lines";
    }
}
