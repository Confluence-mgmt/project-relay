namespace Relay.Sim.Tests
{
    /// <summary>Test grids, and a slow, plain route search to compare with.</summary>
    internal static class Grids
    {
        public const int HeroRadius = 500;

        /// <summary>North, then clockwise.</summary>
        public static readonly (int X, int Y)[] Clock = { (0, 1), (1, 1), (1, 0), (1, -1), (0, -1), (-1, -1), (-1, 0), (-1, 1) };

        /// <summary>One string per row, the north row first. '#' is forest.</summary>
        public static NavGrid Draw(int radius, params string[] rows)
        {
            int width = rows[0].Length, height = rows.Length;
            var ground = new bool[width * height];
            for (int i = 0; i < ground.Length; i++) ground[i] = rows[height - 1 - i / width][i % width] != '#';
            return new NavGrid(default, width, height, ground, radius);
        }

        public static NavGrid Random(Random random, int width, int height, int radius, int blockedPercent, int blockSize, bool centred = false)
        {
            var ground = new bool[width * height];
            Array.Fill(ground, true);
            int blocks = ground.Length * blockedPercent / 100 / (blockSize * blockSize);
            for (int i = 0; i < blocks; i++)
            {
                int left = random.Next(width), bottom = random.Next(height);
                for (int y = bottom; y < Math.Min(height, bottom + blockSize); y++)
                    for (int x = left; x < Math.Min(width, left + blockSize); x++) ground[y * width + x] = false;
            }
            int west = centred ? -width * NavGrid.CellMm / 2 : random.Next(-9000, 9000);
            return new NavGrid(new Vec2(west, random.Next(-9000, 9000)), width, height, ground, radius);
        }

        /// <summary>The real map with all gates standing, drawn as in MapTests.Ground_is_the_union_in_section_06, which proves that it is the same.</summary>
        public static NavGrid MapSized()
        {
            const int width = 576, height = 320;
            var ground = new bool[width * height];
            for (int i = 0; i < ground.Length; i++)
            {
                double x = -Math.Abs((i % width + 0.5) * 0.25 - 72), y = Math.Abs((i / width + 0.5) * 0.25 - 40);
                bool Path(double wide, params double[] p)
                {
                    for (int n = 0; n + 3 < p.Length; n += 2)
                    {
                        double dx = p[n + 2] - p[n], dy = p[n + 3] - p[n + 1];
                        double t = Math.Clamp(((x - p[n]) * dx + (y - p[n + 1]) * dy) / (dx * dx + dy * dy), 0, 1);
                        if (Disc(p[n] + t * dx, p[n + 1] + t * dy, wide / 2)) return true;
                    }
                    return false;
                }
                bool Disc(double cx, double cy, double r) => (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r;
                bool open = Path(8, -62, 0, -46, 26, 0, 26) || Disc(-62, 0, 11) || Disc(-27, 13, 5) || Disc(-39, 0, 5) || Disc(0, 0, 9)
                    || Path(5, -27, 13, -39, 0) || Path(5, -62, 0, -39, 0, 0, 0) || Path(5, -46, 26, -27, 13, -15, 19, -9, 26)
                    || Path(5, -27, 13, -7, 6) || Path(5, -68, 0, -27, 13);
                bool wall = (Math.Abs(x + 21) <= 4 && Math.Abs(y - 6) <= 1.5) || Disc(-62, 0, 3) || Disc(-46, 26, 2);
                ground[i] = open && !wall;
            }
            return new NavGrid(new Vec2(-72_000, -40_000), width, height, ground, HeroRadius);
        }

        /// <summary>The same grid with east and west swapped.</summary>
        public static NavGrid Mirror(NavGrid grid)
        {
            var ground = new bool[grid.CellCount];
            for (int cell = 0; cell < ground.Length; cell++) ground[MirrorCell(grid, cell)] = grid.IsGround(cell);
            var origin = new Vec2(-grid.Origin.X - grid.Width * NavGrid.CellMm, grid.Origin.Y);
            return new NavGrid(origin, grid.Width, grid.Height, ground, grid.BodyRadiusMm);
        }

        public static int MirrorCell(NavGrid grid, int cell) => cell - cell % grid.Width + grid.Width - 1 - cell % grid.Width;

        public static int[] Standable(NavGrid grid) => Enumerable.Range(0, grid.CellCount).Where(grid.CanStand).ToArray();

        /// <summary>The cell one step away, or -1 when the edge, a wall or a corner is in the way.</summary>
        public static int Step(NavGrid grid, int cell, int direction)
        {
            var (dx, dy) = Clock[direction];
            int x = cell % grid.Width, y = cell / grid.Width;
            bool Free(int column, int row) =>
                column >= 0 && column < grid.Width && row >= 0 && row < grid.Height && grid.CanStand(row * grid.Width + column);
            return Free(x + dx, y + dy) && Free(x + dx, y) && Free(x, y + dy) ? (y + dy) * grid.Width + x + dx : -1;
        }

        public static int StepCost(int direction) => direction % 2 == 0 ? PathFinder.StraightCost : PathFinder.DiagonalCost;

        /// <summary>Cost from every cell to the goal, int.MaxValue where there is no route.</summary>
        public static int[] Dijkstra(NavGrid grid, int goal)
        {
            var cost = new int[grid.CellCount];
            Array.Fill(cost, int.MaxValue);
            cost[goal] = 0;
            var queue = new PriorityQueue<int, int>();
            queue.Enqueue(goal, 0);
            while (queue.TryDequeue(out int cell, out int at))
            {
                if (at > cost[cell]) continue;
                for (int d = 0; d < 8; d++)
                {
                    int next = Step(grid, cell, d);
                    if (next < 0 || at + StepCost(d) >= cost[next]) continue;
                    cost[next] = at + StepCost(d);
                    queue.Enqueue(next, cost[next]);
                }
            }
            return cost;
        }

        /// <summary>Distance from a straight move to the nearest forest square, found without the exact code.</summary>
        public static double DistanceToForest(NavGrid grid, Vec2 a, Vec2 b)
        {
            double nearest = double.MaxValue;
            for (int cell = 0; cell < grid.CellCount; cell++)
            {
                if (grid.IsGround(cell)) continue;
                Vec2 centre = grid.CenterOf(cell);
                double At(double t)
                {
                    double x = a.X + (b.X - (double)a.X) * t - centre.X, y = a.Y + (b.Y - (double)a.Y) * t - centre.Y;
                    return Math.Sqrt(Math.Pow(Math.Max(Math.Abs(x) - 125, 0), 2) + Math.Pow(Math.Max(Math.Abs(y) - 125, 0), 2));
                }
                // The distance to a square along a line falls and then rises, so narrowing in on the lowest point works.
                double low = 0, high = 1;
                for (int i = 0; i < 45; i++)
                {
                    double left = low + (high - low) / 3, right = high - (high - low) / 3;
                    if (At(left) <= At(right)) high = right;
                    else low = left;
                }
                nearest = Math.Min(nearest, Math.Min(At(low), Math.Min(At(0), At(1))));
            }
            return nearest;
        }
    }
}
