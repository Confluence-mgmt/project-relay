using System;
using System.Collections.Generic;
using Relay.Sim;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>
    /// Draws the heroes and their casts with plain shapes. Every frame it draws exactly what it is given, so a hero that is not
    /// in the list is simply not there.
    /// </summary>
    public sealed class DuelPainter
    {
        /// <summary>For how long an order shows on the ground.</summary>
        public const float MarkSeconds = 0.45f;

        private const float GlowHeight = 0.05f;
        private const int HitFlashTicks = 4, PunchTicks = 5;

        private readonly Palette palette;

        private readonly Mesh body = new ShapeMesh().Turned(20, (0f, 0f), (0.35f, 0.06f), (0.5f, 0.35f), (0.5f, 1.5f), (0.42f, 1.78f), (0.24f, 1.95f), (0f, 2f)).ToMesh("Body");
        private readonly Mesh fist = new ShapeMesh().Box(new Vector3(-0.16f, 1f, 0.3f), new Vector3(0.16f, 1.32f, 0.95f)).ToMesh("Fist");
        private readonly Mesh hat = new ShapeMesh().Turned(20, (0.75f, 1.6f), (0.75f, 1.68f), (0.2f, 2.15f), (0f, 2.15f)).ToMesh("Blue Hat");
        private readonly Mesh horns = new ShapeMesh()
            .Box(new Vector3(-0.62f, 1.55f, -0.1f), new Vector3(-0.4f, 2.45f, 0.12f))
            .Box(new Vector3(0.4f, 1.55f, -0.1f), new Vector3(0.62f, 2.45f, 0.12f)).ToMesh("Red Horns");
        private readonly Mesh ball = Ball();
        private readonly Mesh roundRing = new ShapeMesh().Arc(0.72f, 0.92f, 180f, 32).ToMesh("Blue Ring");
        private readonly Mesh squareRing = new ShapeMesh().Arc(0.8f, 1.1f, 180f, 4).ToMesh("Red Ring");
        private readonly Mesh ownRing = new ShapeMesh().Arc(1.16f, 1.26f, 180f, 40).ToMesh("Own Ring");
        private readonly Mesh thinRing = new ShapeMesh().Arc(0.8f, 1f, 180f, 32).ToMesh("Mark");
        private readonly Mesh disc = new ShapeMesh().Arc(0f, 1f, 180f, 32).ToMesh("Disc");
        private readonly Mesh strip = new ShapeMesh().Strip().ToMesh("Strip");
        private readonly Mesh cone;
        private readonly Mesh guard;
        private readonly Mesh askedGuard;

        private readonly Dictionary<int, Trail> trails = new Dictionary<int, Trail>();

        private sealed class Trail
        {
            public MapPoint From, To;
        }

        public DuelPainter(Palette palette)
        {
            this.palette = palette;
            // The shapes are as wide as the rules say. The length comes from the size they are drawn at.
            cone = new ShapeMesh().Arc(0f, 1f, CastBook.Kit.Q.Strikes.Value.HalfAngleDegrees, 16).ToMesh("Cone");
            guard = new ShapeMesh().Arc(0.95f, 1.5f, CastBook.Kit.W.Guard.Value.HalfAngleDegrees, 20).ToMesh("Guard");
            askedGuard = new ShapeMesh().Arc(1.42f, 1.5f, CastBook.Kit.W.Guard.Value.HalfAngleDegrees, 20).ToMesh("Asked Guard");
        }

        /// <param name="bodies">Who has a body of his own. Of him only the rings are drawn here. Null: nobody has.</param>
        public void DrawHeroes(IReadOnlyList<HeroPose> poses, CastBook casts, double now, int ownId, HeroStage bodies = null)
        {
            for (int i = 0; i < poses.Count; i++)
            {
                if (bodies == null || !bodies.Has(poses[i].EntityId)) DrawHero(poses[i], casts, now);
                if (poses[i].IsAlive) DrawRings(poses[i], poses[i].EntityId == ownId);
            }
        }

        /// <param name="poses">Where everybody is drawn.</param>
        /// <param name="casts">What they do.</param>
        /// <param name="now">The tick of the casts.</param>
        /// <param name="shown">The tick of the poses of the others, a little before that.</param>
        /// <param name="bodies">As in <see cref="DrawHeroes"/>. His moves and his fire show what he does, only the way of the dragon is still marked.</param>
        public void DrawCasts(IReadOnlyList<HeroPose> poses, CastBook casts, double now, double shown, HeroStage bodies = null)
        {
            for (int i = 0; i < casts.Windups.Count; i++)
            {
                var windup = casts.Windups[i];
                if (IsReal(windup.SourceId) || !Interpolation.TryFind(poses, windup.SourceId, out var hero)) continue;
                float done = Mathf.Clamp01((float)(casts.TimeOf(windup.SourceId, now) - windup.StartTick) / Math.Max(1, windup.ReleaseTick - windup.StartTick));
                float length = CastBook.Kit.Basic.RangeMm / 1000f * done;
                Glow(strip, hero.Position, hero.Facing, 0.4f, length, Palette.Faint(Light(hero.Team), 0.55f));
            }
            for (int i = 0; i < casts.Casts.Count; i++)
            {
                var cast = casts.Casts[i];
                if (IsReal(cast.SourceId) && cast.Slot != AbilitySlot.R || !Interpolation.TryFind(poses, cast.SourceId, out var hero)) continue;
                double time = casts.TimeOf(cast, now);
                switch (cast.Slot)
                {
                    case AbilitySlot.Q: DrawFists(cast, hero, time); break;
                    case AbilitySlot.W: DrawGuard(cast, hero, time); break;
                    // The own hero is not drawn in the past.
                    case AbilitySlot.E: DrawDash(cast, hero, cast.IsOwn ? time : shown, time); break;
                    case AbilitySlot.R: DrawKick(cast, hero, casts); break;
                }
            }
            for (int i = 0; i < casts.Shots.Count; i++)
                if (!IsReal(casts.Shots[i].SourceId)) DrawDragon(casts.Shots[i], now);
            Forget(casts);

            bool IsReal(int id) => bodies != null && bodies.Has(id);
        }

        /// <summary>
        /// A guard that was asked for. Thin and pale, nothing like a real one, which is gold and comes only when the server says so.
        /// </summary>
        public void DrawAskedGuard(in HeroPose hero, MapPoint cursor)
        {
            MapPoint way = cursor - hero.Position;
            Glow(askedGuard, hero.Position, way.Length > 0.01f ? way.Normalized() : hero.Facing, 1f, 1f, Palette.Faint(Palette.Pale, 0.45f));
        }

        /// <param name="mark">The order.</param>
        /// <param name="age">Seconds since it was given.</param>
        /// <param name="poses">To find who is attacked.</param>
        public void DrawMark(in OrderMark mark, float age, IReadOnlyList<HeroPose> poses)
        {
            float left = 1f - age / MarkSeconds;
            if (left <= 0f || (mark.Verb != Verb.Move && mark.Verb != Verb.AttackTarget)) return;
            MapPoint at = mark.At;
            bool isAttack = mark.Verb == Verb.AttackTarget;
            if (isAttack && Interpolation.TryFind(poses, mark.TargetId, out var target)) at = target.Position;
            Color color = !mark.IsTaken ? Palette.Dead : isAttack ? Palette.Red : new Color(0.4f, 1f, 0.45f);
            float size = (isAttack ? 1f : 0.35f) + 0.55f * left;
            Glow(thinRing, at, new MapPoint(0f, 1f), size, size, Palette.Faint(color, 0.3f + 0.7f * left));
        }

        private void DrawHero(in HeroPose hero, CastBook casts, double now)
        {
            Color color = hero.IsAlive ? Palette.Of(hero.Team) : Palette.Dead;
            double sinceHit = now - casts.LastHit(hero.EntityId);
            if (sinceHit >= 0 && sinceHit < HitFlashTicks) color = Color.white;

            var (height, spin) = Kick(casts, hero.EntityId, now);
            Vector3 place = At(hero.Position, height);
            Quaternion turn = Turn(hero.Facing) * Quaternion.Euler(0f, spin, 0f);
            if (!hero.IsAlive)
            {
                // On its back.
                place.y = 0.5f;
                turn = Turn(hero.Facing) * Quaternion.Euler(-90f, 0f, 0f);
            }
            var where = Matrix4x4.TRS(place, turn, Vector3.one);
            palette.DrawSolid(body, where, color);
            palette.DrawSolid(hero.Team == Team.Blue ? hat : horns, where, color);
            if (!hero.IsAlive) return;

            var reach = Matrix4x4.TRS(place, turn, new Vector3(1f, 1f, 1f + Reach(casts, hero.EntityId, now)));
            palette.DrawSolid(fist, reach, Palette.Pale);
        }

        // Friend or foe, who I am, and where he looks. His fire is red on both sides, so it never tells.
        private void DrawRings(in HeroPose hero, bool isOwn)
        {
            var north = new MapPoint(0f, 1f);
            Glow(hero.Team == Team.Blue ? roundRing : squareRing, hero.Position, north, 1f, 1f, Palette.Faint(Palette.Of(hero.Team), 0.9f));
            if (isOwn) Glow(ownRing, hero.Position, north, 1f, 1f, Palette.Faint(Color.white, 0.9f));
            Glow(strip, hero.Position + hero.Facing * 1f, hero.Facing, 0.18f, 0.7f, Palette.Faint(Palette.Pale, 0.9f));
        }

        // How far the fist is out: back during a windup, forward right after a blow.
        private static float Reach(CastBook casts, int entityId, double now)
        {
            double since = casts.TimeOf(entityId, now) - casts.LastPunch(entityId);
            if (since >= 0 && since < PunchTicks) return (float)(1.3 * (1 - since / PunchTicks));
            for (int i = 0; i < casts.Windups.Count; i++)
                if (casts.Windups[i].SourceId == entityId) return -0.45f;
            return 0f;
        }

        // SPEC section 36: up on tick 6, once around until 24, down on 36. Height is only a picture.
        private static (float Height, float Spin) Kick(CastBook casts, int entityId, double now)
        {
            const double up = 6, around = 24, down = 36;
            for (int i = 0; i < casts.Casts.Count; i++)
            {
                var cast = casts.Casts[i];
                if (cast.SourceId != entityId || cast.Slot != AbilitySlot.R) continue;
                double tick = casts.TimeOf(cast, now) - cast.StartTick;
                if (tick < up || tick > down) return (0f, 0f);
                float height = 1.4f * Mathf.Sin((float)((tick - up) / (down - up) * Math.PI));
                return (height, 360f * Mathf.Clamp01((float)((tick - up) / (around - up))));
            }
            return (0f, 0f);
        }

        private void DrawFists(CastShow cast, in HeroPose hero, double now)
        {
            StrikeDef first = CastBook.Kit.Q.Strikes.Value, last = CastBook.Kit.Q.Finisher.Value;
            bool isLast = cast.Releases >= first.Count;
            // The longer cross is announced as soon as the blows before it are out.
            float reach = (isLast ? last.RangeMm : first.RangeMm) / 1000f;
            float flash = cast.Releases == 0 ? 0f : 1f - Mathf.Clamp01((float)(now - cast.LastReleaseTick) / PunchTicks);
            Glow(cone, hero.Position, cast.Facing, reach, reach, Palette.Faint(Light(hero.Team), 0.25f + 0.5f * flash));
        }

        private void DrawGuard(CastShow cast, in HeroPose hero, double now)
        {
            double tick = now - cast.StartTick;
            int window = CastBook.Kit.W.Guard.Value.WindowTicks;
            // Bright for exactly as long as it blocks, then almost gone.
            Glow(guard, hero.Position, cast.Facing, 1f, 1f, Palette.Faint(Palette.Gold, tick < window ? 0.95f : 0.2f));
        }

        private void DrawDash(CastShow cast, in HeroPose hero, double shown, double now)
        {
            if (shown < cast.StartTick) return;
            if (!trails.TryGetValue(cast.CastId, out Trail trail)) trails.Add(cast.CastId, trail = new Trail { From = hero.Position, To = hero.Position });
            // Only the way it really went: a wall may have stopped it.
            if (shown <= cast.StartTick + CastBook.Kit.E.Dash.Value.Ticks) trail.To = hero.Position;
            MapPoint way = trail.To - trail.From;
            float left = (float)((cast.EndTick - now) / CastBook.ShownTicks(AbilitySlot.E));
            if (way.Length > 0.05f) Glow(strip, trail.From, way.Normalized(), 0.8f, way.Length, Palette.Faint(Light(hero.Team), 0.3f + 0.5f * left));
        }

        private void DrawKick(CastShow cast, in HeroPose hero, CastBook casts)
        {
            if (cast.Releases > 0) return;
            float width = CastBook.Kit.R.Shot.Value.WidthMm / 1000f;
            Glow(strip, hero.Position, cast.Facing, width, casts.FreeWay(hero.Position, cast.Facing), Palette.Faint(Palette.Fire, 0.3f));
        }

        private void DrawDragon(ShotShow shot, double now)
        {
            const int parts = 7;
            const float gap = 0.75f;
            float radius = CastBook.Kit.R.Shot.Value.WidthMm / 2000f;
            MapPoint head = shot.PositionAt(Math.Min(now, shot.EndTick));
            float flown = (head - shot.Origin).Length;
            var side = new MapPoint(-shot.Facing.Y, shot.Facing.X);
            for (int part = 0; part < parts && part * gap <= flown; part++)
            {
                float size = radius * (1f - 0.11f * part);
                float sway = part == 0 ? 0f : 0.35f * Mathf.Sin((float)now * 0.9f - part * 1.1f);
                MapPoint at = head - shot.Facing * (part * gap) + side * sway;
                Color color = Color.Lerp(Palette.Fire, Palette.Red, part / (float)parts);
                palette.DrawSolid(ball, Matrix4x4.TRS(At(at, 1.1f), Turn(shot.Facing), Vector3.one * size), color);
            }
            // Exactly as wide as what can hit.
            Glow(disc, head, shot.Facing, radius, radius, Palette.Faint(Palette.Gold, 0.5f));
        }

        private void Forget(CastBook casts)
        {
            if (trails.Count == 0) return;
            foreach (int id in new List<int>(trails.Keys))
            {
                bool isAlive = false;
                for (int i = 0; i < casts.Casts.Count; i++) isAlive |= casts.Casts[i].CastId == id;
                if (!isAlive) trails.Remove(id);
            }
        }

        private void Glow(Mesh mesh, MapPoint at, MapPoint facing, float width, float length, Color color) =>
            palette.DrawGlow(mesh, Matrix4x4.TRS(At(at, GlowHeight), Turn(facing), new Vector3(width, 1f, length)), color);

        private static Color Light(Team team) => Color.Lerp(Palette.Of(team), Color.white, 0.35f);

        private static Vector3 At(MapPoint map, float height) => new Vector3(map.X, height, map.Y);

        private static Quaternion Turn(MapPoint facing) => Quaternion.LookRotation(new Vector3(facing.X, 0f, facing.Y), Vector3.up);

        private static Mesh Ball()
        {
            const int steps = 10;
            var line = new (float, float)[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                double angle = Math.PI * i / steps;
                line[i] = ((float)Math.Sin(angle), (float)-Math.Cos(angle));
            }
            return new ShapeMesh().Turned(16, line).ToMesh("Ball");
        }
    }
}
