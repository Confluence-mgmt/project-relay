using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// Finds the shortest walk over the points of a <see cref="TurnMap"/>. Keeps its working memory, never an answer.
    /// <para>Every length is a whole number of thousandths of a millimetre, so routes are compared exactly. Of routes with
    /// the same length, the one whose first leg points closest to north wins, counted clockwise for west and
    /// counter-clockwise for east. Then its second leg, and so on.</para>
    /// </summary>
    internal sealed class TurnWalk
    {
        private const long Far = long.MaxValue / 4;
        private const int None = -1;

        private NavGrid _grid;
        private TurnMap _turns;
        private Node[] _nodes = Array.Empty<Node>(); // room for the most points so far. Only the first _turns.Count are in use
        private int[] _heap = Array.Empty<int>(); // the waiting points, the one with the smallest total on top
        private int _waiting, _search;

        private struct Node
        {
            public int Search;     // the other fields are left over from an older search unless this is the current one
            public int Place;      // in the heap, or None
            public long Cost;      // of the best walk found from here to the end
            public long Straight;  // to the end in a straight line. Far when something is in the way
            public bool Looked;    // whether something is in the way of that line has been checked
            public long AtLeast;   // from the start, in a straight line
            public long Total;     // what it is sorted by
            public long FromStart; // the first leg from the start to here. Far when it is not one
        }

        public TurnWalk(NavGrid grid)
        {
            _grid = grid;
            _turns = grid.Turns;
            Reserve(grid);
        }

        /// <summary>From now on it searches this grid.</summary>
        public void MoveTo(NavGrid grid)
        {
            Reserve(grid);
            _grid = grid;
            _turns = grid.Turns;
        }

        /// <summary>Makes room for a grid that it may have to search later.</summary>
        public void Reserve(NavGrid grid)
        {
            if (_nodes.Length >= grid.Turns.Count) return;
            _nodes = new Node[grid.Turns.Count];
            _heap = new int[grid.Turns.Count];
        }

        /// <summary>Points and links gone through and lines looked along in the last search.</summary>
        public int Work { get; private set; }

        /// <summary>Adds the turns and the end to the waypoints. False, and nothing added, when no walk was found.</summary>
        public bool TryFind(MapSide side, Vec2 start, Vec2 end, List<Vec2> waypoints)
        {
            // A* from the end back to the start. Looking along a line costs the most, so lines to the start and the end are
            // only looked along when their turn comes.
            if (_search == int.MaxValue)
            {
                Array.Clear(_nodes, 0, _nodes.Length);
                _search = 0;
            }
            _search++;
            _waiting = 0;
            int count = _turns.Count, work = count;
            for (int i = 0; i < count; i++)
            {
                if (!_turns.Brushes(i, end)) continue;
                ref Node node = ref Open(i, start);
                node.Straight = TurnMap.LengthUp(_turns.Point(i), end);
                Wait(i, node.Straight + node.AtLeast);
            }

            // Debug builds must be quick too, so this loop calls little.
            Node[] nodes = _nodes;
            int[] firstLink = _turns.FirstLink, links = _turns.Links;
            long[] linkLengths = _turns.LinkLengths;
            int search = _search;
            long best = Far;
            while (_waiting > 0 && _nodes[_heap[0]].Total <= best)
            {
                int at = _heap[0];
                ref Node node = ref _nodes[at];
                if (!node.Looked && node.Straight <= node.Cost)
                {
                    node.Looked = true;
                    work++;
                    if (_grid.FitsAlong(_turns.Point(at), end)) node.Cost = node.Straight;
                    else
                    {
                        node.Straight = Far;
                        if (node.Cost < Far) Wait(at, node.Cost + node.AtLeast);
                        else TakeTop();
                        continue;
                    }
                }
                TakeTop();
                long cost = node.Cost;
                if (_turns.Brushes(at, start))
                {
                    long first = TurnMap.LengthUp(start, _turns.Point(at));
                    if (cost + first <= best) work++;
                    if (cost + first <= best && _grid.FitsAlong(start, _turns.Point(at)))
                    {
                        node.FromStart = first;
                        best = cost + first;
                    }
                }
                work += firstLink[at + 1] - firstLink[at];
                for (int link = firstLink[at], last = firstLink[at + 1]; link < last; link++)
                {
                    int next = links[link];
                    long nextCost = cost + linkLengths[link];
                    ref Node other = ref nodes[next];
                    if (other.Search != search) Open(next, start);
                    if (nextCost >= other.Cost) continue;
                    other.Cost = nextCost;
                    if (other.Place == None || nextCost + other.AtLeast < other.Total) Wait(next, nextCost + other.AtLeast);
                }
            }
            Work = work;
            if (best == Far) return false;

            // Every point on any shortest walk has its cost now, so walk from the start and settle ties by the rule.
            int turn = MapSides.IsEast(side) ? -1 : 1, point = None;
            for (int i = 0; i < count; i++)
            {
                if (_nodes[i].Search == _search && _nodes[i].FromStart < Far && _nodes[i].Cost + _nodes[i].FromStart == best
                    && (point == None || IsEarlier(start, i, point, turn))) point = i;
            }
            if (_turns.Point(point) != start) waypoints.Add(_turns.Point(point));
            while (true)
            {
                ref Node node = ref _nodes[point];
                if (node.Looked && node.Straight == node.Cost) break; // of equal walks, straight to the end goes first
                int next = None;
                for (int link = firstLink[point], last = firstLink[point + 1]; link < last; link++)
                {
                    int i = links[link];
                    if (_nodes[i].Search == _search && _nodes[i].Cost + linkLengths[link] == node.Cost
                        && (next == None || IsEarlier(_turns.Point(point), i, next, turn))) next = i;
                }
                point = next;
                waypoints.Add(_turns.Point(point));
            }
            if (_turns.Point(point) != end) waypoints.Add(end);
            return true;
        }

        /// <summary>By direction from here, then the nearer one. No two points are in the same place, see TurnMap.</summary>
        private bool IsEarlier(Vec2 from, int a, int b, int turn)
        {
            Vec2 toA = _turns.Point(a) - from, toB = _turns.Point(b) - from;
            int order = NavGrid.CompareTurn((long)toA.X * turn, toA.Y, (long)toB.X * turn, toB.Y);
            if (order == 0) order = toA.LengthSquared.CompareTo(toB.LengthSquared);
            return order < 0;
        }

        private ref Node Open(int i, Vec2 start)
        {
            ref Node node = ref _nodes[i];
            node.Search = _search;
            node.Place = None;
            node.Cost = node.Straight = node.FromStart = Far;
            node.Looked = false;
            node.AtLeast = TurnMap.LengthDown(_turns.Point(i), start);
            return ref node;
        }

        /// <summary>Puts a point in the heap, or moves it to where its new total belongs.</summary>
        private void Wait(int i, long total)
        {
            int place = _nodes[i].Place;
            _nodes[i].Total = total;
            if (place == None) place = _waiting++;
            while (place > 0 && _nodes[_heap[(place - 1) / 2]].Total > total)
            {
                Put(_heap[(place - 1) / 2], place);
                place = (place - 1) / 2;
            }
            Sink(i, place);
        }

        private void TakeTop()
        {
            _nodes[_heap[0]].Place = None;
            if (--_waiting > 0) Sink(_heap[_waiting], 0);
        }

        private void Sink(int i, int place)
        {
            long total = _nodes[i].Total;
            for (int child = 2 * place + 1; child < _waiting; child = 2 * place + 1)
            {
                if (child + 1 < _waiting && _nodes[_heap[child + 1]].Total < _nodes[_heap[child]].Total) child++;
                if (_nodes[_heap[child]].Total >= total) break;
                Put(_heap[child], place);
                place = child;
            }
            Put(i, place);
        }

        private void Put(int i, int place)
        {
            _heap[place] = i;
            _nodes[i].Place = place;
        }
    }
}
