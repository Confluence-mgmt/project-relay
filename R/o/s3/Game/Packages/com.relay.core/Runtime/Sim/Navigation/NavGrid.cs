using System;

namespace Relay.Sim
{
    /// <summary>
    /// Where one size of body can stand and walk: a map cut into 250 mm squares (SPEC section 06). Never changes after it
    /// is made. When a wall goes up or a gate falls, <see cref="After"/> makes a new one.
    /// <para>There are two layers. <b>Ground</b> is the map as drawn: a square is open ground or solid.
    /// <b>CanStand</b> is worked out from it: the whole body fits when its centre is on the middle of that square.
    /// So draw the map as it looks, and do not shrink it for the hero's radius. Routes only use the second layer.</para>
    /// <para>The outer edge of the grid stops the centre of a body, not its outline, like <see cref="Crossroads.Contains"/>.
    /// Touching a solid square is allowed, overlapping it is not.</para>
    /// <para>A cell is a plain number: row * Width + column, from the south-west corner.</para>
    /// </summary>
    public sealed class NavGrid
    {
        public const int CellMm = 250;

        // Column and row steps for the eight directions: north, then clockwise.
        internal static readonly int[] StepX = { 0, 1, 1, 1, 0, -1, -1, -1 };
        internal static readonly int[] StepY = { 1, 1, 0, -1, -1, -1, 0, 1 };

        private readonly bool[] _ground;
        private readonly bool[] _canStand;
        private readonly bool[] _roomy;  // the body fits on every point of this cell
        private readonly byte[] _steps;  // bit d is set when a body can step in direction d
        private readonly int[] _regions; // cells with the same number can reach each other, 0 cannot be stood on
        private readonly int _reach;     // solid squares further away than this many cells never matter

        /// <param name="origin">The south-west corner.</param>
        /// <param name="width">Cells from west to east.</param>
        /// <param name="height">Cells from south to north.</param>
        /// <param name="ground">True for open ground, one entry per cell. It is copied.</param>
        /// <param name="bodyRadiusMm">500 for a hero.</param>
        public NavGrid(Vec2 origin, int width, int height, bool[] ground, int bodyRadiusMm)
        {
            if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
            if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));
            if (bodyRadiusMm < 0) throw new ArgumentOutOfRangeException(nameof(bodyRadiusMm));
            if (ground == null) throw new ArgumentNullException(nameof(ground));
            if (ground.Length != width * height) throw new ArgumentException("One entry per cell is needed.", nameof(ground));
            Origin = origin;
            Width = width;
            Height = height;
            BodyRadiusMm = bodyRadiusMm;
            _ground = (bool[])ground.Clone();
            _reach = (bodyRadiusMm + CellMm - 1) / CellMm;

            _canStand = new bool[ground.Length];
            _roomy = new bool[ground.Length];
            _steps = new byte[ground.Length];
            WorkOut(0, 0, width - 1, height - 1);
            _regions = FindRegions();
            Turns = new TurnMap(this);
        }

        /// <summary>The grid <paramref name="before"/>, with other ground from one column and row to another.</summary>
        private NavGrid(NavGrid before, bool[] ground, int west, int south, int east, int north)
        {
            Origin = before.Origin;
            Width = before.Width;
            Height = before.Height;
            BodyRadiusMm = before.BodyRadiusMm;
            _ground = ground;
            _reach = before._reach;
            _canStand = (bool[])before._canStand.Clone();
            _roomy = (bool[])before._roomy.Clone();
            _steps = (byte[])before._steps.Clone();
            WorkOut(west, south, east, north);
            _regions = FindRegions();
            Turns = new TurnMap(this, before.Turns,
                Origin + new Vec2(west * CellMm, south * CellMm), Origin + new Vec2((east + 1) * CellMm, (north + 1) * CellMm));
        }

        /// <summary>
        /// The grid for the same body after some squares changed. It is exactly what a new grid of that ground would be, but takes a
        /// small part of the time when the changed squares are close together. So let gates fall one at a time.
        /// Too slow for a tick all the same.
        /// </summary>
        /// <param name="ground">All of it, as in the constructor. It is copied.</param>
        public NavGrid After(bool[] ground)
        {
            if (ground == null) throw new ArgumentNullException(nameof(ground));
            if (ground.Length != CellCount) throw new ArgumentException("One entry per cell is needed.", nameof(ground));
            int west = Width, south = Height, east = -1, north = -1;
            for (int cell = 0; cell < ground.Length; cell++)
            {
                if (ground[cell] == _ground[cell]) continue;
                int column = cell % Width, row = cell / Width;
                west = Math.Min(west, column);
                east = Math.Max(east, column);
                south = Math.Min(south, row);
                north = Math.Max(north, row);
            }
            return east < 0 ? this : new NavGrid(this, (bool[])ground.Clone(), west, south, east, north);
        }

        /// <summary>Where a body can stand and step, for every cell that the ground from one column and row to another matters to.</summary>
        private void WorkOut(int west, int south, int east, int north)
        {
            ForEach(_reach, cell =>
            {
                _roomy[cell] = IsAllGroundAround(cell);
                _canStand[cell] = _roomy[cell] || Fits(CenterOf(cell));
            });
            ForEach(_reach + 1, cell => _steps[cell] = FindSteps(cell));

            void ForEach(int around, Action<int> work)
            {
                for (int row = Math.Max(south - around, 0); row <= Math.Min(north + around, Height - 1); row++)
                    for (int column = Math.Max(west - around, 0); column <= Math.Min(east + around, Width - 1); column++) work(row * Width + column);
            }
        }

        public Vec2 Origin { get; }
        public int Width { get; }
        public int Height { get; }
        public int BodyRadiusMm { get; }
        public int CellCount => _ground.Length;

        /// <summary>The square itself is open ground, whether or not a body fits there.</summary>
        public bool IsGround(int cell) => _ground[cell];

        /// <summary>A body fits with its centre on the middle of this cell.</summary>
        public bool CanStand(int cell) => _canStand[cell];

        /// <summary>
        /// The cell a point is in, or -1 outside the grid. The outer edge is inside. A point on the line between two cells
        /// belongs to the one further from the middle of the grid, so mirrored points are in mirrored cells.
        /// On the line down the middle, x = 0 on the map, there is no further one. There a walker from the west gets the cell
        /// to the east and a walker from the east the cell to the west, which are mirrored too. For y, the middle goes north.
        /// </summary>
        public int CellAt(Vec2 point, MapSide side)
        {
            bool middleGoesDown = MapSides.IsEast(side);
            if (!Contains(point)) return -1;
            return Index((long)point.Y - Origin.Y, (long)Height * CellMm, false) * Width
                + Index((long)point.X - Origin.X, (long)Width * CellMm, middleGoesDown);
        }

        private static int Index(long offset, long size, bool middleGoesDown)
        {
            bool down = offset * 2 > size || (offset * 2 == size && middleGoesDown);
            return (int)((down ? offset - 1 : offset) / CellMm);
        }

        private bool Contains(Vec2 point)
        {
            long x = (long)point.X - Origin.X, y = (long)point.Y - Origin.Y;
            return x >= 0 && y >= 0 && x <= (long)Width * CellMm && y <= (long)Height * CellMm;
        }

        public Vec2 CenterOf(int cell)
        {
            if (cell < 0 || cell >= CellCount) throw new ArgumentOutOfRangeException(nameof(cell));
            return new Vec2(Origin.X + cell % Width * CellMm + CellMm / 2, Origin.Y + cell / Width * CellMm + CellMm / 2);
        }

        /// <summary>True when a body fits with its centre on exactly this point.</summary>
        public bool Fits(Vec2 point) => FitsAlong(point, point);

        /// <summary>True when a body can go straight from one point to the other without overlapping a solid square. Exact.</summary>
        public bool FitsAlong(Vec2 from, Vec2 to)
        {
            if (!Contains(from) || !Contains(to) || RunsIntoForest(from, to)) return false;

            // Go south to north, and look at each cell the line passes in each row. Taking a few too many does no harm.
            if (from.Y > to.Y) (from, to) = (to, from);
            int firstRow = Math.Max((from.Y - Origin.Y - 1) / CellMm, 0), lastRow = Math.Min((to.Y - Origin.Y) / CellMm, Height - 1);
            long rise = (long)to.Y - from.Y, run = (long)to.X - from.X;
            for (int row = firstRow; row <= lastRow; row++)
            {
                int enter = from.X, leave = to.X;
                if (rise > 0)
                {
                    long south = Math.Max((long)Origin.Y + row * CellMm - from.Y, 0);
                    long north = Math.Min((long)Origin.Y + (row + 1) * CellMm - from.Y, rise);
                    enter = from.X + (int)(run * south / rise);
                    leave = from.X + (int)(run * north / rise);
                }
                // The two divisions drop less than a millimetre each, so one more on both sides covers that.
                int west = Math.Max((Math.Min(enter, leave) - Origin.X - 2) / CellMm, 0);
                int east = Math.Min((Math.Max(enter, leave) - Origin.X + 1) / CellMm, Width - 1);
                for (int column = west; column <= east; column++)
                    if (!_roomy[row * Width + column] && HitsSolidNear(column, row, from, to)) return false;
            }
            return true;
        }

        /// <summary>
        /// True when a point on its way from one place to another touches a solid square, edge and corners included, so nothing
        /// slips between two squares. The body does not matter, and outside the grid nothing is solid. It goes along the line and
        /// ends at the first solid square.
        /// </summary>
        /// <param name="time">When it first touches one. Rounded down, to the last step that is not after it.</param>
        /// <param name="looked">
        /// How many squares it looked at, for tests: those that the line touches, and now and then one beside it.
        /// </param>
        public bool FirstSolid(Vec2 from, Vec2 to, out ImpactTime time, out int looked)
        {
            time = default;
            looked = 0;
            long rise = (long)to.Y - from.Y, run = (long)to.X - from.X;
            int stepX = run < 0 ? -1 : 1, stepY = rise < 0 ? -1 : 1;
            // Edges count, so a line along the edge between two rows is in both.
            int south = Index(Math.Min(from.Y, to.Y) - 1L, Origin.Y, Height), north = Index(Math.Max(from.Y, to.Y), Origin.Y, Height);
            bool found = false;
            for (int row = rise < 0 ? north : south; row >= south && row <= north; row += stepY)
            {
                long enter = from.X, leave = to.X;
                if (rise != 0)
                {
                    long low = Math.Max((long)Origin.Y + row * CellMm, Math.Min(from.Y, to.Y)), high = Math.Min((long)Origin.Y + (row + 1) * CellMm, Math.Max(from.Y, to.Y));
                    if (low > high) continue; // outside the grid
                    enter = from.X + run * (low - from.Y) / rise;
                    leave = from.X + run * (high - from.Y) / rise;
                }
                // The two divisions drop less than a millimetre each, so one more on both sides covers that.
                int west = Index(Math.Min(enter, leave) - 2, Origin.X, Width), east = Index(Math.Max(enter, leave) + 1, Origin.X, Width);
                for (int column = run < 0 ? east : west; column >= west && column <= east; column += stepX)
                {
                    looked++;
                    int cell = row * Width + column;
                    if (_ground[cell] || !Touches(CenterOf(cell), from, to, out ImpactTime touched)) continue;
                    if (!found || touched < time) time = touched;
                    found = true;
                    break; // the squares after it in this row are not touched earlier
                }
                if (found && rise != 0) break; // nor are the later rows. Along an edge both rows are touched at once
            }
            return found;

            static int Index(long place, int origin, int count) => (int)Math.Clamp((place - origin) / CellMm, 0, count - 1);
        }

        /// <summary>When a point on its way first touches a square, rounded down.</summary>
        private static bool Touches(Vec2 square, Vec2 from, Vec2 to, out ImpactTime time)
        {
            time = default;
            // The part of the way that is inside, as two fractions. It gets shorter with each axis.
            long enter = 0, enterOf = 1, leave = 1, leaveOf = 1;
            for (int axis = 0; axis < 2; axis++)
            {
                long start = axis == 0 ? (long)from.X - square.X : (long)from.Y - square.Y;
                long move = axis == 0 ? (long)to.X - from.X : (long)to.Y - from.Y;
                if (move < 0) (start, move) = (-start, -move);
                long first = -CellMm / 2 - start, last = CellMm / 2 - start;
                if (move == 0)
                {
                    if (first > 0 || last < 0) return false;
                    continue;
                }
                if (first * enterOf > enter * move) (enter, enterOf) = (first, move);
                if (last * leaveOf < leave * move) (leave, leaveOf) = (last, move);
            }
            if (enter * leaveOf > leave * enterOf) return false;
            time = new ImpactTime((int)(enter * ImpactTime.Denominator / enterOf));
            return true;
        }

        /// <summary>
        /// A quick look at a few places along a long line, which finds most lines that are blocked. It only saves time: when
        /// it says yes, the slow look says so too, because a body wider than the rounding cannot have its middle in a solid square.
        /// </summary>
        private bool RunsIntoForest(Vec2 from, Vec2 to)
        {
            const int parts = 16;
            long run = (long)to.X - from.X, rise = (long)to.Y - from.Y;
            if (BodyRadiusMm < 2 || Math.Abs(run) + Math.Abs(rise) < parts * CellMm) return false;
            for (int i = 1; i < parts; i++)
            {
                int column = (int)((from.X - (long)Origin.X + run * i / parts) / CellMm), row = (int)((from.Y - (long)Origin.Y + rise * i / parts) / CellMm);
                if (column < Width && row < Height && !_ground[row * Width + column]) return true;
            }
            return false;
        }

        private bool HitsSolidNear(int column, int row, Vec2 from, Vec2 to)
        {
            int east = Math.Min(column + _reach, Width - 1), north = Math.Min(row + _reach, Height - 1);
            for (int y = Math.Max(row - _reach, 0); y <= north; y++)
                for (int x = Math.Max(column - _reach, 0); x <= east; x++)
                    if (!_ground[y * Width + x] && Overlaps(CenterOf(y * Width + x), from, to)) return true;
            return false;
        }

        /// <summary>
        /// A place a little further from everything solid that a body at this point nearly touches, in a clear line. The point
        /// itself when nothing is near or there is no room. A body pressed against a corner sees only a few degrees around it,
        /// and from here it sees the next places to turn on both sides.
        /// </summary>
        internal Vec2 StepAway(Vec2 point)
        {
            int step = BodyRadiusMm / 25, column = (int)(((long)point.X - Origin.X) / CellMm), row = (int)(((long)point.Y - Origin.Y) / CellMm);
            long near = BodyRadiusMm + step, x = 0, y = 0;
            for (int r = Math.Max(row - _reach - 1, 0); r <= Math.Min(row + _reach + 1, Height - 1); r++)
            {
                for (int c = Math.Max(column - _reach - 1, 0); c <= Math.Min(column + _reach + 1, Width - 1); c++)
                {
                    if (_ground[r * Width + c]) continue;
                    Vec2 away = point - CenterOf(r * Width + c); // from the nearest place on the square, once both lines are done
                    long awayX = Math.Sign(away.X) * Math.Max(Math.Abs((long)away.X) - CellMm / 2, 0);
                    long awayY = Math.Sign(away.Y) * Math.Max(Math.Abs((long)away.Y) - CellMm / 2, 0);
                    if (awayX * awayX + awayY * awayY >= near * near) continue;
                    x += awayX;
                    y += awayY;
                }
            }
            long length = IntMath.Sqrt(x * x + y * y);
            if (length == 0) return point;
            Vec2 to = point + new Vec2((int)IntMath.DivRound(x * step, length), (int)IntMath.DivRound(y * step, length));
            return FitsAlong(point, to) ? to : point;
        }

        /// <summary>True when the moving body gets closer to a solid square than its radius.</summary>
        private bool Overlaps(Vec2 square, Vec2 from, Vec2 to)
        {
            // The square is now around zero. The closest approach is at an end of the move or at a corner of the square,
            // unless the move goes through the square.
            const int half = CellMm / 2;
            Vec2 a = from - square, b = to - square;
            long radiusSquared = (long)BodyRadiusMm * BodyRadiusMm;
            if (ToSquare(a) < radiusSquared || ToSquare(b) < radiusSquared) return true;

            Vec2 move = b - a;
            long moveSquared = move.LengthSquared;
            bool left = false, right = false;
            for (int corner = 0; corner < 4; corner++)
            {
                Vec2 toCorner = new Vec2((corner & 1) == 0 ? -half : half, (corner & 2) == 0 ? -half : half) - a;
                long along = Vec2.Dot(toCorner, move);
                long cross = (long)move.X * toCorner.Y - (long)move.Y * toCorner.X;
                if (cross > 0) left = true;
                if (cross < 0) right = true;
                // As in Sweep: |cross| < root of n, for whole numbers, is |cross| <= the root of n - 1 rounded down.
                if (along > 0 && along < moveSquared && radiusSquared > 0
                    && Math.Abs(cross) <= IntMath.Sqrt(radiusSquared * moveSquared - 1)) return true;
            }
            bool sameColumn = Math.Max(a.X, b.X) > -half && Math.Min(a.X, b.X) < half;
            bool sameRow = Math.Max(a.Y, b.Y) > -half && Math.Min(a.Y, b.Y) < half;
            return sameColumn && sameRow && ((left && right) || moveSquared == 0);
        }

        /// <summary>Squared distance from a point to a cell around zero.</summary>
        private static long ToSquare(Vec2 point)
        {
            long x = Math.Max(Math.Abs(point.X) - CellMm / 2, 0), y = Math.Max(Math.Abs(point.Y) - CellMm / 2, 0);
            return x * x + y * y;
        }

        private bool IsAllGroundAround(int cell)
        {
            int column = cell % Width, row = cell / Width;
            int east = Math.Min(column + _reach, Width - 1), north = Math.Min(row + _reach, Height - 1);
            for (int y = Math.Max(row - _reach, 0); y <= north; y++)
                for (int x = Math.Max(column - _reach, 0); x <= east; x++)
                    if (!_ground[y * Width + x]) return false;
            return true;
        }

        private byte FindSteps(int cell)
        {
            if (!_canStand[cell]) return 0;
            int steps = 0;
            for (int d = 0; d < 8; d++)
            {
                int column = cell % Width + StepX[d], row = cell / Width + StepY[d];
                if (column < 0 || column >= Width || row < 0 || row >= Height) continue;
                int next = row * Width + column;
                if (!_canStand[next]) continue;
                // A slanted step needs both cells beside it, so no corner is cut. That also gives the body room halfway:
                // a solid square that is too close there is even closer to one of those two cells.
                if (d % 2 == 1 && (!_canStand[cell + StepX[d]] || !_canStand[next - StepX[d]])) continue;
                steps |= 1 << d;
            }
            return (byte)steps;
        }

        private int[] FindRegions()
        {
            var regions = new int[CellCount];
            var queue = new int[CellCount];
            int count = 0;
            for (int first = 0; first < CellCount; first++)
            {
                if (!_canStand[first] || regions[first] != 0) continue;
                regions[first] = ++count;
                queue[0] = first;
                for (int read = 0, write = 1; read < write; read++)
                {
                    for (int d = 0; d < 8; d++)
                    {
                        if (!CanStep(queue[read], d)) continue;
                        int next = queue[read] + StepY[d] * Width + StepX[d];
                        if (regions[next] != 0) continue;
                        regions[next] = count;
                        queue[write++] = next;
                    }
                }
            }
            return regions;
        }

        internal bool CanStep(int cell, int direction) => (_steps[cell] >> direction & 1) != 0;

        /// <summary>Per cell, bit d is set when a body can step in direction d. For reading only.</summary>
        internal byte[] Steps => _steps;

        /// <summary>Where shortest walks turn on this grid.</summary>
        internal TurnMap Turns { get; }

        internal int RegionOf(int cell) => _regions[cell];

        /// <summary>
        /// The cell to stand on that is nearest to a point, measured to its centre, or -1. Equally near cells go north
        /// first, then clockwise for west and counter-clockwise for east, as seen from the point.
        /// </summary>
        /// <param name="region">Only cells in this region. 0 takes any.</param>
        /// <param name="clearWalk">Only cells a body can go straight to from the point.</param>
        internal int NearestStandable(Vec2 point, MapSide side, int region, bool clearWalk)
        {
            // Look in growing square rings around the point, or around the edge nearest to it.
            int column = (int)Math.Min(Math.Max(((long)point.X - Origin.X) / CellMm, 0), Width - 1);
            int row = (int)Math.Min(Math.Max(((long)point.Y - Origin.Y) / CellMm, 0), Height - 1);
            int best = -1, turn = MapSides.IsEast(side) ? -1 : 1;
            long bestX = 0, bestY = 0, bestSquared = long.MaxValue;
            for (int ring = 0; ring < Math.Max(Width, Height); ring++)
            {
                long closest = (long)ring * CellMm - CellMm / 2;
                if (ring > 0 && closest * closest > bestSquared) break;
                for (int y = Math.Max(row - ring, 0); y <= Math.Min(row + ring, Height - 1); y++)
                {
                    bool fullRow = y == row - ring || y == row + ring;
                    for (int x = column - ring; x <= column + ring; x += fullRow || ring == 0 ? 1 : 2 * ring)
                    {
                        if (x < 0 || x >= Width) continue;
                        int cell = y * Width + x;
                        if (!_canStand[cell] || (region != 0 && _regions[cell] != region)) continue;
                        long dx = (long)Origin.X + x * CellMm + CellMm / 2 - point.X, dy = (long)Origin.Y + y * CellMm + CellMm / 2 - point.Y;
                        long squared = dx * dx + dy * dy;
                        if (squared > bestSquared || (squared == bestSquared && CompareTurn(dx * turn, dy, bestX * turn, bestY) >= 0)) continue;
                        if (clearWalk && !FitsAlong(point, CenterOf(cell))) continue;
                        (best, bestX, bestY, bestSquared) = (cell, dx, dy, squared);
                    }
                }
            }
            return best;
        }

        /// <summary>
        /// Below zero when the first offset comes before the second, starting north and turning clockwise. Zero when both
        /// point the same way. For counter-clockwise, negate both x.
        /// </summary>
        internal static int CompareTurn(long x, long y, long otherX, long otherY)
        {
            bool west = x < 0 || (x == 0 && y < 0), otherWest = otherX < 0 || (otherX == 0 && otherY < 0);
            return west != otherWest ? west.CompareTo(otherWest) : (x * otherY).CompareTo(y * otherX);
        }
    }
}
