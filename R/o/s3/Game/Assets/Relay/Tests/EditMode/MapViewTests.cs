using System.Linq;
using NUnit.Framework;
using Relay.Content;
using Relay.Sim;
using UnityEngine;

namespace Relay.Game.Tests
{
    public class MapViewTests
    {
        /// <summary>
        /// Every 25 cm of the map: where the server lets a hero's middle or a shot be, nothing solid is drawn, and where it does
        /// not, exactly one solid thing is.
        /// </summary>
        [Test]
        public void Matches_the_map_data()
        {
            var shapes = new MapShapes();
            NavGrid server = CrossroadsMap.Grid(JinwooKit.Hero.RadiusMm, FallenGates.None);
            var covered = new int[server.CellCount];
            foreach (var rect in shapes.Forest.Concat(shapes.Walls))
            {
                // Along the lines of the grid, so that no cell is drawn half.
                foreach (int edge in new[] { rect.SouthWest.X, rect.SouthWest.Y, rect.NorthEast.X, rect.NorthEast.Y }) Assert.AreEqual(0, edge % NavGrid.CellMm);
                for (int y = rect.SouthWest.Y; y < rect.NorthEast.Y; y += NavGrid.CellMm)
                    for (int x = rect.SouthWest.X; x < rect.NorthEast.X; x += NavGrid.CellMm)
                        covered[(y - server.Origin.Y) / NavGrid.CellMm * server.Width + (x - server.Origin.X) / NavGrid.CellMm]++;
            }
            var round = shapes.Gates.Select(g => g.Footprint).Concat(shapes.Cores).ToArray();
            int wrong = 0;
            for (int cell = 0; cell < server.CellCount; cell++)
            {
                Vec2 middle = server.CenterOf(cell);
                int solid = covered[cell] + round.Count(d => d.Contains(middle));
                bool isOpen = shapes.IsOpen(MapPoint.From(middle));
                if (solid != (server.IsGround(cell) ? 0 : 1) || isOpen != server.IsGround(cell)) wrong++;
            }
            Assert.AreEqual(0, wrong, "cells that look different from what the server plays on");

            // The rest is the very same list the server has.
            CollectionAssert.AreEqual(CrossroadsMap.SightWalls, shapes.Walls);
            CollectionAssert.AreEqual(CrossroadsMap.Brush, shapes.Brush);
            CollectionAssert.AreEqual(CrossroadsMap.Gates, shapes.Gates);
            Assert.AreEqual(9_000, shapes.Pit.RadiusMm);
            Assert.AreEqual(4, shapes.Gates.Count);
            Assert.IsFalse(shapes.IsOpen(new MapPoint(500f, 0f)));
        }

        /// <summary>Unity draws a triangle only from the side on which its corners go clockwise.</summary>
        [Test]
        public void Shapes_are_seen_from_outside()
        {
            var shapes = new[]
            {
                new ShapeMesh().Box(new Vector3(-1f, 0f, -2f), new Vector3(1f, 3f, 2f)),
                new ShapeMesh().Turned(12, (0.5f, 0f), (0.5f, 1f), (0f, 1.5f)),
                new ShapeMesh().Arc(0f, 1f, 40f, 8),
                new ShapeMesh().Strip(),
            };
            foreach (ShapeMesh shape in shapes)
            {
                Assert.AreEqual(shape.Vertices.Count, shape.Normals.Count);
                for (int i = 0; i < shape.Triangles.Count; i += 3)
                {
                    Vector3 a = shape.Vertices[shape.Triangles[i]], b = shape.Vertices[shape.Triangles[i + 1]], c = shape.Vertices[shape.Triangles[i + 2]];
                    Vector3 front = Vector3.Cross(b - a, c - a), normal = shape.Normals[shape.Triangles[i]];
                    Assert.AreEqual(1f, normal.magnitude, 0.001f);
                    // A slice has a corner twice, so one of its two triangles has no area.
                    Assert.GreaterOrEqual(Vector3.Dot(front, normal), 0f);
                    // Outward: away from the middle line, or up.
                    Vector3 outward = new Vector3(a.x, 0f, a.z) + new Vector3(b.x, 0f, b.z) + new Vector3(c.x, 0f, c.z);
                    Assert.IsTrue(normal.y > 0f || Vector3.Dot(normal, outward) > 0f);
                }
            }
        }

        [Test]
        public void An_arc_opens_north()
        {
            ShapeMesh arc = new ShapeMesh().Arc(0f, 1f, 40f, 8);
            float widest = arc.Vertices.Where(v => v.magnitude > 0.5f).Max(v => Mathf.Abs(v.x));
            Assert.AreEqual(Mathf.Sin(40f * Mathf.Deg2Rad), widest, 0.001f);
            Assert.IsTrue(arc.Vertices.All(v => v.z >= -0.001f));
        }
    }
}
