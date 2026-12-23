using System;
using System.Collections.Generic;
using Relay.Content;
using Relay.Sim;

namespace Relay.Game
{
    /// <summary>
    /// What of the map is drawn where. Everything comes from <see cref="CrossroadsMap"/>, the same data the server walks and
    /// shoots on, so the picture cannot say something else than the rules.
    /// </summary>
    public sealed class MapShapes
    {
        private readonly bool[] ground; // with all gates standing
        private readonly List<MapDisc> fallen = new List<MapDisc>();

        public MapShapes()
        {
            ground = CrossroadsMap.Ground(FallenGates.None);
            foreach (Team team in new[] { Team.Blue, Team.Red })
            {
                structures.Add(Cores[(int)team]);
                foreach (var gate in Gates) if (gate.Team == team) structures.Add(gate.Footprint);
            }
            var forest = new List<MapRect>();
            var open = new Dictionary<(int From, int To), int>(); // runs of the row below that still grow, and where they began
            for (int row = 0; row <= CrossroadsMap.GridHeight; row++)
            {
                var next = new Dictionary<(int From, int To), int>();
                if (row < CrossroadsMap.GridHeight)
                    foreach (var run in ForestRuns(row)) next.Add(run, open.TryGetValue(run, out int began) ? began : row);
                foreach (var run in open)
                    if (!next.ContainsKey(run.Key)) forest.Add(new MapRect(Corner(run.Key.From, run.Value), Corner(run.Key.To, row)));
                open = next;
            }
            Forest = forest;
        }

        /// <summary>Solid trees: everything that is not ground and not one of the things below. They do not overlap.</summary>
        public IReadOnlyList<MapRect> Forest { get; }

        public IReadOnlyList<MapRect> Walls => CrossroadsMap.SightWalls;
        public IReadOnlyList<MapGate> Gates => CrossroadsMap.Gates;
        public IReadOnlyList<MapDisc> Cores => CrossroadsMap.Cores;
        public IReadOnlyList<MapRect> Brush => CrossroadsMap.Brush;
        public IReadOnlyList<MapDisc> Fountains => CrossroadsMap.Fountains;
        public MapDisc Pit => CrossroadsMap.Pit;

        /// <summary>Gates and cores in the order of their ids, from <see cref="EntityIds.FirstStructure"/> up.</summary>
        public IReadOnlyList<MapDisc> Structures => structures;

        private readonly List<MapDisc> structures = new List<MapDisc>();

        /// <summary>This one is gone, and shots fly over the place.</summary>
        public void Fall(int structure) => fallen.Add(structures[structure]);

        /// <summary>For the next match.</summary>
        public void StandAll() => fallen.Clear();

        /// <summary>False in forest, walls, standing gates and cores, and outside the map.</summary>
        public bool IsOpen(MapPoint place)
        {
            for (int i = 0; i < fallen.Count; i++)
                if ((place - MapPoint.From(fallen[i].Center)).Length <= fallen[i].RadiusMm / 1000f) return true;
            int column = (int)Math.Floor((place.X * 1000 - CrossroadsMap.GridOrigin.X) / NavGrid.CellMm);
            int row = (int)Math.Floor((place.Y * 1000 - CrossroadsMap.GridOrigin.Y) / NavGrid.CellMm);
            return column >= 0 && column < CrossroadsMap.GridWidth && row >= 0 && row < CrossroadsMap.GridHeight
                && ground[row * CrossroadsMap.GridWidth + column];
        }

        private IEnumerable<(int From, int To)> ForestRuns(int row)
        {
            int from = -1;
            for (int column = 0; column <= CrossroadsMap.GridWidth; column++)
            {
                bool isForest = column < CrossroadsMap.GridWidth && IsForest(column, row);
                if (isForest && from < 0) from = column;
                if (isForest || from < 0) continue;
                yield return (from, column);
                from = -1;
            }
        }

        private bool IsForest(int column, int row)
        {
            if (ground[row * CrossroadsMap.GridWidth + column]) return false;
            Vec2 middle = Corner(column, row) + new Vec2(NavGrid.CellMm / 2, NavGrid.CellMm / 2);
            foreach (var wall in Walls) if (wall.Contains(middle)) return false;
            foreach (var gate in Gates) if (gate.Footprint.Contains(middle)) return false;
            foreach (var core in Cores) if (core.Contains(middle)) return false;
            return true;
        }

        private static Vec2 Corner(int column, int row) => CrossroadsMap.GridOrigin + new Vec2(column * NavGrid.CellMm, row * NavGrid.CellMm);
    }
}
