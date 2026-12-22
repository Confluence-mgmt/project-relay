using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// A real map in the form a match needs: where each size of body can walk, for every set of fallen gates, and what blocks
    /// sight. It never changes. Making the grids takes seconds, so make one when the server starts and share it between all matches.
    /// </summary>
    public sealed class MatchMap
    {
        private readonly NavGrid[][] _grids; // for each size of body, by WorldState.FallenGates

        /// <param name="sight">The walls and brush.</param>
        /// <param name="gridsOfEachBody">
        /// One list for each size of body that walks, heroes now and minions later. In each list the grids go by
        /// <see cref="WorldState.FallenGates"/>: all gates standing first. A list that ends there is a map without gates.
        /// </param>
        public MatchMap(SightMap sight, params IReadOnlyList<NavGrid>[] gridsOfEachBody)
        {
            Sight = sight ?? throw new ArgumentNullException(nameof(sight));
            if (gridsOfEachBody == null) throw new ArgumentNullException(nameof(gridsOfEachBody));
            if (gridsOfEachBody.Length == 0) throw new ArgumentException("At least one size of body must be able to walk.", nameof(gridsOfEachBody));
            _grids = new NavGrid[gridsOfEachBody.Length][];
            for (int body = 0; body < _grids.Length; body++)
            {
                _grids[body] = new List<NavGrid>(gridsOfEachBody[body]).ToArray();
                if (_grids[body].Length == 0 || _grids[body].Length != _grids[0].Length)
                    throw new ArgumentException("Every body needs a grid for each set of fallen gates.", nameof(gridsOfEachBody));
                foreach (var grid in _grids[body])
                    if (grid.BodyRadiusMm != _grids[body][0].BodyRadiusMm) throw new ArgumentException("One list is for one size of body.", nameof(gridsOfEachBody));
                for (int other = 0; other < body; other++)
                    if (_grids[other][0].BodyRadiusMm == _grids[body][0].BodyRadiusMm) throw new ArgumentException("Two lists for the same size of body.", nameof(gridsOfEachBody));
            }
        }

        public SightMap Sight { get; }

        /// <summary>
        /// The terrain for each set of fallen gates. They hold the working memory of the route searches, so every match makes its
        /// own, before it starts.
        /// </summary>
        internal ITerrain[] NewTerrains()
        {
            var terrains = new ITerrain[_grids[0].Length];
            for (int fallen = 0; fallen < terrains.Length; fallen++) terrains[fallen] = new MapTerrain(Array.ConvertAll(_grids, g => g[fallen]));
            return terrains;
        }
    }

    /// <summary>A map with walls, forest and structures, while a certain set of gates is down.</summary>
    internal sealed class MapTerrain : ITerrain
    {
        private readonly NavGrid[] _grids; // one for each size of body, all of the same ground
        private readonly PathFinder[] _finders;

        public MapTerrain(NavGrid[] grids)
        {
            _grids = grids;
            _finders = Array.ConvertAll(grids, g => new PathFinder(g));
        }

        public bool FitsAlong(Vec2 from, Vec2 to, int bodyRadiusMm) => _grids[BodyOf(bodyRadiusMm)].FitsAlong(from, to);

        public bool FindRoute(MapSide side, Vec2 from, Vec2 to, int bodyRadiusMm, List<Vec2> waypoints) =>
            _finders[BodyOf(bodyRadiusMm)].Find(side, from, to, waypoints) != PathResult.NoRoute;

        public Vec2 StopOf(Vec2 from, Vec2 to, int bodyRadiusMm)
        {
            NavGrid grid = _grids[BodyOf(bodyRadiusMm)];
            if (grid.FitsAlong(from, to)) return to;
            // Halving, down to a millimetre. It always ends on a place that the body can get to in a clear line, or where it started.
            Vec2 way = to - from;
            int low = 0, high = Math.Max(Math.Abs(way.X), Math.Abs(way.Y));
            int parts = high;
            while (high - low > 1)
            {
                int middle = low + (high - low) / 2;
                if (grid.FitsAlong(from, At(middle))) low = middle;
                else high = middle;
            }
            return At(low);

            Vec2 At(int part) => from + new Vec2((int)IntMath.DivRound((long)way.X * part, parts), (int)IntMath.DivRound((long)way.Y * part, parts));
        }

        public Vec2 SlideTo(Vec2 from, Vec2 to, int bodyRadiusMm)
        {
            Vec2 stop = StopOf(from, to, bodyRadiusMm);
            if (stop == to) return to;
            // Off to the side in each of a few directions, as far as that goes the wanted way. Walls run along x and y, but
            // around their corners a round body can need any angle.
            Vec2 rest = to - stop, best = stop;
            for (int x = -2; x <= 2; x++)
            {
                for (int y = -2; y <= 2; y++)
                {
                    var side = new Vec2(x, y);
                    long along = Vec2.Dot(rest, side);
                    if (Math.Max(Math.Abs(x), Math.Abs(y)) != 2 || along <= 0) continue;
                    var end = stop + new Vec2((int)IntMath.DivRound(x * along, side.LengthSquared), (int)IntMath.DivRound(y * along, side.LengthSquared));
                    if (!IsBetter(end, best, to)) continue; // then no place before it is better either
                    Vec2 place = StopOf(stop, end, bodyRadiusMm);
                    if (IsBetter(place, best, to)) best = place;
                }
            }
            return best;
        }

        /// <summary>
        /// Nearer to the wanted place. Of two that are equally near the northern one, then the one nearer to the middle of the map,
        /// so the answer on the other side of the map is the mirrored one.
        /// </summary>
        private static bool IsBetter(Vec2 place, Vec2 best, Vec2 wanted)
        {
            long distance = (wanted - place).LengthSquared, bestDistance = (wanted - best).LengthSquared;
            if (distance != bestDistance) return distance < bestDistance;
            return place.Y != best.Y ? place.Y > best.Y : Math.Abs(place.X) < Math.Abs(best.X);
        }

        public bool StopsShot(Vec2 from, Vec2 to, out ImpactTime time)
        {
            bool stops = OpenTerrain.Instance.StopsShot(from, to, out time);
            NavGrid ground = _grids[0];
            int west = Column(Math.Min(from.X, to.X) - 1), east = Column(Math.Max(from.X, to.X));
            int south = Row(Math.Min(from.Y, to.Y) - 1), north = Row(Math.Max(from.Y, to.Y));
            for (int row = south; row <= north; row++)
            {
                for (int column = west; column <= east; column++)
                {
                    int cell = row * ground.Width + column;
                    if (ground.IsGround(cell) || !Touches(ground.CenterOf(cell), from, to, out ImpactTime touched)) continue;
                    if (!stops || touched < time) time = touched;
                    stops = true;
                }
            }
            return stops;

            int Column(int x) => Math.Clamp((x - ground.Origin.X) / NavGrid.CellMm, 0, ground.Width - 1);
            int Row(int y) => Math.Clamp((y - ground.Origin.Y) / NavGrid.CellMm, 0, ground.Height - 1);
        }

        /// <summary>
        /// When a point on its way first touches a square, edge and corners included, so nothing slips between two squares.
        /// Rounded down, to the last step that is not after it.
        /// </summary>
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
                long first = -NavGrid.CellMm / 2 - start, last = NavGrid.CellMm / 2 - start;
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

        private int BodyOf(int radiusMm)
        {
            for (int body = 0; body < _grids.Length; body++)
                if (_grids[body].BodyRadiusMm == radiusMm) return body;
            throw new ArgumentException($"This map has no grid for a body with a radius of {radiusMm} mm.", nameof(radiusMm));
        }
    }
}
