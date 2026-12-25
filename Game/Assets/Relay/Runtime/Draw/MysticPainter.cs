using System.Collections.Generic;
using Relay.Protocol;
using Relay.Sim;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>
    /// What a Mira has laid on the ground, in plain shapes: her beacon with a ring that runs out, and her field with a wave that goes outward and is at the edge on each beat. Everything is
    /// drawn from the newest snapshot, in the colour of its team, exactly as large as what it does.
    /// </summary>
    public sealed class MysticPainter
    {
        private const float GlowHeight = 0.06f;
        private const int FlashTicks = 8;

        private readonly Palette palette;
        private readonly Mesh disc = new ShapeMesh().Arc(0f, 1f, 180f, 40).ToMesh("Field");
        private readonly Mesh edge = new ShapeMesh().Arc(0.96f, 1f, 180f, 48).ToMesh("Field Edge");
        private readonly Mesh wave = new ShapeMesh().Arc(0.86f, 1f, 180f, 48).ToMesh("Field Wave");
        private readonly Mesh ring = new ShapeMesh().Arc(0.8f, 1f, 180f, 32).ToMesh("Beacon Ring");
        private readonly Mesh post = new ShapeMesh().Turned(12, (0f, 0f), (0.3f, 0.02f), (0.16f, 0.3f), (0.1f, 1.5f), (0.2f, 1.7f), (0f, 2f)).ToMesh("Beacon");

        private readonly List<BeaconSnapshot> before = new List<BeaconSnapshot>();
        private readonly List<(MapPoint Place, Team Team, int Tick)> used = new List<(MapPoint, Team, int)>();
        private int readTick = -1;

        public MysticPainter(Palette palette) => this.palette = palette;

        /// <summary>Another match.</summary>
        public void Forget()
        {
            before.Clear();
            used.Clear();
            readTick = -1;
        }

        /// <param name="newest">Null before the first snapshot.</param>
        /// <param name="now">The tick of the casts.</param>
        public void Draw(SnapshotMessage newest, double now)
        {
            if (newest == null) return;
            if (newest.Tick != readTick) Read(newest);
            for (int i = 0; i < newest.Mystic.Resonances.Count; i++) DrawField(newest.Mystic.Resonances[i], now);
            for (int i = 0; i < newest.Mystic.Beacons.Count; i++) DrawBeacon(newest.Mystic.Beacons[i], now);
            for (int i = 0; i < used.Count; i++)
            {
                float age = Mathf.Clamp01((float)(now - used[i].Tick) / FlashTicks);
                if (age < 1f) Glow(ring, used[i].Place, 0.6f + 1.8f * age, Palette.Faint(Light(used[i].Team), 0.9f * (1f - age)));
            }
        }

        // One that is gone before its time was used, or its owner fell.
        private void Read(SnapshotMessage newest)
        {
            readTick = newest.Tick;
            used.RemoveWhere(newest.Tick, static (u, tick) => tick > u.Tick + 2 * FlashTicks);
            for (int i = 0; i < before.Count; i++)
            {
                if (before[i].EndTick <= newest.Tick + 2 || !before[i].IsUp(newest.Tick)) continue;
                bool isThere = false;
                for (int j = 0; j < newest.Mystic.Beacons.Count; j++) isThere |= newest.Mystic.Beacons[j].Place == before[i].Place && newest.Mystic.Beacons[j].EndTick == before[i].EndTick;
                if (!isThere) used.Add((MapPoint.From(before[i].Place), before[i].Team, newest.Tick));
            }
            before.Clear();
            for (int i = 0; i < newest.Mystic.Beacons.Count; i++) before.Add(newest.Mystic.Beacons[i]);
        }

        private void DrawBeacon(in BeaconSnapshot beacon, double now)
        {
            MapPoint at = MapPoint.From(beacon.Place);
            Color color = Light(beacon.Team);
            if (now <= beacon.RiseTick)
            {
                Glow(ring, at, 0.5f, Palette.Faint(color, 0.4f));
                return;
            }
            float left = Mathf.Clamp01((float)((beacon.EndTick - now) / (beacon.EndTick - beacon.RiseTick)));
            palette.DrawSolid(post, Matrix4x4.TRS(new Vector3(at.X, 0f, at.Y), Quaternion.Euler(0f, 0f, 0f), Vector3.one), Palette.Of(beacon.Team));
            // Full at the start, on the post at the end. The own one is brighter: only that one can be used.
            Glow(ring, at, 0.35f + 0.9f * left, Palette.Faint(beacon.IsMine ? Palette.Gold : color, beacon.IsMine ? 0.95f : 0.6f));
        }

        private void DrawField(in ResonanceSnapshot field, double now)
        {
            MapPoint at = MapPoint.From(field.Place);
            float radius = field.RadiusMm / 1000f;
            Color color = Light(field.Team);
            Glow(edge, at, radius, Palette.Faint(color, 0.9f));
            if (now <= field.StartTick) return;
            Glow(disc, at, radius, Palette.Faint(color, 0.16f));
            float beat = (float)(((now - field.StartTick) % field.EveryTicks) / field.EveryTicks);
            Glow(wave, at, radius * beat, Palette.Faint(color, 0.25f + 0.55f * beat));
        }

        private void Glow(Mesh mesh, MapPoint at, float size, Color color) =>
            palette.DrawGlow(mesh, Matrix4x4.TRS(new Vector3(at.X, GlowHeight, at.Y), Quaternion.Euler(0f, 0f, 0f), new Vector3(size, 1f, size)), color);

        private static Color Light(Team team) => Color.Lerp(Palette.Of(team), Color.white, 0.35f);
    }
}
