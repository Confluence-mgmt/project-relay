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
        /// <summary>Whoever is this near to one knows of it, whatever his team sees.</summary>
        private const int FeelsMm = 3_000;

        /// <summary>The way around keeps this much more distance than it must.</summary>
        private const int SpareMm = 20;

        private const int Corners = 8;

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
            if (world.Ramparts.Length == 0) return ground;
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
            if (!StopsAtRampart(from, to, out ImpactTime touched)) return stops;
            if (!stops || touched < time) time = touched;
            return true;
        }

        /// <summary>The same for the ramparts alone.</summary>
        public bool StopsAtRampart(Vec2 from, Vec2 to, out ImpactTime time)
        {
            bool stops = false;
            time = default;
            foreach (var rampart in _up)
            {
                if (!rampart.Touches(from, to, out ImpactTime touched)) continue;
                if (!stops || touched < time) time = touched;
                stops = true;
            }
            return stops;
        }

        /// <summary>
        /// The way around the first rampart that bars the straight way to the next turn and that he knows of. The shorter end counts, or the only one with
        /// room. Null when nothing is in the way. Empty when there is no way around, or none from here.
        /// </summary>
        /// <param name="way">The turns ahead. The last one is where he wants to go.</param>
        /// <param name="resume">After these he goes on to this turn.</param>
        /// <param name="allows">Where he may walk besides. Null: everywhere.</param>
        public List<Vec2>? WayAround(Team team, Vec2 from, IReadOnlyList<Vec2> way, int bodyRadiusMm, out int resume, Func<Vec2, bool>? allows = null)
        {
            resume = 0;
            int first = -1;
            for (int i = 0; i < _up.Length; i++)
                if (_up[i].Overlaps(from, way[0], bodyRadiusMm) && Knows(i, team, from) && (first < 0 || IsBefore(_up[i], _up[first], from))) first = i;
            if (first < 0) return null;

            Rampart rampart = _up[first];
            for (int i = 1; i < way.Count; i++)
                if (rampart.Overlaps(way[i - 1], way[i], bodyRadiusMm)) resume = i;
            var around = new List<Vec2>();
            Vec2 to = way[resume];
            // Someone who wants to go to where it stands goes to the side that he is on.
            bool isUnder = rampart.Overlaps(to, to, bodyRadiusMm);
            if (isUnder && !TryAside(to, from, bodyRadiusMm, out to)) return around;

            var corners = CornersOf(rampart, bodyRadiusMm + SpareMm);
            var isOpen = Array.ConvertAll(corners, c => allows == null || allows(c));
            var fromHere = Array.ConvertAll(corners, c => IsClear(team, from, from, c, bodyRadiusMm));
            var toThere = Array.ConvertAll(corners, c => IsClear(team, from, c, to, bodyRadiusMm));
            long shortest = long.MaxValue;
            int start = 0, count = 0, turn = 0;
            if (isUnder && IsClear(team, from, from, to, bodyRadiusMm)) shortest = 0;
            for (int s = 0; s < Corners && shortest > 0; s++)
            {
                if (!fromHere[s] || !isOpen[s]) continue;
                for (int direction = -1; direction <= 1; direction += 2)
                {
                    long length = (corners[s] - from).Length;
                    for (int n = 1, at = s; n <= Corners; n++)
                    {
                        long whole = length + (to - corners[at]).Length;
                        // Around both ends equally far: the first end, whichever side he comes from.
                        if (toThere[at] && (whole < shortest || whole == shortest && IsAtFirstEnd(s) && !IsAtFirstEnd(start))) (shortest, start, count, turn) = (whole, s, n, direction);
                        int next = (at + direction + Corners) % Corners;
                        if (!isOpen[next] || !IsClear(team, from, corners[at], corners[next], bodyRadiusMm)) break;
                        length += (corners[next] - corners[at]).Length;
                        at = next;
                    }
                }
            }
            for (int n = 0, at = start; n < count; n++, at = (at + turn + Corners) % Corners) around.Add(corners[at]);
            if (isUnder && shortest < long.MaxValue) around.Add(to);
            return around;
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

        private bool Knows(int index, Team team, Vec2 from) =>
            (team == Team.Blue ? _blueSees : _redSees)[index] || _up[index].Overlaps(from, from, FeelsMm);

        private bool IsClear(Team team, Vec2 walker, Vec2 from, Vec2 to, int bodyRadiusMm)
        {
            for (int i = 0; i < _up.Length; i++)
                if (_up[i].Overlaps(from, to, bodyRadiusMm) && Knows(i, team, walker)) return false;
            return Ground.FitsAlong(from, to, bodyRadiusMm);
        }

        /// <summary>Of several in his way the one whose middle is nearest. Two that cross are passed one after the other.</summary>
        private static bool IsBefore(in Rampart a, in Rampart b, Vec2 from)
        {
            long far = (a.Place - from).LengthSquared, other = (b.Place - from).LengthSquared;
            if (far != other) return far < other;
            return a.Place.Y != b.Place.Y ? a.Place.Y > b.Place.Y : Math.Abs(a.Place.X) < Math.Abs(b.Place.X);
        }

        private static bool IsAtFirstEnd(int corner) => corner < 2 || corner >= 6;

        /// <summary>Two for each corner of the wall, in order all around, so that the line between two neighbours just clears it.</summary>
        private static Vec2[] CornersOf(in Rampart rampart, int distanceMm)
        {
            // The tangent of 22.5 degrees, rounded up.
            int length = rampart.LengthMm / 2, width = rampart.WidthMm / 2, near = distanceMm * 415 / 1_000 + 1;
            var corners = new Vec2[Corners];
            for (int i = 0; i < 4; i++)
            {
                int x = i == 0 || i == 3 ? 1 : -1, y = i < 2 ? 1 : -1;
                Vec2 end = rampart.At(x * (length + distanceMm), y * (width + near)), side = rampart.At(x * (length + near), y * (width + distanceMm));
                (corners[2 * i], corners[2 * i + 1]) = i % 2 == 0 ? (end, side) : (side, end);
            }
            return corners;
        }
    }
}
