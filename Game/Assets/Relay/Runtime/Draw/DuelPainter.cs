using System;
using System.Collections.Generic;
using Relay.Protocol;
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
        private const int HitFlashTicks = 4, PunchTicks = StandIn.PunchTicks;

        private readonly Palette palette;

        private readonly Mesh ball = Ball();
        private readonly Mesh roundRing = new ShapeMesh().Arc(0.72f, 0.92f, 180f, 32).ToMesh("Blue Ring");
        private readonly Mesh squareRing = new ShapeMesh().Arc(0.8f, 1.1f, 180f, 4).ToMesh("Red Ring");
        private readonly Mesh ownRing = new ShapeMesh().Arc(1.16f, 1.26f, 180f, 40).ToMesh("Own Ring");
        private readonly Mesh thinRing = new ShapeMesh().Arc(0.8f, 1f, 180f, 32).ToMesh("Mark");
        private readonly Mesh disc = new ShapeMesh().Arc(0f, 1f, 180f, 32).ToMesh("Disc");
        private readonly Mesh strip = new ShapeMesh().Strip().ToMesh("Strip");
        private readonly Mesh stripEdge = new ShapeMesh().Strip().ToMesh("Strip Edge");
        private readonly Mesh stripEnd = new ShapeMesh().Arc(0.88f, 1f, 90f, 20).ToMesh("Strip End");
        // By half their angle in degrees, which is not the same for every hero.
        private readonly Dictionary<int, Mesh> cones = new Dictionary<int, Mesh>(), guards = new Dictionary<int, Mesh>(), askedGuards = new Dictionary<int, Mesh>(), chevrons = new Dictionary<int, Mesh>();

        private readonly StandIn[] standIns = new StandIn[Enum.GetValues(typeof(HeroKind)).Length + 1]; // by the number of the hero

        private readonly Dictionary<int, Trail> trails = new Dictionary<int, Trail>();
        private readonly List<int> trailed = new List<int>(); // their keys, while some are taken out

        private sealed class Trail
        {
            public MapPoint From, To;
        }

        public DuelPainter(Palette palette)
        {
            this.palette = palette;
            for (int kind = 1; kind < standIns.Length; kind++) standIns[kind] = new StandIn(palette, (HeroKind)kind);
        }

        /// <param name="bodies">Who has a body of his own. Of him only the rings are drawn here. Null: nobody has.</param>
        public void DrawHeroes(IReadOnlyList<HeroPose> poses, CastBook casts, double now, int ownId, HeroStage bodies = null)
        {
            for (int i = 0; i < poses.Count; i++)
            {
                // The rings are for everybody.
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
                float length = casts.KitOf(windup.SourceId).Basic.RangeMm / 1000f * done;
                Glow(strip, hero.Position, hero.Facing, 0.4f, length, Palette.Faint(Light(hero.Team), 0.55f));
            }
            for (int i = 0; i < casts.Casts.Count; i++)
            {
                var cast = casts.Casts[i];
                if (IsReal(cast.SourceId) && cast.Slot != AbilitySlot.R || !Interpolation.TryFind(poses, cast.SourceId, out var hero)) continue;
                double time = casts.TimeOf(cast, now);
                AbilityDef ability = casts.KitOf(cast.SourceId).Ability(cast.Slot);
                if (ability == null) continue;
                switch (cast.Slot)
                {
                    case AbilitySlot.Q when ability.Strikes.HasValue: DrawFists(cast, ability, hero, time); break;
                    case AbilitySlot.W when ability.Guard.HasValue: DrawGuard(cast, ability, hero, time); break;
                    // The own hero is not drawn in the past.
                    case AbilitySlot.E when ability.Dash.HasValue: DrawDash(cast, ability, hero, cast.IsOwn ? time : shown, time); break;
                    default: DrawAim(cast, ability, hero, casts); break;
                }
            }
            for (int i = 0; i < casts.Shots.Count; i++)
                if (bodies == null || !bodies.HasDragon(casts.Shots[i].SourceId)) DrawShot(casts.Shots[i], now);
            Forget(casts);

            bool IsReal(int id) => bodies != null && bodies.Has(id);
        }

        /// <summary>
        /// What lies on the ground: the strip on which an afterimage will strike, with chevrons that point the way it will take, brighter the sooner it comes. That of an enemy is red with a
        /// hard edge, for no guard stops it. Our own is thin and pale (ruling R134). And a diamond, split in the middle, around whoever is marked.
        /// </summary>
        /// <param name="mine">The team of whoever looks.</param>
        /// <param name="strips">Of the newest snapshot: it already holds only what the player sees.</param>
        public void DrawGround(Team mine, IReadOnlyList<StripSnapshot> strips, IReadOnlyList<HeroPose> poses, CastBook casts, double now)
        {
            const float gap = 1.2f, warnTicks = 17f, edge = 0.09f;
            for (int i = 0; i < strips.Count; i++)
            {
                MapPoint from = MapPoint.From(strips[i].From), to = MapPoint.From(strips[i].To), way = to - from;
                float half = strips[i].WidthMm / 2000f, near = 1f - Mathf.Clamp01((float)(strips[i].LandTick - now) / warnTicks);
                bool isDanger = strips[i].Team != mine;
                Color color = isDanger ? Palette.Faint(Palette.Danger, 0.2f + 0.35f * near) : Palette.Faint(Light(strips[i].Team), 0.12f + 0.1f * near);
                MapPoint line = way.Length > 0.01f ? way.Normalized() : new MapPoint(0f, 1f);
                // As long and as round as what can hit.
                Glow(strip, from, line, 2f * half, way.Length, color);
                Glow(disc, from, line, half, half, color);
                Glow(disc, to, line, half, half, color);
                for (float at = 0f; at <= way.Length; at += gap) Glow(Arc(chevrons, 45, 0.55f, 0.7f, "Chevron"), from + line * at, line, half, half, Palette.Faint(Palette.Pale, isDanger ? 0.8f : 0.4f));
                if (!isDanger) continue;
                var side = new MapPoint(line.Y, -line.X);
                Color hard = Palette.Faint(Palette.Danger, 0.95f);
                for (int s = -1; s <= 1; s += 2) Glow(stripEdge, from + side * (s * (half - edge / 2f)), line, edge, way.Length, hard);
                Glow(stripEnd, from, line * -1f, half, half, hard);
                Glow(stripEnd, to, line, half, half, hard);
            }
            for (int i = 0; i < casts.Marks.Count; i++)
            {
                if (!Interpolation.TryFind(poses, casts.Marks[i].TargetId, out var hero) || !hero.IsAlive) continue;
                Glow(squareRing, hero.Position, new MapPoint(1f, 1f).Normalized(), 1.35f, 1.35f, Palette.Faint(Palette.Red, 0.9f));
                Glow(strip, hero.Position + new MapPoint(0f, -1.2f), new MapPoint(0f, 1f), 0.08f, 2.4f, Palette.Faint(Palette.Red, 0.9f));
            }
        }

        /// <summary>
        /// A guard that was asked for. Thin and pale, nothing like a real one, which is gold and comes only when the server says so.
        /// </summary>
        public void DrawAskedGuard(in HeroPose hero, HeroDef kit, MapPoint cursor)
        {
            MapPoint way = cursor - hero.Position;
            Mesh askedGuard = Arc(askedGuards, kit.W.Guard.Value.HalfAngleDegrees, 1.42f, 1.5f, "Asked Guard");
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

            standIns[(int)HeroKit.KindOf(casts.KitOf(hero.EntityId))].Draw(hero, casts, now, color);
        }

        // Friend or foe, who I am, and where he looks. His fire is red on both sides, so it never tells.
        private void DrawRings(in HeroPose hero, bool isOwn)
        {
            var north = new MapPoint(0f, 1f);
            Glow(hero.Team == Team.Blue ? roundRing : squareRing, hero.Position, north, 1f, 1f, Palette.Faint(Palette.Of(hero.Team), 0.9f));
            if (isOwn) Glow(ownRing, hero.Position, north, 1f, 1f, Palette.Faint(Color.white, 0.9f));
            Glow(strip, hero.Position + hero.Facing * 1f, hero.Facing, 0.18f, 0.7f, Palette.Faint(Palette.Pale, 0.9f));
        }

        private void DrawFists(CastShow cast, AbilityDef ability, in HeroPose hero, double now)
        {
            StrikeDef first = ability.Strikes.Value, last = ability.Finisher ?? first;
            bool isLast = cast.Releases >= first.Count;
            // The longer cross is announced as soon as the blows before it are out.
            float reach = (isLast ? last.RangeMm : first.RangeMm) / 1000f;
            float flash = cast.Releases == 0 ? 0f : 1f - Mathf.Clamp01((float)(now - cast.LastReleaseTick) / PunchTicks);
            Mesh cone = Arc(cones, first.HalfAngleDegrees, 0f, 1f, "Cone");
            Glow(cone, hero.Position, cast.Facing, reach, reach, Palette.Faint(Light(hero.Team), 0.25f + 0.5f * flash));
        }

        private void DrawGuard(CastShow cast, AbilityDef ability, in HeroPose hero, double now)
        {
            double tick = now - cast.StartTick;
            GuardDef guard = ability.Guard.Value;
            Mesh shield = Arc(guards, guard.HalfAngleDegrees, 0.95f, 1.5f, "Guard");
            // Bright for exactly as long as it is up, then almost gone.
            Glow(shield, hero.Position, cast.Facing, 1f, 1f, Palette.Faint(Palette.Gold, tick < guard.WindowTicks ? 0.95f : 0.2f));
        }

        private void DrawDash(CastShow cast, AbilityDef ability, in HeroPose hero, double shown, double now)
        {
            if (shown < cast.StartTick) return;
            if (!trails.TryGetValue(cast.CastId, out Trail trail)) trails.Add(cast.CastId, trail = new Trail { From = hero.Position, To = hero.Position });
            // Only the way it really went: a wall may have stopped it.
            if (shown <= cast.StartTick + ability.Dash.Value.FirstTick + ability.Dash.Value.Ticks) trail.To = hero.Position;
            MapPoint way = trail.To - trail.From;
            float left = (float)((cast.EndTick - now) / (cast.EndTick - cast.StartTick));
            if (way.Length > 0.05f) Glow(strip, trail.From, way.Normalized(), 0.8f, way.Length, Palette.Faint(Light(hero.Team), 0.3f + 0.5f * left));
        }

        private void DrawAim(CastShow cast, AbilityDef ability, in HeroPose hero, CastBook casts)
        {
            // Everybody sees where a shot will go.
            if (cast.Releases > 0 || !(ability.Shot is ShotDef shot)) return;
            float width = shot.WidthMm / 1000f;
            Glow(strip, hero.Position, cast.Facing, width, casts.FreeWay(hero.Position, cast.Facing, shot.RangeMm), Palette.Faint(Palette.Fire, 0.3f));
        }

        private void DrawShot(ShotShow shot, double now)
        {
            if (shot.Hero == HeroKind.Jinwoo)
            {
                DrawDragon(shot, now);
                return;
            }
            // An arrow of light, exactly as wide as what can hit.
            const float tail = 2.2f;
            float width = shot.Def.WidthMm / 1000f;
            MapPoint head = shot.PositionAt(Math.Min(now, shot.EndTick));
            float length = Mathf.Min(tail, (head - shot.Origin).Length);
            Glow(strip, head - shot.Facing * length, shot.Facing, width * 0.45f, length, Palette.Faint(Palette.Gold, 0.7f));
            Glow(disc, head, shot.Facing, width / 2f, width / 2f, Palette.Faint(Palette.Gold, 0.85f));
        }

        private void DrawDragon(ShotShow shot, double now)
        {
            const int parts = 7;
            const float gap = 0.75f;
            float radius = shot.Def.WidthMm / 2000f;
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
            trailed.Clear();
            foreach (int id in trails.Keys) trailed.Add(id);
            foreach (int id in trailed)
            {
                bool isAlive = false;
                for (int i = 0; i < casts.Casts.Count; i++) isAlive |= casts.Casts[i].CastId == id;
                if (!isAlive) trails.Remove(id);
            }
        }

        private static Mesh Arc(Dictionary<int, Mesh> made, int halfAngle, float inner, float outer, string name)
        {
            if (!made.TryGetValue(halfAngle, out Mesh mesh)) made.Add(halfAngle, mesh = new ShapeMesh().Arc(inner, outer, halfAngle, name == "Cone" ? 16 : 20).ToMesh(name));
            return mesh;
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
