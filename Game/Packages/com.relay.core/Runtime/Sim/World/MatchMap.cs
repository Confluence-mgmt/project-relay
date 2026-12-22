using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// A real map in the form a match needs: where each size of body can walk, for every set of fallen gates, and what blocks
    /// sight. Its answers never change. Make one when the server starts and share it between all matches, on any thread.
    /// <para>Making the grids takes seconds, so a map with gates makes each one when it is first asked for. A match asks when a
    /// gate falls, and that would be a hitch. So before a match in which gates can fall, call <see cref="MakeAll"/> once.</para>
    /// </summary>
    public sealed class MatchMap
    {
        public const int MostGates = 8;

        private readonly int[] _bodyRadii;
        private readonly Lazy<NavGrid>[][] _grids; // by WorldState.FallenGates, then for each size of body

        /// <summary>A map of grids that are already made.</summary>
        /// <param name="sight">The walls and brush.</param>
        /// <param name="gridsOfEachBody">
        /// One list for each size of body that walks. In each list the grids go by <see cref="WorldState.FallenGates"/>: all
        /// gates standing first. A list that ends there is a map without gates.
        /// </param>
        public MatchMap(SightMap sight, params IReadOnlyList<NavGrid>[] gridsOfEachBody)
        {
            Sight = sight ?? throw new ArgumentNullException(nameof(sight));
            if (gridsOfEachBody == null) throw new ArgumentNullException(nameof(gridsOfEachBody));
            if (gridsOfEachBody.Length == 0) throw new ArgumentException("At least one size of body must be able to walk.", nameof(gridsOfEachBody));
            foreach (var grids in gridsOfEachBody)
            {
                if (grids.Count == 0 || grids.Count != gridsOfEachBody[0].Count)
                    throw new ArgumentException("Every body needs a grid for each set of fallen gates.", nameof(gridsOfEachBody));
                foreach (var grid in grids)
                    if (grid.BodyRadiusMm != grids[0].BodyRadiusMm) throw new ArgumentException("One list is for one size of body.", nameof(gridsOfEachBody));
            }
            _bodyRadii = Array.ConvertAll(gridsOfEachBody, g => g[0].BodyRadiusMm);
            CheckBodies(nameof(gridsOfEachBody));
            _grids = new Lazy<NavGrid>[gridsOfEachBody[0].Count][];
            for (int fallen = 0; fallen < _grids.Length; fallen++)
            {
                int state = fallen;
                _grids[fallen] = Array.ConvertAll(gridsOfEachBody, g => new Lazy<NavGrid>(g[state]));
            }
        }

        /// <summary>A map with gates, which makes each grid when it is first asked for. The two functions can be called on any thread.</summary>
        /// <param name="sight">The walls and brush.</param>
        /// <param name="gateCount">Every gate is one bit of <see cref="WorldState.FallenGates"/>, from the lowest up.</param>
        /// <param name="allStanding">Makes the grid with every gate standing, for a body of this radius.</param>
        /// <param name="groundAfter">The ground, as <see cref="NavGrid.After"/> takes it, while this set of gates is down.</param>
        /// <param name="bodyRadiiMm">Every size of body that walks.</param>
        public MatchMap(SightMap sight, int gateCount, Func<int, NavGrid> allStanding, Func<int, bool[]> groundAfter, params int[] bodyRadiiMm)
        {
            Sight = sight ?? throw new ArgumentNullException(nameof(sight));
            if (gateCount < 0 || gateCount > MostGates) throw new ArgumentOutOfRangeException(nameof(gateCount));
            if (allStanding == null) throw new ArgumentNullException(nameof(allStanding));
            if (groundAfter == null) throw new ArgumentNullException(nameof(groundAfter));
            if (bodyRadiiMm == null) throw new ArgumentNullException(nameof(bodyRadiiMm));
            if (bodyRadiiMm.Length == 0) throw new ArgumentException("At least one size of body must be able to walk.", nameof(bodyRadiiMm));
            _bodyRadii = (int[])bodyRadiiMm.Clone();
            CheckBodies(nameof(bodyRadiiMm));
            _grids = new Lazy<NavGrid>[1 << gateCount][];
            for (int fallen = 0; fallen < _grids.Length; fallen++)
            {
                int state = fallen, before = WithoutHighest(fallen);
                _grids[fallen] = new Lazy<NavGrid>[_bodyRadii.Length];
                for (int body = 0; body < _bodyRadii.Length; body++)
                {
                    int index = body;
                    // Each set comes from the one with one gate less, because one gate at a time is quick.
                    _grids[fallen][body] = new Lazy<NavGrid>(() =>
                        state == 0 ? allStanding(_bodyRadii[index]) : _grids[before][index].Value.After(groundAfter(state)));
                }
            }

            static int WithoutHighest(int fallen)
            {
                int bit = 1;
                while (bit * 2 <= fallen) bit *= 2;
                return fallen & ~bit;
            }
        }

        private MatchMap(MatchMap map, MatchField field)
        {
            Sight = map.Sight;
            _bodyRadii = map._bodyRadii;
            _grids = map._grids;
            Field = field;
        }

        public SightMap Sight { get; }

        /// <summary>Where roads, gates and camps are. Null when matches here have only heroes.</summary>
        public MatchField? Field { get; }

        /// <summary>The same ground, for matches with minions, structures and camps. The grids are shared, so this costs nothing.</summary>
        public MatchMap With(MatchField field)
        {
            if (field == null) throw new ArgumentNullException(nameof(field));
            if (field.GateFlags >= StateCount) throw new ArgumentException("This map has no ground for some of these gates.", nameof(field));
            return new MatchMap(this, field);
        }

        /// <summary>How many sets of fallen gates there are. 1 on a map without gates.</summary>
        public int StateCount => _grids.Length;

        /// <summary>Where a body of this size can walk while this set of gates is down. Made now if nobody asked before.</summary>
        public NavGrid GridOf(int bodyRadiusMm, int fallenGates) => _grids[fallenGates][BodyOf(bodyRadiusMm)].Value;

        /// <summary>
        /// Makes every grid that is not made yet. After this no match on this map waits for one, also not a match that has already
        /// begun. Any number of matches can go on meanwhile.
        /// </summary>
        public void MakeAll()
        {
            foreach (var bodies in _grids)
                foreach (var grid in bodies) _ = grid.Value;
        }

        /// <summary>
        /// The terrain for each set of fallen gates. A match is in one of them at a time, so they share one working memory for the
        /// route searches. Every match makes its own, before it starts.
        /// </summary>
        internal ITerrain[] NewTerrains()
        {
            var finder = new PathFinder(_grids[0][0].Value);
            foreach (var bodies in _grids)
                foreach (var grid in bodies)
                    if (grid.IsValueCreated) finder.Reserve(grid.Value);
            var terrains = new ITerrain[_grids.Length];
            for (int fallen = 0; fallen < terrains.Length; fallen++) terrains[fallen] = new MapTerrain(this, _grids[fallen], finder);
            return terrains;
        }

        /// <summary>The place of a size of body in every list.</summary>
        internal int BodyOf(int radiusMm)
        {
            for (int body = 0; body < _bodyRadii.Length; body++)
                if (_bodyRadii[body] == radiusMm) return body;
            throw new ArgumentException($"This map has no grid for a body with a radius of {radiusMm} mm.", nameof(radiusMm));
        }

        private void CheckBodies(string parameter)
        {
            for (int body = 0; body < _bodyRadii.Length; body++)
                if (BodyOf(_bodyRadii[body]) != body) throw new ArgumentException("The same size of body twice.", parameter);
        }
    }

    /// <summary>A map with walls, forest and structures, while a certain set of gates is down.</summary>
    internal sealed class MapTerrain : ITerrain
    {
        private readonly MatchMap _map;
        private readonly Lazy<NavGrid>[] _grids; // one for each size of body, all of the same ground
        private readonly PathFinder _finder; // shared with the other terrains of this match

        public MapTerrain(MatchMap map, Lazy<NavGrid>[] grids, PathFinder finder)
        {
            _map = map;
            _grids = grids;
            _finder = finder;
        }

        public bool FitsAlong(Vec2 from, Vec2 to, int bodyRadiusMm) => GridOf(bodyRadiusMm).FitsAlong(from, to);

        public bool FindRoute(MapSide side, Vec2 from, Vec2 to, int bodyRadiusMm, List<Vec2> waypoints)
        {
            _finder.MoveTo(GridOf(bodyRadiusMm));
            return _finder.Find(side, from, to, waypoints) != PathResult.NoRoute;
        }

        public Vec2 StopOf(Vec2 from, Vec2 to, int bodyRadiusMm)
        {
            NavGrid grid = GridOf(bodyRadiusMm);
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
            // The ground is the same for every size of body.
            if (!_grids[0].Value.FirstSolid(from, to, out ImpactTime touched, out _)) return stops;
            if (!stops || touched < time) time = touched;
            return true;
        }

        private NavGrid GridOf(int bodyRadiusMm) => _grids[_map.BodyOf(bodyRadiusMm)].Value;
    }
}
