using System.Collections.Generic;
using Relay.Sim;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>
    /// The whole map in the lower right corner, north up like the picture. Whoever is not in the snapshots is not on it. A right click walks there.
    /// </summary>
    public sealed class Minimap
    {
        private const float WidthLines = 360f, GapLines = 14f, PixelsPerMetre = 2f;
        private const float HalfWidth = Crossroads.HalfWidthMm / 1000f, HalfHeight = Crossroads.HalfHeightMm / 1000f;
        private static readonly Color Open = new Color(0.36f, 0.38f, 0.35f), Closed = new Color(0.07f, 0.14f, 0.09f);

        private readonly Texture2D ground;

        public Minimap(MapShapes shapes)
        {
            int width = (int)(2 * HalfWidth * PixelsPerMetre), height = (int)(2 * HalfHeight * PixelsPerMetre);
            var pixels = new Color[width * height];
            // Unity begins with the lowest line, and so does the map.
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    pixels[y * width + x] = shapes.IsOpen(new MapPoint((x + 0.5f) / PixelsPerMetre - HalfWidth, (y + 0.5f) / PixelsPerMetre - HalfHeight)) ? Open : Closed;
            ground = new Texture2D(width, height) { name = "Minimap" };
            ground.SetPixels(pixels);
            ground.Apply();
        }

        public void Destroy() => Object.Destroy(ground);

        /// <summary>Where it is in the window, counted from the top like all of GUI.</summary>
        public static Rect Place(Camera view)
        {
            Rect area = HudPen.Area(view);
            float scale = HudPen.FightScaleOf(view), width = WidthLines * scale, height = width * HalfHeight / HalfWidth;
            return new Rect(area.xMax - width - GapLines * scale, area.yMax - height - GapLines * scale, width, height);
        }

        /// <summary>Where it and its rim begin.</summary>
        /// <param name="unit">See <see cref="HudPen.FightScaleOf"/>.</param>
        public static float LeftOf(Rect area, float unit) => area.xMax - (WidthLines + GapLines + 3f) * unit;

        /// <summary>The place on the map under the cursor.</summary>
        /// <param name="cursor">As the mouse says it, from the bottom of the window.</param>
        /// <returns>False beside the small map.</returns>
        public static bool TryRead(Camera view, Vector2 cursor, out MapPoint place)
        {
            Rect box = Place(view);
            var at = new Vector2(cursor.x, Screen.height - cursor.y);
            place = new MapPoint((at.x - box.x) / box.width * 2f * HalfWidth - HalfWidth, HalfHeight - (at.y - box.y) / box.height * 2f * HalfHeight);
            return box.Contains(at);
        }

        public void Draw(HudPen pen, Camera view, IReadOnlyList<UnitPose> units, IReadOnlyList<HeroPose> heroes, int ownHeroId, SmithShow smith)
        {
            Rect box = Place(view);
            float scale = pen.Scale, rim = 3f * scale;
            pen.DrawPlate(new Rect(box.x - rim, box.y - rim, box.width + 2f * rim, box.height + 2f * rim), Look.Ink);
            pen.Picture(box, ground, Color.white);
            for (int i = 0; i < units.Count; i++)
            {
                UnitPose unit = units[i];
                if (!unit.IsAlive) continue;
                bool isStructure = EntityIds.IsStructure(unit.Id);
                float size = isStructure ? (unit.Kind == UnitKind.Core ? 17f : 12f) : unit.Kind == UnitKind.Camp ? 9f : 5f;
                Dot(pen, box, unit.Position, size * scale, unit.Team is Team team ? Palette.Of(team) : Palette.Gold);
            }
            // The Smith is a ring, and full when he can be claimed. Nobody else on it is hollow.
            if (smith.IsHere)
            {
                Dot(pen, box, default, 22f * scale, Look.Brass);
                if (!smith.IsKneeling) Dot(pen, box, default, 14f * scale, Look.Hollow);
            }
            for (int i = 0; i < heroes.Count; i++)
            {
                if (!heroes[i].IsAlive) continue;
                Dot(pen, box, heroes[i].Position, 14f * scale, heroes[i].EntityId == ownHeroId ? Color.white : Color.black);
                Dot(pen, box, heroes[i].Position, 10f * scale, Color.Lerp(Palette.Of(heroes[i].Team), Color.white, 0.25f));
            }
            DrawView(pen, view, box);
        }

        // The piece that the big picture shows.
        private static void DrawView(HudPen pen, Camera view, Rect box)
        {
            MapPoint low = DuelControls.GroundUnder(view, new Vector2(view.pixelRect.x, view.pixelRect.y));
            MapPoint high = DuelControls.GroundUnder(view, new Vector2(view.pixelRect.xMax, view.pixelRect.yMax));
            float left = Mathf.Max(box.x, X(box, low.X)), right = Mathf.Min(box.xMax, X(box, high.X)), top = Mathf.Max(box.y, Y(box, high.Y)), bottom = Mathf.Min(box.yMax, Y(box, low.Y));
            var color = new Color(1f, 1f, 1f, 0.7f);
            pen.Fill(new Rect(left, top, right - left, 1f), color);
            pen.Fill(new Rect(left, bottom - 1f, right - left, 1f), color);
            pen.Fill(new Rect(left, top, 1f, bottom - top), color);
            pen.Fill(new Rect(right - 1f, top, 1f, bottom - top), color);
        }

        private static void Dot(HudPen pen, Rect box, MapPoint place, float size, Color color) =>
            pen.Fill(new Rect(X(box, place.X) - size / 2f, Y(box, place.Y) - size / 2f, size, size), color);

        private static float X(Rect box, float metres) => box.x + (metres + HalfWidth) / (2f * HalfWidth) * box.width;
        private static float Y(Rect box, float metres) => box.y + (HalfHeight - metres) / (2f * HalfHeight) * box.height;
    }
}
