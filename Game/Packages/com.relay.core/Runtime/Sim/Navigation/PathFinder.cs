using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// Finds the way around walls on one <see cref="NavGrid"/>. It keeps its working memory between searches so that a
    /// search allocates nothing, but the answer depends on the grid, the side and the two points only, never on earlier searches.
    /// Use one per simulation, not one for several threads. When a gate falls, <see cref="MoveTo"/> takes the same memory to the
    /// next grid.
    /// </summary>
    public sealed class PathFinder
    {
        /// <summary>
        /// Cost of a step to a side and of a slanted step. 99 / 70 is the root of 2 to within 0.01%, so the cheapest
        /// route is the shortest one, and the numbers stay small. Changing them changes replays.
        /// </summary>
        public const int StraightCost = 70, DiagonalCost = 99;

        // Costs of waiting cells are never further apart than two slanted steps, so this many lists can be used in a circle.
        private const int ListCount = 256;
        private const int None = -1;

        private NavGrid _grid;
        private readonly int[] _stepCells = new int[8];
        private readonly int[,] _onward = new int[8, 4];
        private Node[] _nodes = Array.Empty<Node>(); // these two have room for the largest grid so far
        private readonly int[] _lists = new int[ListCount];
        private int[] _route = Array.Empty<int>();
        private readonly TurnWalk _turnWalk;
        private int _search;

        private struct Node
        {
            public int Search; // the other fields are left over from an older search unless this is the current one
            public int Cost;   // from here to the goal
            public int Todo;   // directions still to try from here, one bit each. Not zero means it waits in a list
            public int Tried;
            public int Next;   // neighbours in that list
            public int Previous;
        }

        public PathFinder(NavGrid grid)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _turnWalk = new TurnWalk(grid);
            Reserve(grid);
            CountSteps();
            for (int d = 0; d < 8; d++)
                for (int open = 0; open < 4; open++) _onward[d, open] = Onward(d, (open & 1) != 0, (open & 2) != 0);
        }

        /// <summary>
        /// From now on it searches this grid. What is left over from the grid before never matters, because every search only
        /// believes what it wrote itself. Allocates nothing when there is room for the grid, see <see cref="Reserve"/>.
        /// </summary>
        internal void MoveTo(NavGrid grid)
        {
            if (grid == _grid) return;
            Reserve(grid);
            _grid = grid;
            _turnWalk.MoveTo(grid);
            CountSteps();
        }

        /// <summary>Makes room for a grid that it may have to search later.</summary>
        internal void Reserve(NavGrid grid)
        {
            if (_nodes.Length < grid.CellCount)
            {
                _nodes = new Node[grid.CellCount];
                _route = new int[grid.CellCount];
            }
            _turnWalk.Reserve(grid);
        }

        private void CountSteps()
        {
            for (int d = 0; d < 8; d++) _stepCells[d] = NavGrid.StepY[d] * _grid.Width + NavGrid.StepX[d];
        }

        /// <summary>
        /// How much the last search had to look at: points, links, lines and cells. The same on every machine, so a test
        /// can hold it to a limit when the clock cannot be trusted. Sorting the waiting points is not in it, and a long line
        /// counts as much as a short one. Never use it in a rule of the game.
        /// </summary>
        public int LastWork { get; private set; }

        /// <summary>
        /// The shortest walk, over any angle and not only the eight of the grid. Its length is within 1% of the true shortest
        /// one on the real map. The waypoints are the points to walk to in a straight line, one after the other. The start is not
        /// among them and the last one is where the walk ends: the exact goal if the body fits there, otherwise the centre of a cell.
        /// The body fits along every leg. The one exception is the first leg when the body starts overlapping something
        /// or wedged where no cell centre is in a clear line. Then that leg leads to the nearest cell it can stand on.
        /// </summary>
        /// <param name="side">Whose walk it is. The mirrored walk of the other side gives exactly the mirrored points.</param>
        /// <param name="waypoints">Emptied first. Empty after <see cref="PathResult.NoRoute"/>.</param>
        public PathResult Find(MapSide side, Vec2 start, Vec2 goal, List<Vec2> waypoints)
        {
            if (waypoints == null) throw new ArgumentNullException(nameof(waypoints));
            waypoints.Clear();
            LastWork = 0;

            int from = _grid.CellAt(start, side);
            bool stuck = false;
            if (from < 0 || !_grid.CanStand(from) || !_grid.FitsAlong(start, _grid.CenterOf(from)))
            {
                from = _grid.Fits(start) ? _grid.NearestStandable(start, side, 0, true) : None;
                stuck = from == None;
                if (stuck) from = _grid.NearestStandable(start, side, 0, false);
                if (from == None) return PathResult.NoRoute;
            }

            PathResult result = PathResult.Goal;
            int to = _grid.CellAt(goal, side);
            if (to < 0 || !_grid.CanStand(to))
            {
                result = PathResult.NearestToGoal;
                to = _grid.NearestStandable(goal, side, _grid.RegionOf(from), false);
            }
            else if (_grid.RegionOf(to) != _grid.RegionOf(from)) return PathResult.NoRoute;

            Vec2 end = _grid.CenterOf(to);
            if (result == PathResult.Goal && _grid.FitsAlong(end, goal)) end = goal;
            if (_grid.FitsAlong(start, end))
            {
                waypoints.Add(end);
                return result;
            }
            bool found = false;
            if (_grid.Fits(start))
            {
                Vec2 first = _grid.StepAway(start), last = _grid.StepAway(end);
                if (first != start) waypoints.Add(first);
                if (_grid.FitsAlong(first, last))
                {
                    found = true;
                    waypoints.Add(last);
                }
                else
                {
                    found = _turnWalk.TryFind(side, first, last, waypoints);
                    LastWork = _turnWalk.Work;
                }
                if (!found) waypoints.Clear();
                else if (last != end) waypoints.Add(end);
            }
            if (!found && stuck)
            {
                // The one leg that may not be clear: out of whatever the body is stuck in.
                Vec2 free = _grid.CenterOf(from);
                int before = LastWork;
                Find(side, free, end, waypoints);
                LastWork += before;
                if (free != end) waypoints.Insert(0, free);
                return result;
            }
            // The cells say that there is a way, so there always is one to fall back on.
            if (!found) Smooth(start, end, Search(side, from, to), waypoints);
            LastWork += TightString.Pull(_grid, start, waypoints);
            return result;
        }

        /// <summary>
        /// The shortest route in steps from cell to cell, both ends included, before smoothing. Of all shortest routes it is
        /// the one whose first step comes first, counted from north, then its second step, and so on.
        /// West counts clockwise, east counter-clockwise.
        /// </summary>
        /// <returns>False, and an empty route, when there is no way or one of the ends cannot be stood on.</returns>
        public bool TryFindCells(MapSide side, int from, int to, List<int> route)
        {
            if (route == null) throw new ArgumentNullException(nameof(route));
            route.Clear();
            LastWork = 0;
            if (!_grid.CanStand(from) || _grid.RegionOf(from) != _grid.RegionOf(to)) return false;
            int count = Search(side, from, to);
            for (int i = 0; i < count; i++) route.Add(_route[i]);
            return true;
        }

        /// <summary>
        /// The directions worth trying after a step in direction d, as bits. Going the slanted way first and the straight way
        /// after it reaches every cell by a shortest route, so most other turns can be left out. After a straight step a
        /// turn to one side is needed only where the cell before could not already take the slanted step to that side.
        /// </summary>
        private static int Onward(int d, bool leftWasOpen, bool rightWasOpen)
        {
            int Bit(int turn) => 1 << ((d + turn + 8) % 8);
            if (d % 2 == 1) return Bit(-1) | Bit(0) | Bit(1);
            return Bit(0) | (leftWasOpen ? 0 : Bit(-1) | Bit(-2)) | (rightWasOpen ? 0 : Bit(1) | Bit(2));
        }

        /// <summary>Fills <see cref="_route"/> and returns its length. The two cells must be in one region.</summary>
        private int Search(MapSide side, int from, int to)
        {
            // A* from the goal back to the start. It finds the cost of every cell that is on any shortest route, not only on
            // one such route. So the order in which it looks does not matter, and the walk below settles ties by the rule.
            // This is the busiest loop of the simulation and must be quick in debug builds too, so it calls little.
            if (_search == int.MaxValue)
            {
                Array.Clear(_nodes, 0, _nodes.Length);
                _search = 0;
            }
            int search = ++_search;
            Array.Fill(_lists, None);

            Node[] nodes = _nodes;
            int[] lists = _lists, stepCells = _stepCells, stepX = NavGrid.StepX, stepY = NavGrid.StepY;
            byte[] allSteps = _grid.Steps;
            int width = _grid.Width, fromX = from % width, fromY = from / width;
            int total = AtLeast(to % width - fromX, to / width - fromY), best = from == to ? 0 : int.MaxValue;
            nodes[to] = new Node { Search = search };
            Wait(to, allSteps[to], total);
            int looked = 0;
            for (; total <= best; total++)
            {
                int cell;
                while ((cell = lists[total % ListCount]) != None)
                {
                    int todo = nodes[cell].Todo, cost = nodes[cell].Cost, steps = allSteps[cell];
                    StopWaiting(cell, total);
                    looked++;
                    nodes[cell].Tried |= todo;
                    int cellX = cell % width - fromX, cellY = cell / width - fromY;
                    for (int d = 0; todo != 0; d++, todo >>= 1)
                    {
                        if ((todo & 1) == 0) continue;
                        int next = cell + stepCells[d], nextCost = cost + ((d & 1) == 0 ? StraightCost : DiagonalCost);
                        int open = (steps >> ((d + 7) & 7) & 1) | (steps >> ((d + 1) & 7) & 1) << 1;
                        int onward = _onward[d, open] & allSteps[next];

                        ref Node node = ref nodes[next];
                        bool waiting = false;
                        if (node.Search == search && node.Cost <= nextCost)
                        {
                            // Reached before. Equally cheap from another side can still add directions to try.
                            if (node.Cost < nextCost) continue;
                            waiting = node.Todo != 0;
                            onward &= ~(node.Tried | node.Todo);
                        }
                        else
                        {
                            if (node.Search == search && node.Todo != 0) StopWaiting(next, node.Cost + AtLeast(next % width - fromX, next / width - fromY));
                            node.Search = search;
                            node.Cost = nextCost;
                            node.Todo = 0;
                            node.Tried = 0;
                            if (next == from) best = nextCost;
                        }
                        if (onward == 0) continue;
                        if (waiting)
                        {
                            node.Todo |= onward;
                            continue;
                        }

                        // This is AtLeast and Wait, written out.
                        int x = cellX + stepX[d], y = cellY + stepY[d];
                        if (x < 0) x = -x;
                        if (y < 0) y = -y;
                        int list = (nextCost + (x > y
                            ? x * StraightCost + y * (DiagonalCost - StraightCost)
                            : y * StraightCost + x * (DiagonalCost - StraightCost))) % ListCount;
                        int first = lists[list];
                        node.Todo = onward;
                        node.Next = first;
                        node.Previous = None;
                        if (first != None) nodes[first].Previous = next;
                        lists[list] = next;
                    }
                }
            }

            LastWork += looked;

            // Walk from the start. The first direction that is still on a shortest route is the one to take.
            int count = 0, turn = MapSides.IsEast(side) ? 7 : 1;
            _route[count++] = from;
            for (int cell = from; cell != to; _route[count++] = cell)
            {
                int d = 0;
                while (!_grid.CanStep(cell, d) || !LeadsOn(cell, d)) d = (d + turn) & 7;
                cell += _stepCells[d];
            }
            return count;
        }

        private bool LeadsOn(int cell, int direction)
        {
            ref Node next = ref _nodes[cell + _stepCells[direction]];
            return next.Search == _search
                && next.Cost + (direction % 2 == 0 ? StraightCost : DiagonalCost) == _nodes[cell].Cost;
        }

        /// <summary>The cost across open ground. A real route is never cheaper.</summary>
        private static int AtLeast(int x, int y)
        {
            if (x < 0) x = -x;
            if (y < 0) y = -y;
            return x > y ? x * StraightCost + y * (DiagonalCost - StraightCost) : y * StraightCost + x * (DiagonalCost - StraightCost);
        }

        private void Wait(int cell, int todo, int total)
        {
            int first = _lists[total % ListCount];
            _nodes[cell].Todo = todo;
            _nodes[cell].Next = first;
            _nodes[cell].Previous = None;
            if (first != None) _nodes[first].Previous = cell;
            _lists[total % ListCount] = cell;
        }

        private void StopWaiting(int cell, int total)
        {
            int next = _nodes[cell].Next, previous = _nodes[cell].Previous;
            if (previous == None) _lists[total % ListCount] = next;
            else _nodes[previous].Next = next;
            if (next != None) _nodes[next].Previous = previous;
            _nodes[cell].Todo = 0;
        }

        /// <summary>Drops every turn that a straight walk can skip with the whole body.</summary>
        private void Smooth(Vec2 start, Vec2 end, int count, List<Vec2> waypoints)
        {
            Vec2 at = start, last = _grid.CenterOf(_route[0]);
            for (int i = 1; i < count; i++)
            {
                if (i < count - 1 && _route[i + 1] - _route[i] == _route[i] - _route[i - 1]) continue; // no turn here
                Vec2 next = _grid.CenterOf(_route[i]);
                if (!_grid.FitsAlong(at, next))
                {
                    waypoints.Add(last);
                    at = last;
                    if (_grid.FitsAlong(at, end)) break;
                }
                last = next;
            }
            // The end can be a little beside the centre of the last cell.
            if (at != last && !_grid.FitsAlong(at, end)) waypoints.Add(last);
            waypoints.Add(end);
        }
    }
}
