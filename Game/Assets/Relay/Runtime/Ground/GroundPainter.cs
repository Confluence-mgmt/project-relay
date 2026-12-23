using System.Collections.Generic;
using Relay.Sim;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>
    /// What heroes draw on the ground, exactly as large as it works. Three outlines that nobody can take for one another (SPEC section 35): a strip with a front that runs
    /// along it until it breaks, a circle that a second ring closes in on until it strikes, and a field with spokes that turns as long as it slows. What is hostile
    /// is filled and has a hard red edge and a second one outside it, so that color is not the only sign. That of the own team is thin and pale (ruling R134).
    /// </summary>
    public sealed class GroundPainter
    {
        /// <summary>A blast stays bright for so long after it.</summary>
        public const int FlashTicks = 7;

        private const float OnGround = 0.06f, EdgeWidth = 0.1f, SpokesPerTurn = 6f, DegreesPerTick = 2.5f;
        private static readonly Color Danger = new Color(1f, 0.3f, 0.15f);

        private readonly Palette palette;
        private readonly Mesh strip = new ShapeMesh().Strip().ToMesh("Ground Strip");
        private readonly Mesh disc = new ShapeMesh().Arc(0f, 1f, 180f, 48).ToMesh("Ground Disc");
        private readonly Mesh ring = new ShapeMesh().Arc(0.965f, 1f, 180f, 64).ToMesh("Ground Ring");
        private readonly Mesh closing = new ShapeMesh().Arc(0.93f, 1f, 180f, 64).ToMesh("Ground Closing");

        private readonly List<GroundArea> lying = new List<GroundArea>(), broken = new List<GroundArea>();

        public GroundPainter(Palette palette) => this.palette = palette;

        /// <param name="areas">From <see cref="Relay.Client.OwnHero.Areas"/>.</param>
        /// <param name="now">From <see cref="Relay.Client.OwnHero.Tick"/>: the moment that counts for the player's own steps.</param>
        /// <param name="mine">The team of the player.</param>
        public void Draw(IReadOnlyList<GroundArea> areas, double now, Team mine)
        {
            // One that is gone although its time was not over went with its owner, and does not flash.
            for (int i = 0; i < lying.Count; i++)
                if (lying[i].Def.Damage > 0 && now >= lying[i].EndTick - 1 && !Lies(areas, lying[i])) broken.Add(lying[i]);
            lying.Clear();
            for (int i = 0; i < areas.Count; i++) lying.Add(areas[i]);

            for (int i = 0; i < areas.Count; i++) DrawOne(areas[i], now, areas[i].Team != mine);
            for (int i = broken.Count - 1; i >= 0; i--)
            {
                float left = 1f - (float)(now - broken[i].EndTick) / FlashTicks;
                if (left <= 0f || left > 1.5f) broken.RemoveAt(i);
                else Fill(broken[i], Palette.Faint(Color.white, (broken[i].Team != mine ? 0.75f : 0.35f) * Mathf.Clamp01(left)));
            }
        }

        private static bool Lies(IReadOnlyList<GroundArea> areas, in GroundArea one)
        {
            for (int i = 0; i < areas.Count; i++)
                if (areas[i].StartTick == one.StartTick && areas[i].Place == one.Place && areas[i].Team == one.Team) return true;
            return false;
        }

        private void DrawOne(in GroundArea area, double now, bool isHostile)
        {
            float done = Mathf.Clamp01((float)(now - area.StartTick) / Mathf.Max(1, area.Def.FirstTick));
            Color color = isHostile ? Danger : Palette.Pale, edge = Palette.Faint(color, isHostile ? 0.95f : 0.45f);
            MapPoint place = MapPoint.From(area.Place);
            float size = area.Def.RadiusMm / 1000f;
            if (isHostile) Fill(area, Palette.Faint(color, area.Def.Damage == 0 ? 0.2f : 0.12f + 0.23f * done));
            if (area.Def.IsStrip)
            {
                MapPoint along = new MapPoint(area.Aim.X, area.Aim.Y).Normalized(), across = new MapPoint(-along.Y, along.X);
                float length = area.Def.LengthMm / 1000f;
                for (int side = -1; side <= 1; side += 2)
                {
                    Lay(strip, place + across * (side * size), along, EdgeWidth, length, edge);
                    if (isHostile) Lay(strip, place + across * (side * (size + 0.2f)), along, EdgeWidth * 0.6f, length, edge);
                }
                if (isHostile) Lay(strip, place, along, size * 2f, length * done, Palette.Faint(color, 0.25f));
                Lay(strip, place + along * (length * done), across, EdgeWidth * 2f, size, edge);
                Lay(strip, place + along * (length * done), across * -1f, EdgeWidth * 2f, size, edge);
                return;
            }
            var north = new MapPoint(0f, 1f);
            Lay(ring, place, north, size, size, edge);
            if (isHostile) Lay(ring, place, north, size + 0.2f, size + 0.2f, edge);
            if (area.Def.Damage > 0)
            {
                Lay(closing, place, north, size * (1f - done), size * (1f - done), edge);
                return;
            }
            for (int spoke = 0; spoke < SpokesPerTurn; spoke++)
            {
                float angle = (spoke * 360f / SpokesPerTurn + (float)(now - area.StartTick) * DegreesPerTick) * Mathf.Deg2Rad;
                var way = new MapPoint(Mathf.Sin(angle), Mathf.Cos(angle));
                Lay(strip, place + way * (size * 0.35f), way, 0.12f, size * 0.5f, Palette.Faint(color, isHostile ? 0.7f : 0.35f));
            }
        }

        private void Fill(in GroundArea area, Color color)
        {
            float size = area.Def.RadiusMm / 1000f;
            MapPoint place = MapPoint.From(area.Place);
            if (area.Def.IsStrip) Lay(strip, place, new MapPoint(area.Aim.X, area.Aim.Y).Normalized(), size * 2f, area.Def.LengthMm / 1000f, color);
            else Lay(disc, place, new MapPoint(0f, 1f), size, size, color);
        }

        // A strip begins at its place and leads along.
        private void Lay(Mesh mesh, MapPoint from, MapPoint along, float width, float length, Color color) =>
            palette.DrawGlow(mesh, Matrix4x4.TRS(new Vector3(from.X, OnGround, from.Y), Quaternion.LookRotation(new Vector3(along.X, 0f, along.Y), Vector3.up), new Vector3(width, 1f, length)), color);
    }
}
