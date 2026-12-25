using System;
using System.Collections.Generic;

namespace Relay.Sim
{
    /// <summary>
    /// The ground of a map while ramparts stand on it. They stop everybody. The way around one is worked out anew on every tick from where someone stands, so
    /// no route is searched when one rises or falls, and nobody has to remember anything. A team that does not see one walks as if it were not there.
    /// </summary>
    internal sealed class RampartTerrain : ITerrain
    {
        /// <summary>The way around keeps this much more distance than it must.</summary>
        private const int SpareMm = 20;

        private const int Corners = 8;

        /// <summary>How far apart the places on his own line are, and how far they reach.</summary>
        private const int LineStepMm = 500, LineMm = 12_000;

        private readonly Rampart[] _up;
        private readonly bool[] _blueSees, _redSees;

        private RampartTerrain(ITerrain ground, Rampart[] up, bool[] blueSees, bool[] redSees)
        {
            Ground = ground;
            _up = up;
            _blueSees = blueSees;
            _redSees = redSees;
        }

        /// <summary>Without the ramparts. Routes are for this one.</summary>
        public ITerrain Ground { get; }

        /// <summary>This ground with every rampart that is up on it. The same ground when there is none.</summary>
        /// <param name="tick">1 more than now for those that rise on this tick too.</param>
        public static ITerrain On(ITerrain terrain, WorldState world, SightMap sight, int tick)
        {
            ITerrain ground = terrain is RampartTerrain old ? old.Ground : terrain;
            return world.Ramparts.Length == 0 ? ground : WithRamparts(ground, world, sight, tick);
        }

        // Alone, because what a lambda uses is made anew where a method begins, whether it gets to the lambda or not.
        private static ITerrain WithRamparts(ITerrain ground, WorldState world, SightMap sight, int tick)
        {
            var up = Array.FindAll(world.Ramparts, r => r.IsUp(tick));
            return up.Length == 0 ? ground : new RampartTerrain(ground, up,
                Array.ConvertAll(up, r => TeamSight.Sees(world, sight, Team.Blue, r)), Array.ConvertAll(up, r => TeamSight.Sees(world, sight, Team.Red, r)));
        }

        public bool FitsAlong(Vec2 from, Vec2 to, int bodyRadiusMm)
        {
            foreach (var rampart in _up)
                if (rampart.Overlaps(from, to, bodyRadiusMm)) return false;
            return Ground.FitsAlong(from, to, bodyRadiusMm);
        }

        public Vec2 StopOf(Vec2 from, Vec2 to, int bodyRadiusMm) => Steps.StopOf(this, from, to, bodyRadiusMm);

        public Vec2 SlideTo(Vec2 from, Vec2 to, int bodyRadiusMm)
        {
            Vec2 end = Crossroads.OntoMap(to);
            return Steps.SlideTo(this, from, end, bodyRadiusMm, _up);
        }

        public bool FindRoute(MapSide side, Vec2 from, Vec2 to, int bodyRadiusMm, List<Vec2> waypoints) => Ground.FindRoute(side, from, to, bodyRadiusMm, waypoints);

        public bool StopsShot(Vec2 from, Vec2 to, out ImpactTime time)
        {
            bool stops = Ground.StopsShot(from, to, out time);
            foreach (var rampart in _up)
            {
                if (!rampart.Touches(from, to, out ImpactTime touched)) continue;
                if (!stops || touched < time) time = touched;
                stops = true;
            }
            return stops;
        }

        /// <summary>True when a rampart that this team sees stands on this place.</summary>
        public bool IsSeenAt(Team team, Vec2 place) => SeenBy(team).Exists(r => r.Touches(place, place, out _));

        private readonly List<Rampart>?[] _seenBy = new List<Rampart>?[2]; // by team, once somebody has asked. Nobody may change them

        private List<Rampart> SeenBy(Team team)
        {
            if (_seenBy[(int)team] is List<Rampart> known) return known;
            var sees = team == Team.Blue ? _blueSees : _redSees;
            var seen = _seenBy[(int)team] = new List<Rampart>(_up.Length);
            for (int i = 0; i < _up.Length; i++)
                if (sees[i]) seen.Add(_up[i]);
            return seen;
        }

        /// <summary>
        /// The shortest way around the ramparts that bar the straight way to the next turn, as far as his team sees them. Null when none does. Empty when there is
        /// no way around, or none from here. Only the stretches that are barred one after another from here on count: what stands behind a free one comes later.
        /// </summary>
        /// <param name="way">The turns ahead. The last one is where he wants to go.</param>
        /// <param name="resume">After these he goes on to this turn.</param>
        /// <param name="allows">Where he may walk besides. Null: everywhere.</param>
        public List<Vec2>? WayAround(Team team, Vec2 from, IReadOnlyList<Vec2> way, int bodyRadiusMm, out int resume, Func<Vec2, bool>? allows = null)
        {
            resume = 0;
            var known = SeenBy(team);
            if (!IsBarred(known, from, way[0], bodyRadiusMm)) return null;
            if (known.Count > 1) known = SortedFrom(known, from);
            while (resume + 1 < way.Count && IsBarred(known, way[resume], way[resume + 1], bodyRadiusMm)) resume++;
            // Where the last of them leaves no way past it, he still goes past those before it.
            for (; resume > 0; resume--)
                if (WayTo(known, from, way, resume, bodyRadiusMm, allows) is List<Vec2> found) return found;
            return WayTo(known, from, way, 0, bodyRadiusMm, allows) ?? new List<Vec2>();
        }

        private static List<Rampart> SortedFrom(List<Rampart> known, Vec2 from)
        {
            var sorted = new List<Rampart>(known);
            sorted.Sort((a, b) => IsBefore(a, b, from) ? -1 : IsBefore(b, a, from) ? 1 : 0);
            return sorted;
        }

        /// <summary>Null when there is none. The turn can be far away and out of sight from every corner. Only then he comes back to his own line behind the ramparts.</summary>
        private List<Vec2>? WayTo(List<Rampart> known, Vec2 from, IReadOnlyList<Vec2> way, int turn, int bodyRadiusMm, Func<Vec2, bool>? allows) =>
            WayTo(known, from, way, turn, bodyRadiusMm, allows, false) ?? WayTo(known, from, way, turn, bodyRadiusMm, allows, true);

        private List<Vec2>? WayTo(List<Rampart> known, Vec2 from, IReadOnlyList<Vec2> way, int turn, int bodyRadiusMm, Func<Vec2, bool>? allows, bool isAlongHisLine)
        {
            Vec2 to = way[turn];
            // Someone who wants to go to where one stands goes to the side that he is on.
            bool isUnder = IsBarred(known, to, to, bodyRadiusMm);
            if (isUnder && !TryAside(to, from, bodyRadiusMm, out to)) return null;

            // From here to the corners of the ramparts, from one corner to the next, and from there to the goal. A line is only looked at when it could be part of
            // the shortest way: that is a handful for one rampart.
            var places = new List<Vec2> { from };
            foreach (var rampart in known) AddCorners(places, rampart, bodyRadiusMm + SpareMm);
            int corners = places.Count;
            Vec2 start = turn == 0 ? from : way[turn - 1];
            if (isAlongHisLine && Direction.TryFrom(to - start, out Direction ahead))
                for (int far = LineStepMm; far <= LineMm && far < (to - start).Length; far += LineStepMm) places.Add(start + ahead.Offset(far));
            int goal = places.Count;
            places.Add(to);
            var lengths = new long[places.Count]; // of the shortest way there so far
            var before = new int[places.Count];
            var isDone = new bool[places.Count];
            for (int i = 1; i < lengths.Length; i++) lengths[i] = long.MaxValue;
            while (!isDone[goal])
            {
                int at = -1;
                for (int i = 0; i < lengths.Length; i++) // the first of equal ones
                    if (!isDone[i] && lengths[i] < long.MaxValue && (at < 0 || lengths[i] < lengths[at])) at = i;
                if (at < 0) return null;
                isDone[at] = true;
                for (int next = 1; next < places.Count; next++)
                {
                    if (isDone[next] || at > 0 && at < corners && next < corners && IsOppositeCorner(at, next)) continue;
                    long length = lengths[at] + (places[next] - places[at]).Length;
                    if (length >= lengths[next] || next < goal && allows?.Invoke(places[next]) == false || IsBarred(known, places[at], places[next], bodyRadiusMm)
                        || !Ground.FitsAlong(places[at], places[next], bodyRadiusMm)) continue;
                    lengths[next] = length;
                    before[next] = at;
                }
            }
            var around = new List<Vec2>();
            for (int at = before[goal]; at > 0; at = before[at]) around.Insert(0, places[at]);
            if (isUnder) around.Add(to);
            return around;
        }

        private static bool IsBarred(List<Rampart> known, Vec2 from, Vec2 to, int bodyRadiusMm)
        {
            foreach (var rampart in known)
                if (rampart.Overlaps(from, to, bodyRadiusMm)) return true;
            return false;
        }

        /// <summary>Of the same rampart, and not next to each other: the way between them leads past a third one or through it.</summary>
        private static bool IsOppositeCorner(int a, int b)
        {
            if ((a - 1) / Corners != (b - 1) / Corners) return false;
            int apart = Math.Abs(Around[(a - 1) % Corners] - Around[(b - 1) % Corners]);
            return apart != 1 && apart != Corners - 1;
        }

        /// <summary>
        /// The nearest place where a body has room next to the ramparts that it stands in: on a side of one or past an end. Of two that are equally near the one
        /// away from its owner, so that it comes between the two, then the northern one, then the one nearer to the middle of the map. Where all of them are taken, the nearest other place around.
        /// False when there is none within a few metres. With room where it is, the place itself.
        /// </summary>
        /// <param name="near">What it should be near to. The place itself, or whoever wants to go there.</param>
        /// <param name="isTaken">Someone stands there already. Null: nobody does.</param>
        public bool TryAside(Vec2 place, Vec2 near, int bodyRadiusMm, out Vec2 aside, Func<Vec2, bool>? isTaken = null)
        {
            const int off = 2, stepMm = 250, mostMm = 6_000;
            aside = place;
            bool isInside = false, isFound = false, isAway = false;
            foreach (var rampart in _up)
            {
                if (!rampart.Overlaps(place, place, bodyRadiusMm)) continue;
                isInside = true;
                Vec2 seen = rampart.Seen(place);
                int across = rampart.WidthMm / 2 + bodyRadiusMm + off, along = rampart.LengthMm / 2 + bodyRadiusMm + off;
                Try(rampart.At(seen.X, across), true, ref aside);
                Try(rampart.At(seen.X, -across), false, ref aside);
                Try(rampart.At(along, seen.Y), false, ref aside);
                Try(rampart.At(-along, seen.Y), false, ref aside);
            }
            for (int far = stepMm; isInside && !isFound && far <= mostMm; far += stepMm)
                for (int x = -2; x <= 2; x++)
                    for (int y = -2; y <= 2; y++)
                        if (Math.Max(Math.Abs(x), Math.Abs(y)) == 2) Try(place + new Vec2(x * far / 2, y * far / 2), false, ref aside);
            return isFound || !isInside;

            void Try(Vec2 there, bool isFarSide, ref Vec2 best)
            {
                long distance = (there - near).LengthSquared, least = (best - near).LengthSquared;
                bool isBetter = !isFound || (distance != least ? distance < least : isFarSide != isAway ? isFarSide
                    : there.Y != best.Y ? there.Y > best.Y : Math.Abs(there.X) < Math.Abs(best.X));
                if (!isBetter || isTaken?.Invoke(there) == true || !FitsAlong(there, there, bodyRadiusMm)) return;
                (best, isAway, isFound) = (there, isFarSide, true);
            }
        }

        public bool IsInside(Vec2 place, int bodyRadiusMm) => Array.Exists(_up, r => r.Overlaps(place, place, bodyRadiusMm));

        /// <summary>The nearer one, then the northern one, then the one nearer to the middle of the map: so it does not matter who raised his first.</summary>
        private static bool IsBefore(in Rampart a, in Rampart b, Vec2 from)
        {
            long far = (a.Place - from).LengthSquared, other = (b.Place - from).LengthSquared;
            if (far != other) return far < other;
            return a.Place.Y != b.Place.Y ? a.Place.Y > b.Place.Y : Math.Abs(a.Place.X) < Math.Abs(b.Place.X);
        }

        /// <summary>The place of each corner in the order all around. Those at the first end of the wall come first: around both ends equally far, that one counts.</summary>
        private static readonly int[] Around = { 0, 1, 6, 7, 2, 3, 4, 5 };

        /// <summary>Two for each corner of the wall, so that the line between two neighbours just clears it.</summary>
        private static void AddCorners(List<Vec2> places, in Rampart rampart, int distanceMm)
        {
            // The tangent of 22.5 degrees, rounded up.
            int length = rampart.LengthMm / 2, width = rampart.WidthMm / 2, near = distanceMm * 415 / 1_000 + 1;
            foreach (int corner in Around)
            {
                // From the first end in the middle of the far side, all around.
                bool isAtEnd = corner is 0 or 3 or 4 or 7;
                int x = corner is 0 or 1 or 6 or 7 ? 1 : -1, y = corner < 4 ? 1 : -1;
                places.Add(rampart.At(x * (length + (isAtEnd ? distanceMm : near)), y * (width + (isAtEnd ? near : distanceMm))));
            }
        }
    }
}
