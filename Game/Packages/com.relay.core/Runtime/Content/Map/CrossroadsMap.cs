using System;
using System.Collections.Generic;
using System.Linq;
using Relay.Sim;

namespace Relay.Content
{
    /// <summary>
    /// The Crossroads map (SPEC sections 06, 32 and 38). Only the west half is written down. The east half is its mirror
    /// across x = 0, so the halves cannot drift apart. Nothing here ever changes. In every list the west comes first and
    /// the east follows in the same order. Lists by team have blue at 0 and red at 1.
    /// </summary>
    public static class CrossroadsMap
    {
        /// <summary>Of the open ground around each core.</summary>
        public const int BaseRadius = 11_000;

        private const int RoadWidth = 8_000, PathWidth = 5_000;

        private static readonly Vec2 Core = new Vec2(-62_000, 0), Fountain = new Vec2(-68_000, 0);
        private static readonly Vec2 UpperGate = new Vec2(-46_000, 26_000), LowerGate = Down(UpperGate);
        private static readonly Vec2 Camp1 = new Vec2(-27_000, 13_000), Camp2 = new Vec2(-39_000, 0), Camp3 = Down(Camp1);
        private static readonly Vec2 UpperBrush = new Vec2(-20_000, 13_250), UpperBend = new Vec2(-15_000, 19_000), UpperWall = new Vec2(-21_000, 6_000);
        private static readonly Vec2 UpperEntrance = new Vec2(-7_000, 6_000), UpperLaneEnd = new Vec2(-9_000, 26_000);

        private static readonly MapPath UpperRoad = RoadThrough(UpperGate), LowerRoad = RoadThrough(LowerGate);

        // Drawing it asks every path about every square, so it is done once.
        private static readonly Lazy<bool[]> GroundWithoutGates = new Lazy<bool[]>(DrawWithoutGates);

        /// <summary>Where each seat starts, by seat number.</summary>
        public static IReadOnlyList<Vec2> Spawns { get; } =
            BothHalves(Mirror, new Vec2(-68_000, 2_000), new Vec2(-68_000, 0), new Vec2(-68_000, -2_000));

        /// <summary>By team. They block walking (ruling R11).</summary>
        public static IReadOnlyList<MapDisc> Cores { get; } = BothHalves(Mirror, new MapDisc(Core, 3_000));

        /// <summary>By team. They can be walked on.</summary>
        public static IReadOnlyList<MapDisc> Fountains { get; } = BothHalves(Mirror, new MapDisc(Fountain, 4_000));

        /// <summary>Blue upper, blue lower, red upper, red lower. A standing gate blocks walking.</summary>
        public static IReadOnlyList<MapGate> Gates { get; } = Array.AsReadOnly(new[]
        {
            new MapGate(Team.Blue, Lane.Upper, FallenGates.BlueUpper, new MapDisc(UpperGate, 2_000)),
            new MapGate(Team.Blue, Lane.Lower, FallenGates.BlueLower, new MapDisc(LowerGate, 2_000)),
            new MapGate(Team.Red, Lane.Upper, FallenGates.RedUpper, new MapDisc(Mirror(UpperGate), 2_000)),
            new MapGate(Team.Red, Lane.Lower, FallenGates.RedLower, new MapDisc(Mirror(LowerGate), 2_000)),
        });

        /// <summary>Camps 1, 2 and 3 of the west, then of the east.</summary>
        public static IReadOnlyList<MapCamp> Camps { get; } = Array.AsReadOnly(new[]
        {
            new MapCamp(Team.Blue, 1, Camp1),
            new MapCamp(Team.Blue, 2, Camp2),
            new MapCamp(Team.Blue, 3, Camp3),
            new MapCamp(Team.Red, 1, Mirror(Camp1)),
            new MapCamp(Team.Red, 2, Mirror(Camp2)),
            new MapCamp(Team.Red, 3, Mirror(Camp3)),
        });

        public static MapDisc Pit { get; } = new MapDisc(default, 9_000);

        /// <summary>Where the paths from the outer camps come in: north-west, south-west, north-east, south-east.</summary>
        public static IReadOnlyList<Vec2> PitEntrances { get; } = BothHalves(Mirror, UpperEntrance, Down(UpperEntrance));

        /// <summary>They block sight, shots and walking.</summary>
        public static IReadOnlyList<MapRect> SightWalls { get; } =
            BothHalves(Mirror, Around(UpperWall, 8_000, 3_000), Around(Down(UpperWall), 8_000, 3_000));

        /// <summary>
        /// Hides whoever is in it. One patch for each half of a lane, where the ways from the outer camp and from the pit meet: 8 m from the nearest place on
        /// the road, so nobody shoots into the lane from inside (docs/design/BRUSH.md).
        /// </summary>
        public static IReadOnlyList<MapRect> Brush { get; } =
            BothHalves(Mirror, Around(UpperBrush, 4_000, 2_500), Around(Down(UpperBrush), 4_000, 2_500));

        /// <summary>The walls and brush, ready to ask who sees whom. Forest does not block sight (ruling R13).</summary>
        public static SightMap Sight { get; } = new SightMap(SightWalls, Brush);

        /// <summary>The narrower ways through the jungle.</summary>
        public static IReadOnlyList<MapPath> JunglePaths { get; } = BothHalves(Mirror,
            new MapPath(PathWidth, Camp1, Camp2, Camp3),
            new MapPath(PathWidth, Core, Camp2, default),
            new MapPath(PathWidth, UpperGate, Camp1, UpperBend, UpperLaneEnd),
            new MapPath(PathWidth, LowerGate, Camp3, Down(UpperBend), Down(UpperLaneEnd)),
            new MapPath(PathWidth, Camp1, UpperEntrance),
            new MapPath(PathWidth, Camp3, Down(UpperEntrance)),
            new MapPath(PathWidth, Fountain, Camp1),
            new MapPath(PathWidth, Fountain, Camp3));

        /// <summary>A whole road, from the blue core past both gates to the red core. Red walks it backwards.</summary>
        public static MapPath Road(Lane lane) => lane switch
        {
            Lane.Upper => UpperRoad,
            Lane.Lower => LowerRoad,
            _ => throw new ArgumentOutOfRangeException(nameof(lane)),
        };

        /// <summary>The south-west corner of the ground mask.</summary>
        public static Vec2 GridOrigin => new Vec2(-Crossroads.HalfWidthMm, -Crossroads.HalfHeightMm);

        public const int GridWidth = 2 * Crossroads.HalfWidthMm / NavGrid.CellMm;
        public const int GridHeight = 2 * Crossroads.HalfHeightMm / NavGrid.CellMm;

        /// <summary>
        /// The map as it looks, in the form <see cref="NavGrid"/> takes: true for open ground. A cell is open when its middle is.
        /// Always a new array.
        /// </summary>
        public static bool[] Ground(FallenGates fallen)
        {
            var ground = (bool[])GroundWithoutGates.Value.Clone();
            foreach (MapGate gate in Gates)
            {
                if ((fallen & gate.Flag) != 0) continue;
                Vec2 corner = gate.Footprint.Center - GridOrigin;
                int radius = gate.Footprint.RadiusMm;
                for (int row = (corner.Y - radius) / NavGrid.CellMm; row <= (corner.Y + radius) / NavGrid.CellMm; row++)
                    for (int column = (corner.X - radius) / NavGrid.CellMm; column <= (corner.X + radius) / NavGrid.CellMm; column++)
                        if (gate.Footprint.Contains(MiddleOf(column, row))) ground[row * GridWidth + column] = false;
            }
            return ground;
        }

        private static Vec2 MiddleOf(int column, int row) =>
            GridOrigin + new Vec2(column * NavGrid.CellMm + NavGrid.CellMm / 2, row * NavGrid.CellMm + NavGrid.CellMm / 2);

        private static bool[] DrawWithoutGates()
        {
            var paths = JunglePaths.Append(UpperRoad).Append(LowerRoad).ToArray();
            var open = Camps.Select(c => new MapDisc(c.Home, MapCamp.ClearingRadiusMm))
                .Concat(Cores.Select(c => new MapDisc(c.Center, BaseRadius))).Append(Pit).ToArray();

            var ground = new bool[GridWidth * GridHeight];
            for (int row = 0; row < GridHeight; row++)
            {
                for (int column = 0; column < GridWidth / 2; column++)
                {
                    Vec2 middle = MiddleOf(column, row);
                    if (!open.Any(d => d.Contains(middle)) && !paths.Any(p => p.Contains(middle))) continue;
                    if (SightWalls.Any(w => w.Contains(middle)) || Cores.Any(d => d.Contains(middle))) continue;
                    ground[row * GridWidth + column] = ground[(row + 1) * GridWidth - 1 - column] = true;
                }
            }
            return ground;
        }

        /// <summary>
        /// Where a body of this size can walk while these gates are down. This always makes a new one and is slow. A match uses the
        /// shared ones in <see cref="MatchMaps.Crossroads"/>.
        /// </summary>
        public static NavGrid Grid(int bodyRadiusMm, FallenGates fallen) =>
            new NavGrid(GridOrigin, GridWidth, GridHeight, Ground(fallen), bodyRadiusMm);

        private static MapPath RoadThrough(Vec2 gate) =>
            new MapPath(RoadWidth, Core, gate, new Vec2(0, gate.Y), Mirror(gate), Mirror(Core));

        private static MapRect Around(Vec2 center, int width, int depth)
        {
            var half = new Vec2(width / 2, depth / 2);
            return new MapRect(center - half, center + half);
        }

        /// <summary>The same place in the lower half of the map.</summary>
        private static Vec2 Down(Vec2 point) => new Vec2(point.X, -point.Y);

        private static Vec2 Mirror(Vec2 point) => new Vec2(-point.X, point.Y);
        private static MapDisc Mirror(MapDisc disc) => new MapDisc(Mirror(disc.Center), disc.RadiusMm);
        private static MapPath Mirror(MapPath path) => new MapPath(path.WidthMm, path.Points.Select(Mirror).ToArray());

        private static MapRect Mirror(MapRect rect) =>
            new MapRect(new Vec2(-rect.NorthEast.X, rect.SouthWest.Y), new Vec2(-rect.SouthWest.X, rect.NorthEast.Y));

        private static IReadOnlyList<T> BothHalves<T>(Func<T, T> mirror, params T[] west) =>
            Array.AsReadOnly(west.Concat(west.Select(mirror)).ToArray());
    }
}
