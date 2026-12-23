using System;
using System.Collections.Generic;
using Relay.Protocol;
using Relay.Sim;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>
    /// Draws minions, camps, what gates and cores do, and all HP bars of units, with plain stand-in shapes (ruling R49). It makes no objects: every
    /// frame it draws exactly what it is given. Blue stands on a round ring and red on a square one, so nobody has to go by colour alone.
    /// </summary>
    public sealed class UnitPainter
    {
        private const float GroundHeight = 0.04f, ShotHeight = 1f, BarGapMetres = 0.3f;
        private const int LungeTicks = 5;
        private static readonly Color Ghost = new Color(0.85f, 0.92f, 1f, 0.45f);
        private static readonly Color CampColor = new Color(0.62f, 0.42f, 0.75f);
        private static readonly Color Danger = new Color(1f, 0.3f, 0.15f);

        // The bars lie flat on the glass, so they are turned back as far as the camera looks down.
        private static readonly Quaternion ToTheCamera = Quaternion.Euler(CameraFraming.PitchDegrees - 90f, 0f, 0f);

        private readonly Palette palette;

        private readonly Mesh melee = new ShapeMesh()
            .Turned(12, (0.22f, 0f), (0.34f, 0.3f), (0.3f, 0.7f), (0.15f, 0.78f), (0.2f, 0.94f), (0f, 1.05f))
            .Box(new Vector3(-0.32f, 0.2f, 0.28f), new Vector3(0.32f, 0.74f, 0.38f)).ToMesh("Melee Minion");
        private readonly Mesh ranged = new ShapeMesh()
            .Turned(12, (0.3f, 0f), (0.18f, 0.7f), (0.24f, 0.8f), (0f, 1.2f))
            .Box(new Vector3(0.24f, 0f, 0.06f), new Vector3(0.32f, 1.1f, 0.14f))
            .Box(new Vector3(0.18f, 1.05f, 0f), new Vector3(0.38f, 1.25f, 0.2f)).ToMesh("Ranged Minion");
        private readonly Mesh ram = new ShapeMesh()
            .Box(new Vector3(-0.4f, 0.1f, -0.6f), new Vector3(0.4f, 0.4f, 0.4f))
            .Box(new Vector3(-0.3f, 0.7f, -0.6f), new Vector3(0.3f, 1.05f, 0.3f))
            .Box(new Vector3(-0.18f, 0.4f, -0.7f), new Vector3(0.18f, 0.72f, 0.95f)).ToMesh("Siege Ram");
        private readonly Mesh fang = new ShapeMesh()
            .Box(new Vector3(-0.3f, 0.35f, -0.75f), new Vector3(0.3f, 0.95f, 0.4f))
            .Box(new Vector3(-0.24f, 0.6f, 0.4f), new Vector3(0.24f, 1.1f, 0.95f))
            .Box(new Vector3(-0.22f, 1.1f, 0.42f), new Vector3(-0.08f, 1.4f, 0.55f)).Box(new Vector3(0.08f, 1.1f, 0.42f), new Vector3(0.22f, 1.4f, 0.55f))
            .Box(new Vector3(-0.3f, 0f, -0.7f), new Vector3(-0.12f, 0.35f, -0.5f)).Box(new Vector3(0.12f, 0f, -0.7f), new Vector3(0.3f, 0.35f, -0.5f))
            .Box(new Vector3(-0.3f, 0f, 0.15f), new Vector3(-0.12f, 0.35f, 0.35f)).Box(new Vector3(0.12f, 0f, 0.15f), new Vector3(0.3f, 0.35f, 0.35f)).ToMesh("Fang");
        private readonly Mesh shell = new ShapeMesh()
            .Turned(14, (0.85f, 0f), (0.95f, 0.3f), (0.75f, 0.8f), (0.35f, 1.2f), (0f, 1.3f))
            .Box(new Vector3(-0.22f, 0.15f, 0.8f), new Vector3(0.22f, 0.6f, 1.2f)).ToMesh("Shell");
        private readonly Mesh ember = new ShapeMesh()
            .Turned(8, (0.55f, 0f), (0.3f, 0.45f), (0.5f, 0.95f), (0f, 1.7f))
            .Box(new Vector3(-0.1f, 0.85f, 0.4f), new Vector3(0.1f, 1.05f, 0.75f)).ToMesh("Ember");

        private readonly Mesh rubble = new ShapeMesh().Turned(9, (1f, 0f), (0.8f, 0.1f), (0.3f, 0.06f), (0f, 0.12f)).ToMesh("Rubble");
        private readonly Mesh roundRing = new ShapeMesh().Arc(0.8f, 1f, 180f, 20).ToMesh("Blue Unit");
        private readonly Mesh squareRing = new ShapeMesh().Arc(0.95f, 1.2f, 180f, 4).ToMesh("Red Unit");
        private readonly Mesh edge = new ShapeMesh().Arc(0.96f, 1f, 180f, 40).ToMesh("Slam Edge");
        private readonly Mesh disc = new ShapeMesh().Arc(0f, 1f, 180f, 32).ToMesh("Slam");
        private readonly Mesh aim = new ShapeMesh().Strip().ToMesh("Aim");
        private readonly Mesh bolt = new ShapeMesh().Turned(8, (0f, -1f), (0.7f, -0.7f), (1f, 0f), (0.7f, 0.7f), (0f, 1f)).ToMesh("Bolt");
        private readonly Mesh back = new ShapeMesh().Patch().ToMesh("Bar Back");
        private readonly Mesh life = new ShapeMesh().Patch().ToMesh("Bar");
        private readonly Mesh closed = new ShapeMesh().Arc(3.3f, 3.6f, 180f, 48).ToMesh("Closed Core");
        private readonly Mesh target = new ShapeMesh().Arc(0.88f, 1f, 180f, 32).ToMesh("Target");
        private readonly Mesh safe = new ShapeMesh().Arc(1.3f, 1.5f, 180f, 40).ToMesh("Safe");

        public UnitPainter(Palette palette) => this.palette = palette;

        /// <param name="newest">For who winds up, and for whom.</param>
        /// <param name="now">The tick of what they do.</param>
        /// <param name="ownHeroId">Whoever aims at him is shown brighter.</param>
        /// <param name="pointedAt">Whom a click would attack now. His bar has a white rim.</param>
        public void Draw(SnapshotMessage newest, IReadOnlyList<UnitPose> units, IReadOnlyList<HeroPose> heroes, UnitFights fights, double now, int ownHeroId, int pointedAt)
        {
            for (int i = 0; i < units.Count; i++)
            {
                UnitPose unit = units[i];
                UnitSnapshot? told = newest?.Match?.Find(unit.Id);
                UnitAttack? attack = told?.Attack;
                if (EntityIds.IsStructure(unit.Id)) DrawStructure(unit, attack, units, heroes, now, ownHeroId);
                else DrawBody(unit, attack, fights, now);
                // The camp stands still in its tell. Where it is drawn it may still be on its way there.
                if (unit.Kind == UnitKind.Camp && unit.IsAlive && !unit.IsGoingHome && attack is UnitAttack slam && slam.TargetId == EntityIds.None) DrawSlam(unit.Camp.Value, MapPoint.From(told.Value.Position), slam, now);
                bool isClosed = newest?.Match != null && MatchPanel.IsClosed(newest.Match, unit);
                if (isClosed) Glow(closed, unit.Position, 1f, 1f, Palette.Faint(Palette.Pale, 0.6f));
                if (unit.IsAlive && !unit.IsGoingHome) DrawBar(unit, isClosed, unit.Id == pointedAt);
            }
            for (int i = 0; i < fights.Shots.Count; i++) DrawShot(fights.Shots[i]);
        }

        /// <summary>Around a hero that has just come back and that nothing hurts yet.</summary>
        public void DrawSafe(in HeroPose hero) => Glow(safe, hero.Position, 1f, 1f, Palette.Faint(Palette.Gold, 0.8f));

        private void DrawBody(in UnitPose unit, UnitAttack? attack, UnitFights fights, double now)
        {
            Mesh body = BodyOf(unit);
            Quaternion turn = Quaternion.LookRotation(new Vector3(unit.Facing.X, 0f, unit.Facing.Y), Vector3.up);
            if (!unit.IsAlive)
            {
                palette.DrawSolid(body, Matrix4x4.TRS(At(unit.Position, 0f), turn, new Vector3(1.1f, 0.15f, 1.1f)), Palette.Dead);
                return;
            }
            // Back while it winds up, and forward when it strikes.
            float lean = 0f;
            double since = fights.SinceBlow(unit.Id, now);
            if (since >= 0 && since < LungeTicks) lean = 0.35f * (float)(1 - since / LungeTicks);
            else if (attack is UnitAttack a && a.LandTick > now) lean = -0.2f * Mathf.Clamp01(1f - (float)(a.LandTick - now) / LaneNumbers.WindupTicks);
            var where = Matrix4x4.TRS(At(unit.Position + unit.Facing * lean, 0f), turn, Vector3.one);

            // Nothing hurts a camp on its way home, and one can see through it.
            if (unit.IsGoingHome)
            {
                palette.DrawGlow(body, where, Ghost);
                return;
            }
            palette.DrawSolid(body, where, unit.Team is Team team ? Palette.Of(team) : CampColor);
            float ring = unit.Kind == UnitKind.SiegeRam ? 0.8f : 0.5f; // around what it stands on
            if (unit.Team is Team own) Glow(own == Team.Blue ? roundRing : squareRing, unit.Position, ring, ring, Palette.Faint(Palette.Of(own), 0.85f));
        }

        // It is only here as long as the snapshots have it. When the camp dies or goes home, the circle is gone with the attack.
        private void DrawSlam(CampKind camp, MapPoint place, UnitAttack slam, double now)
        {
            if (now > slam.LandTick) return;
            CampNumbers numbers = CampNumbers.Of(camp);
            float reach = numbers.ReachMm / 1000f, done = Mathf.Clamp01(1f - (float)(slam.LandTick - now) / Math.Max(1, numbers.TellTicks));
            Glow(disc, place, reach, reach, Palette.Faint(Danger, 0.18f));
            Glow(disc, place, reach * done, reach * done, Palette.Faint(Danger, 0.3f));
            Glow(edge, place, reach, reach, Palette.Faint(Danger, 0.95f));
        }

        // The tower itself is part of the map, see MapView. What is left of it is flat, because one can walk there.
        private void DrawStructure(in UnitPose unit, UnitAttack? attack, IReadOnlyList<UnitPose> units, IReadOnlyList<HeroPose> heroes, double now, int ownHeroId)
        {
            if (!unit.IsAlive)
            {
                palette.DrawSolid(rubble, Matrix4x4.TRS(At(unit.Position, 0f), Quaternion.Euler(0f, 0f, 0f), new Vector3(unit.Radius, 1f, unit.Radius)), Palette.Dead);
                return;
            }
            if (!(attack is UnitAttack aimed) || aimed.LandTick < now) return;
            MapPoint target;
            if (Interpolation.TryFind(heroes, aimed.TargetId, out HeroPose hero)) target = hero.Position;
            else if (DrawnUnits.TryFind(units, aimed.TargetId, out UnitPose other)) target = other.Position;
            else return;
            MapPoint way = target - unit.Position;
            if (way.Length < 0.01f) return;
            bool isMe = aimed.TargetId == ownHeroId;
            palette.DrawGlow(aim, Matrix4x4.TRS(At(unit.Position, GroundHeight), Turn(way.Normalized()), new Vector3(isMe ? 0.35f : 0.15f, 1f, way.Length)), Palette.Faint(Danger, isMe ? 0.85f : 0.4f));
        }

        /// <summary>Around whoever a click would attack now. There is never more than one.</summary>
        public void DrawTarget(MapPoint place, float radius) => Glow(target, place, radius + 0.35f, radius + 0.35f, Color.white);

        // Grey on a core that nothing hurts yet.
        private void DrawBar(in UnitPose unit, bool isClosed, bool isPointedAt)
        {
            bool isLarge = EntityIds.IsStructure(unit.Id);
            float width = isLarge ? 3.2f : unit.Kind == UnitKind.Camp ? 1.6f : 0.95f, height = isLarge ? 0.3f : unit.Kind == UnitKind.Camp ? 0.2f : 0.13f;
            float left = unit.Hp / (float)unit.MaxHp, rim = isPointedAt ? 0.09f : 0.04f;
            Vector3 corner = At(unit.Position, unit.Height + (isLarge ? 3f : 1f) * BarGapMetres) + new Vector3(-width / 2f, 0f, 0f);
            // The second one is a little nearer to the camera, so it is always drawn on top.
            Vector3 nearer = ToTheCamera * new Vector3(0f, 0.05f, 0f);
            palette.DrawGlow(back, Matrix4x4.TRS(corner + ToTheCamera * new Vector3(-rim, 0f, -rim), ToTheCamera, new Vector3(width + 2f * rim, 1f, height + 2f * rim)), isPointedAt ? Color.white : new Color(0f, 0f, 0f, 0.8f));
            Color color = isClosed ? new Color(0.6f, 0.6f, 0.62f) : unit.Team is Team team ? Color.Lerp(Palette.Of(team), Color.white, 0.25f) : Palette.Gold;
            palette.DrawGlow(life, Matrix4x4.TRS(corner + nearer, ToTheCamera, new Vector3(width * left, 1f, height)), color);
        }

        private void DrawShot(in UnitShot shot)
        {
            float size = shot.Kind == UnitKind.Gate || shot.Kind == UnitKind.Core ? 0.32f : shot.Kind == UnitKind.Camp ? CampNumbers.BoltWidthMm / 1000f : 0.16f;
            Color color = shot.Team is Team team ? Color.Lerp(Palette.Of(team), Color.white, 0.5f) : Palette.Fire;
            palette.DrawSolid(bolt, Matrix4x4.TRS(At(shot.Place, ShotHeight), Turn(shot.Way), new Vector3(size, size, size * 1.8f)), color);
        }

        private Mesh BodyOf(in UnitPose unit) => unit.Kind switch
        {
            UnitKind.MeleeMinion => melee,
            UnitKind.RangedMinion => ranged,
            UnitKind.SiegeRam => ram,
            _ => unit.Camp switch { CampKind.Fang => fang, CampKind.Shell => shell, _ => ember },
        };

        private void Glow(Mesh mesh, MapPoint at, float width, float length, Color color) =>
            palette.DrawGlow(mesh, Matrix4x4.TRS(At(at, GroundHeight), Turn(new MapPoint(0f, 1f)), new Vector3(width, 1f, length)), color);

        private static Vector3 At(MapPoint map, float height) => new Vector3(map.X, height, map.Y);

        private static Quaternion Turn(MapPoint facing) => Quaternion.LookRotation(new Vector3(facing.X, 0f, facing.Y), Vector3.up);
    }
}
