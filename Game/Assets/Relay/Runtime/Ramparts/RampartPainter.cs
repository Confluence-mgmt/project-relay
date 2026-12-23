using System.Collections.Generic;
using Relay.Protocol;
using Relay.Sim;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>
    /// The walls that heroes raise. First the seam: a thin line that opens from the middle to both ends, and is all there when the wall comes. Then the wall,
    /// as long and as thick as it stops bodies, with a light on top that gets shorter with its time. Blue walls end in round posts and red ones in square
    /// ones. Whoever would be hurt sees where: a wide band with edges, which the own team does not get.
    /// </summary>
    public sealed class RampartPainter
    {
        /// <summary>From nothing to its full height. It stops everybody from its first tick on, so it must be quick.</summary>
        private const float RiseTicks = 3f;

        /// <summary>In its last second it sinks a little, but one never sees over it.</summary>
        private const float SinkTicks = 30f, Lowest = 0.6f;

        private const float High = 1.5f, OnGround = 0.055f;
        private static readonly Color Stone = new Color(0.55f, 0.53f, 0.50f), Danger = new Color(1f, 0.3f, 0.15f);

        private readonly Palette palette;
        private readonly Mesh strip = new ShapeMesh().Strip().ToMesh("Seam");
        private readonly Mesh band = new ShapeMesh().Strip().ToMesh("Seam Danger");
        private readonly Mesh edge = new ShapeMesh().Strip().ToMesh("Seam Edge");

        // One metre long, high and thick, its middle on the origin. Long is toward +X.
        private readonly Mesh wall = new ShapeMesh().Box(new Vector3(-0.5f, 0f, -0.5f), new Vector3(0.5f, 1f, 0.5f)).ToMesh("Rampart");
        private readonly Mesh top = new ShapeMesh().Box(new Vector3(-0.5f, 0f, -0.5f), new Vector3(0.5f, 1f, 0.5f)).ToMesh("Rampart Time");
        // A little higher than the wall, so that one sees them from everywhere.
        private readonly Mesh round = new ShapeMesh().Turned(12, (0.42f, 0f), (0.42f, 1.6f), (0f, 1.95f)).ToMesh("Blue Post");
        private readonly Mesh square = new ShapeMesh().Box(new Vector3(-0.4f, 0f, -0.4f), new Vector3(0.4f, 1.65f, 0.4f)).Box(new Vector3(-0.2f, 1.65f, -0.2f), new Vector3(0.2f, 1.95f, 0.2f)).ToMesh("Red Post");

        public RampartPainter(Palette palette) => this.palette = palette;

        /// <param name="now">The server's tick by now.</param>
        /// <param name="mine">Of the player.</param>
        public void Draw(IReadOnlyList<RampartSnapshot> ramparts, double now, Team mine)
        {
            for (int i = 0; i < ramparts.Count; i++)
            {
                RampartSnapshot one = ramparts[i];
                if (now >= one.EndTick) continue;
                if (now <= one.RiseTick) DrawSeam(one, now, one.Team != mine);
                else DrawWall(one, now);
            }
        }

        private void DrawSeam(in RampartSnapshot one, double now, bool isDangerous)
        {
            WallDef def = BraumKit.Hero.R.Wall.Value; // only one hero raises walls, and the snapshot has nothing of what hurts
            MapPoint place = MapPoint.From(one.Place), across = MapPoint.From(one.Aim).Normalized(), along = new MapPoint(across.Y, -across.X);
            float length = one.LengthMm / 1000f, width = one.WidthMm / 1000f, done = Mathf.Clamp01(1f - (float)(one.RiseTick - now) / def.RiseTick);
            Color color = Color.Lerp(Palette.Of(one.Team), Color.white, 0.35f);
            if (isDangerous)
            {
                // It hurts whoever stands with his middle this near to the middle line of the wall. How thick it is does not count.
                float reach = 2f * def.HurtsWithinMm / 1000f, whole = length + reach;
                Lay(band, place, along, reach, whole, Palette.Faint(Danger, 0.12f + 0.22f * done));
                for (int side = -1; side <= 1; side += 2) Lay(edge, place + across * (side * reach / 2f), along, 0.08f, whole, Palette.Faint(Danger, 0.95f));
            }
            // Where it will stand, faint and whole from the first moment, and the line that opens in it.
            Lay(strip, place, along, width, length, Palette.Faint(color, 0.35f));
            Lay(strip, place, along, width * 0.45f, length * done, Palette.Faint(Color.white, 0.95f));
        }

        private void DrawWall(in RampartSnapshot one, double now)
        {
            MapPoint place = MapPoint.From(one.Place), across = MapPoint.From(one.Aim).Normalized(), along = new MapPoint(across.Y, -across.X);
            Quaternion turn = Quaternion.LookRotation(new Vector3(across.X, 0f, across.Y), Vector3.up);
            float length = one.LengthMm / 1000f, width = one.WidthMm / 1000f, left = (float)(one.EndTick - now);
            float grown = Mathf.Clamp01((float)(now - one.RiseTick) / RiseTicks), sunk = Lowest + (1f - Lowest) * Mathf.Clamp01(left / SinkTicks), high = High * Mathf.Min(0.35f + 0.65f * grown, sunk);
            Color team = Palette.Of(one.Team);
            palette.DrawSolid(wall, Matrix4x4.TRS(At(place, 0f), turn, new Vector3(length, high, width)), Stone);
            float part = Mathf.Clamp01(left / (one.EndTick - one.RiseTick));
            palette.DrawSolid(top, Matrix4x4.TRS(At(place, high), turn, new Vector3(length * part, 0.1f, width * 0.6f)), Color.Lerp(team, Color.white, 0.3f));
            Mesh post = one.Team == Team.Blue ? round : square;
            for (int side = -1; side <= 1; side += 2) palette.DrawSolid(post, Matrix4x4.TRS(At(place + along * (side * (length / 2f - 0.2f)), 0f), turn, new Vector3(1f, high / High, 1f)), team);
        }

        // A strip begins at its end and not in its middle.
        private void Lay(Mesh mesh, MapPoint middle, MapPoint along, float width, float length, Color color) =>
            palette.DrawGlow(mesh, Matrix4x4.TRS(At(middle - along * (length / 2f), OnGround), Quaternion.LookRotation(new Vector3(along.X, 0f, along.Y), Vector3.up), new Vector3(width, 1f, length)), color);

        private static Vector3 At(MapPoint map, float height) => new Vector3(map.X, height, map.Y);
    }
}
