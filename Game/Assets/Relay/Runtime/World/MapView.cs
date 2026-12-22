using System;
using System.Collections.Generic;
using Relay.Sim;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>Builds the picture of the map from <see cref="MapShapes"/>, one object for each colour.</summary>
    public static class MapView
    {
        private const float ForestHeight = 1.2f, WallHeight = 1.8f, GateHeight = 3f, CoreHeight = 2.2f, LeafHeight = 0.7f;
        private const float LeafEvery = 0.6f, LeafWidth = 0.12f;
        private const int RoundSides = 40;

        /// <summary>Everything is put under this object.</summary>
        public static void Build(Transform parent, MapShapes shapes, Palette palette)
        {
            Vector3 corner = MapSpace.ToUnity(new Vec2(Crossroads.HalfWidthMm, Crossroads.HalfHeightMm));
            Add("Ground", new ShapeMesh().Box(new Vector3(-corner.x, -0.01f, -corner.z), new Vector3(corner.x, 0f, corner.z)), Palette.Ground);
            Add("Forest", Blocks(shapes.Forest, 0f, ForestHeight), Palette.Forest);
            Add("Walls", Blocks(shapes.Walls, 0f, WallHeight), Palette.Wall);
            Add("Brush Floor", Blocks(shapes.Brush, 0f, 0.02f), Palette.BrushFloor);
            Add("Brush", Leaves(shapes), Palette.BrushLeaf);
            Add("Pit", Round(shapes.Pit.RadiusMm, 0.01f), Palette.Pit, shapes.Pit.Center);

            // By team: blue first.
            for (int team = 0; team < shapes.Cores.Count; team++)
            {
                Color color = Palette.Of((Team)team);
                Add($"Core {team}", Round(shapes.Cores[team].RadiusMm, CoreHeight), Dim(color, 0.7f), shapes.Cores[team].Center);
                Add($"Fountain {team}", Round(shapes.Fountains[team].RadiusMm, 0.01f), Color.Lerp(Palette.Ground, color, 0.35f), shapes.Fountains[team].Center);
            }
            foreach (var gate in shapes.Gates)
                Add($"Gate {gate.Flag}", Round(gate.Footprint.RadiusMm, GateHeight), Dim(Palette.Of(gate.Team), 0.7f), gate.Footprint.Center);

            void Add(string name, ShapeMesh shape, Color color, Vec2 at = default)
            {
                var part = new GameObject(name);
                part.transform.SetParent(parent, false);
                part.transform.position = MapSpace.ToUnity(at);
                part.AddComponent<MeshFilter>().sharedMesh = shape.ToMesh(name);
                part.AddComponent<MeshRenderer>().sharedMaterial = palette.Solid(color);
            }
        }

        private static ShapeMesh Blocks(IReadOnlyList<MapRect> rects, float low, float high)
        {
            var shape = new ShapeMesh();
            foreach (var rect in rects)
            {
                Vector3 from = MapSpace.ToUnity(rect.SouthWest), to = MapSpace.ToUnity(rect.NorthEast);
                shape.Box(new Vector3(from.x, low, from.z), new Vector3(to.x, high, to.z));
            }
            return shape;
        }

        private static ShapeMesh Round(int radiusMm, float height)
        {
            float radius = radiusMm / 1000f;
            return new ShapeMesh().Turned(RoundSides, (radius, 0f), (radius, height), (0f, height));
        }

        // Thin stalks with room between them, so that a hero inside can still be seen by those who may see him.
        private static ShapeMesh Leaves(MapShapes shapes)
        {
            var shape = new ShapeMesh();
            foreach (var rect in shapes.Brush)
            {
                Vector3 from = MapSpace.ToUnity(rect.SouthWest), to = MapSpace.ToUnity(rect.NorthEast);
                int row = 0;
                for (float z = from.z + LeafEvery / 2; z < to.z; z += LeafEvery, row++)
                {
                    for (float x = from.x + LeafEvery * (row % 2 == 0 ? 0.25f : 0.75f); x + LeafWidth < to.x; x += LeafEvery)
                    {
                        if (!shapes.IsOpen(new MapPoint(x, z))) continue;
                        float height = LeafHeight * (0.7f + 0.3f * (float)Math.Abs(Math.Sin(x * 7 + z * 13)));
                        shape.Box(new Vector3(x, 0f, z), new Vector3(x + LeafWidth, height, z + LeafWidth));
                    }
                }
            }
            return shape;
        }

        private static Color Dim(Color color, float part) => new Color(color.r * part, color.g * part, color.b * part);
    }
}
