using System;
using System.Collections.Generic;
using Relay.Content;
using Relay.Sim;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>Builds the picture of the map from <see cref="MapShapes"/>, one object for each colour.</summary>
    public static class MapView
    {
        private const float ForestHeight = 1.2f, WallHeight = 1.8f, LeafHeight = 0.7f;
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
                Add(CoreName(team), Core(shapes.Cores[team].RadiusMm / 1000f), CoreColor((Team)team), shapes.Cores[team].Center);
                Add(FountainName(team), Round(shapes.Fountains[team].RadiusMm, 0.01f), FountainColor((Team)team), shapes.Fountains[team].Center);
            }
            foreach (var gate in shapes.Gates)
                Add(GateName(gate), Tower(gate.Footprint.RadiusMm / 1000f), CoreColor(gate.Team), gate.Footprint.Center);

            void Add(string name, ShapeMesh shape, Color color, Vec2 at = default)
            {
                var part = new GameObject(name);
                part.transform.SetParent(parent, false);
                part.transform.position = MapSpace.ToUnity(at);
                part.AddComponent<MeshFilter>().sharedMesh = shape.ToMesh(name);
                part.AddComponent<MeshRenderer>().sharedMaterial = palette.Solid(color);
            }
        }

        /// <summary>Gives everything that belongs to a team its colour again, after the player has chosen other ones.</summary>
        public static void Paint(Transform parent, MapShapes shapes, Palette palette)
        {
            for (int team = 0; team < shapes.Cores.Count; team++)
            {
                Set(CoreName(team), CoreColor((Team)team));
                Set(FountainName(team), FountainColor((Team)team));
            }
            foreach (var gate in shapes.Gates) Set(GateName(gate), CoreColor(gate.Team));

            void Set(string name, Color color) => parent.Find(name).GetComponent<MeshRenderer>().sharedMaterial = palette.Solid(color);
        }

        private static Color CoreColor(Team team) => Dim(Palette.Of(team), 0.7f);
        private static Color FountainColor(Team team) => Color.Lerp(Palette.Ground, Palette.Of(team), 0.35f);
        private static string FountainName(int team) => $"Fountain {team}";

        /// <summary>The gates and cores on this map, in the order of <see cref="MapShapes.Structures"/>.</summary>
        public static GameObject[] Structures(Transform parent, MapShapes shapes)
        {
            var found = new List<GameObject>();
            for (int team = 0; team < shapes.Cores.Count; team++)
            {
                found.Add(parent.Find(CoreName(team)).gameObject);
                foreach (var gate in shapes.Gates)
                    if ((int)gate.Team == team) found.Add(parent.Find(GateName(gate)).gameObject);
            }
            return found.ToArray();
        }

        private static string CoreName(int team) => $"Core {team}";
        private static string GateName(MapGate gate) => $"Gate {gate.Flag}";

        // On the ground they are exactly as wide as what one cannot walk through.
        private static ShapeMesh Tower(float radius) => new ShapeMesh()
            .Turned(RoundSides, (radius, 0f), (radius, 0.4f), (0.5f * radius, 0.7f), (0.38f * radius, 3.2f), (0.55f * radius, 3.5f), (0.55f * radius, 3.9f), (0.25f * radius, 3.9f), (0f, 4.4f));

        private static ShapeMesh Core(float radius) => new ShapeMesh()
            .Turned(RoundSides, (radius, 0f), (radius, 0.35f), (0.7f * radius, 0.7f), (0.35f * radius, 0.8f))
            .Turned(6, (0.12f * radius, 0.8f), (0.48f * radius, 2.3f), (0f, 4.4f));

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
