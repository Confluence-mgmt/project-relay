using Relay.Protocol;
using Relay.Sim;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>
    /// The Smith in the middle of the map, of plain shapes until he has a body of his own (ruling R49), and all that one has to see of him on the ground:
    /// his line, his seals, what a block throws back, and who claims him.
    /// <para>What can hurt me always has two bright edges and fills up until it hits. What cannot has none. A blue claim is a whole arc and a red one is
    /// broken into pieces, so nobody has to go by colour alone.</para>
    /// </summary>
    public sealed class SmithPainter
    {
        private const float OnGround = 0.06f, SealHeight = 4.9f, SealSize = 0.62f, NearCamera = 6f;
        private const int ArcParts = 48, Chevrons = 5;
        private static readonly Color Danger = new Color(1f, 0.3f, 0.15f), Iron = new Color(0.47f, 0.5f, 0.57f), Skin = new Color(0.52f, 0.36f, 0.28f), Ember = new Color(1f, 0.62f, 0.2f),
            Seal = new Color(1f, 0.82f, 0.35f), Dead = new Color(0.45f, 0.45f, 0.48f);

        private static readonly Quaternion ToTheCamera = Quaternion.Euler(CameraFraming.PitchDegrees - 90f, 0f, 0f);

        private readonly Palette palette;

        // He looks toward +Z.
        private readonly Mesh standing = new ShapeMesh()
            .Box(new Vector3(-0.75f, 0f, -0.3f), new Vector3(-0.2f, 1.1f, 0.3f)).Box(new Vector3(0.2f, 0f, -0.3f), new Vector3(0.75f, 1.1f, 0.3f))
            .Box(new Vector3(-0.85f, 1.1f, -0.45f), new Vector3(0.85f, 2.3f, 0.45f)).Box(new Vector3(-1.35f, 2.05f, -0.5f), new Vector3(1.35f, 2.65f, 0.5f)).ToMesh("Smith");
        private readonly Mesh kneeling = new ShapeMesh()
            .Box(new Vector3(-0.8f, 0f, -0.9f), new Vector3(-0.2f, 0.5f, 0.4f)).Box(new Vector3(0.2f, 0f, -0.3f), new Vector3(0.8f, 0.75f, 0.75f))
            .Box(new Vector3(-0.8f, 0.5f, -0.45f), new Vector3(0.8f, 1.35f, 0.5f)).Box(new Vector3(-1.25f, 1.15f, -0.3f), new Vector3(1.25f, 1.65f, 0.65f)).ToMesh("Smith Kneeling");
        private readonly Mesh head = new ShapeMesh().Box(new Vector3(-0.32f, 0f, -0.3f), new Vector3(0.32f, 0.6f, 0.34f)).ToMesh("Smith Head");
        private readonly Mesh apron = new ShapeMesh().Box(new Vector3(-0.5f, 0.5f, 0.45f), new Vector3(0.5f, 2f, 0.55f)).ToMesh("Smith Apron");

        // It hangs from his shoulders at the origin, the head far in front of him.
        private readonly Mesh hammer = new ShapeMesh().Box(new Vector3(-0.1f, -0.1f, 0f), new Vector3(0.1f, 0.1f, 2.1f)).Box(new Vector3(-0.75f, -0.42f, 1.8f), new Vector3(0.75f, 0.42f, 2.6f)).ToMesh("Hammer");

        private readonly Mesh whole = new ShapeMesh().Arc(0f, 1f, 180f, 4).ToMesh("Seal");
        private readonly Mesh half = new ShapeMesh().Arc(0f, 1f, 90f, 2).ToMesh("Broken Seal");
        private readonly Mesh strip = new ShapeMesh().Strip().ToMesh("Smith Line");
        private readonly Mesh fill = new ShapeMesh().Strip().ToMesh("Smith Line Fill");
        private readonly Mesh edge = new ShapeMesh().Strip().ToMesh("Danger Edge");
        private readonly Mesh wave = new ShapeMesh().Strip().ToMesh("Smith Wave");
        private readonly Mesh front = new ShapeMesh().Arc(0f, 1f, 90f, 12).ToMesh("Wave Front");
        private readonly Mesh chevron = Chevron();
        private readonly Mesh reach = new ShapeMesh().Arc(0.965f, 1f, 180f, 64).ToMesh("Claim Reach");
        private readonly Mesh piece = new ShapeMesh().Arc(0.9f, 1f, 180f / ArcParts + 0.4f, 2).ToMesh("Blue Claim");
        private readonly Mesh shortPiece = new ShapeMesh().Arc(0.86f, 1.02f, 180f / ArcParts, 1).ToMesh("Red Claim");
        private readonly Mesh tie = new ShapeMesh().Strip().ToMesh("Claim Tie");

        public SmithPainter(Palette palette) => this.palette = palette;

        /// <param name="mine">Of the player.</param>
        /// <param name="heroes">Who claims him is tied to him. One whom the player does not see is not.</param>
        public void Draw(SmithShow smith, System.Collections.Generic.IReadOnlyList<HeroPose> heroes, double now, Team mine, System.Func<MapPoint, MapPoint, int, float> freeWay)
        {
            if (smith.IsHere)
            {
                DrawBody(smith);
                if (!smith.IsKneeling) DrawSeals(smith);
                if (smith.Aim is MapPoint aim) DrawLine(aim, smith, freeWay(default, aim, SmithWaves.Strike.RangeMm));
                if (smith.IsKneeling) DrawClaims(smith, heroes, now);
            }
            if (smith.Now?.Return is SmithReturnSnapshot back) DrawReturn(back, now, mine, freeWay);
            if (smith.Strike is SmithWave strike) DrawWave(strike, now, Danger, true);
            if (smith.Return is SmithWave thrown) DrawWave(thrown, now, Color.Lerp(Palette.Of(thrown.Team ?? mine), Color.white, 0.25f), thrown.Team != mine);
        }

        private void DrawBody(SmithShow smith)
        {
            Quaternion turn = Turn(smith.Looks);
            Vector3 ahead = turn * new Vector3(0f, 0f, 1f);
            bool isDown = smith.IsKneeling;
            palette.DrawSolid(isDown ? kneeling : standing, Matrix4x4.TRS(default, turn, Vector3.one), Iron);
            palette.DrawSolid(head, Matrix4x4.TRS((isDown ? ahead * 0.55f : ahead * 0.1f) + new Vector3(0f, isDown ? 1.45f : 2.65f, 0f), isDown ? turn * Quaternion.Euler(35f, 0f, 0f) : turn, Vector3.one), Skin);
            if (!isDown) palette.DrawSolid(apron, Matrix4x4.TRS(default, turn, Vector3.one), Ember);
            // Down on the ground beside him, up over his head while he winds up, and then down on the line.
            float angle = isDown ? 0f : smith.Aim != null ? -20f - 100f * smith.Windup : smith.Slam > 0f ? 38f : 32f;
            Vector3 hand = isDown ? turn * new Vector3(1.5f, 0.45f, 0f) : new Vector3(0f, 2.3f, 0f) + ahead * 0.4f;
            palette.DrawSolid(hammer, Matrix4x4.TRS(hand, turn * Quaternion.Euler(angle, 0f, 0f), Vector3.one), Color.Lerp(Iron, Ember, smith.Aim != null ? 0.35f + 0.65f * smith.Windup : 0.35f * smith.Slam));
        }

        // Two over his head, nearer to the camera than his hammer, so nothing hides them. None is left when he kneels. A whole one is one bright square on its corner, a broken one two grey halves apart.
        private void DrawSeals(SmithShow smith)
        {
            for (int i = 0; i < SmithState.Seals; i++)
            {
                var place = new Vector3((i - (SmithState.Seals - 1) / 2f) * 1.6f, SealHeight, 0f) + ToTheCamera * new Vector3(0f, NearCamera, 0f);
                if (i >= smith.Now.BrokenSeals)
                {
                    palette.DrawGlow(whole, Matrix4x4.TRS(place, ToTheCamera, new Vector3(SealSize * 1.25f, 1f, SealSize * 1.25f)), new Color(0f, 0f, 0f, 0.8f));
                    palette.DrawGlow(whole, Matrix4x4.TRS(place + ToTheCamera * new Vector3(0f, 0.05f, 0f), ToTheCamera, new Vector3(SealSize, 1f, SealSize)), Seal);
                    continue;
                }
                for (int side = -1; side <= 1; side += 2)
                    palette.DrawGlow(half, Matrix4x4.TRS(place + ToTheCamera * new Vector3(side * 0.16f, 0f, side * 0.1f), ToTheCamera * Quaternion.Euler(0f, side * 90f, 0f), new Vector3(SealSize * 0.8f, 1f, SealSize * 0.8f)), Palette.Faint(Dead, 0.9f));
            }
        }

        // As wide and as long as what will come. It fills up, and when it turns no more it is brighter and has arrows.
        private void DrawLine(MapPoint way, SmithShow smith, float length)
        {
            float wide = SmithWaves.Strike.WidthMm / 1000f;
            Lay(strip, default, way, wide, length, Palette.Faint(Danger, smith.IsLocked ? 0.38f : 0.2f));
            Lay(fill, default, way, wide, length * smith.Windup, Palette.Faint(Danger, smith.IsLocked ? 0.5f : 0.3f));
            Edges(default, way, wide, length, smith.IsLocked ? 1f : 0.55f);
            if (smith.IsLocked) Arrows(default, way, length, Color.white, 0f);
        }

        private void DrawReturn(in SmithReturnSnapshot back, double now, Team mine, System.Func<MapPoint, MapPoint, int, float> freeWay)
        {
            MapPoint from = MapPoint.From(back.Place), way = MapPoint.From(back.Direction).Normalized();
            Team team = LineUp.TeamOf(back.HeroId - EntityIds.FirstHero);
            float wide = SmithWaves.Return.WidthMm / 1000f, length = freeWay(from, way, SmithWaves.Return.RangeMm), done = Mathf.Clamp01(1f - (float)(back.LeaveTick - now) / SmithClock.ReturnTicks);
            Color color = Color.Lerp(Palette.Of(team), Color.white, 0.25f);
            Lay(strip, from, way, wide, length, Palette.Faint(color, 0.2f));
            Lay(fill, from, way, wide, length * done, Palette.Faint(color, 0.35f));
            Arrows(from, way, length, color, done);
            if (team != mine) Edges(from, way, wide, length, 1f);
        }

        private void DrawWave(in SmithWave one, double now, Color color, bool isDangerous)
        {
            float at = one.At(now), tail = Mathf.Min(at, 3f);
            MapPoint head = one.From + one.Way * at;
            Lay(wave, one.From + one.Way * (at - tail), one.Way, one.Wide, tail, Palette.Faint(color, 0.45f));
            palette.DrawGlow(front, Matrix4x4.TRS(At(head, OnGround + 0.02f), Turn(one.Way), new Vector3(one.Wide / 2f, 1f, 0.8f)), Palette.Faint(Color.Lerp(color, Color.white, 0.4f), 0.95f));
            if (isDangerous) Edges(one.From + one.Way * (at - tail), one.Way, one.Wide, tail, 1f);
        }

        // How near one has to stand, and for everybody who claims an arc that closes. The first one lies inside.
        private void DrawClaims(SmithShow smith, System.Collections.Generic.IReadOnlyList<HeroPose> heroes, double now)
        {
            float near = SmithState.ClaimReachMm / 1000f;
            palette.DrawGlow(reach, Matrix4x4.TRS(At(default, OnGround), Turn(new MapPoint(0f, 1f)), new Vector3(near, 1f, near)), Palette.Faint(Seal, 0.9f));
            for (int i = 0; i < smith.Now.Claims.Count; i++)
            {
                SmithClaimSnapshot claim = smith.Now.Claims[i];
                Team team = LineUp.TeamOf(claim.HeroId - EntityIds.FirstHero);
                Color color = Color.Lerp(Palette.Of(team), Color.white, 0.2f);
                int parts = (int)System.Math.Ceiling(SmithShow.Done(claim, now) * ArcParts);
                float size = near + 0.4f + 0.45f * i;
                for (int k = 0; k < parts; k++)
                {
                    // From the north, clockwise.
                    if (team == Team.Red && k % 3 == 2) continue;
                    palette.DrawGlow(team == Team.Blue ? piece : shortPiece, Matrix4x4.TRS(At(default, OnGround), Quaternion.Euler(0f, 360f * (k + 0.5f) / ArcParts, 0f), new Vector3(size, 1f, size)), Palette.Faint(color, 0.95f));
                }
                if (!Interpolation.TryFind(heroes, claim.HeroId, out HeroPose hero) || hero.Position.Length < 0.1f) continue;
                Lay(tie, default, hero.Position.Normalized(), 0.22f, hero.Position.Length, Palette.Faint(color, 0.8f));
            }
        }

        private void Edges(MapPoint from, MapPoint way, float wide, float length, float light)
        {
            var side = new MapPoint(way.Y, -way.X);
            for (int i = -1; i <= 1; i += 2) Lay(edge, from + side * (i * (wide / 2f - 0.06f)), way, 0.12f, length, Palette.Faint(Danger, light));
        }

        private void Arrows(MapPoint from, MapPoint way, float length, Color color, float done)
        {
            for (int i = 0; i < Chevrons; i++)
                palette.DrawGlow(chevron, Matrix4x4.TRS(At(from + way * (length * (i + 0.6f) / Chevrons), OnGround + 0.02f), Turn(way), Vector3.one), Palette.Faint(color, i < done * Chevrons || done == 0f ? 0.95f : 0.45f));
        }

        private void Lay(Mesh mesh, MapPoint from, MapPoint way, float width, float length, Color color)
        {
            if (length > 0.01f) palette.DrawGlow(mesh, Matrix4x4.TRS(At(from, OnGround), Turn(way), new Vector3(width, 1f, length)), color);
        }

        // Its point toward +Z, 1.3 m wide.
        private static Mesh Chevron() => new ShapeMesh().Bar(new Vector3(-0.65f, 0f, -0.45f), new Vector3(0f, 0f, 0.2f), 0.26f).Bar(new Vector3(0.65f, 0f, -0.45f), new Vector3(0f, 0f, 0.2f), 0.26f).ToMesh("Chevron");

        private static Vector3 At(MapPoint map, float height) => new Vector3(map.X, height, map.Y);

        private static Quaternion Turn(MapPoint way) => Quaternion.LookRotation(new Vector3(way.X, 0f, way.Y), Vector3.up);
    }
}
