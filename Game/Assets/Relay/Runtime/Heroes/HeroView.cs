using System;
using System.Collections.Generic;
using Relay.Client;
using Relay.Protocol;
using Relay.Sim;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>
    /// The heroes that have a body of their own, which so far is Jinwoo alone, with all their fire. What they do is worked out by
    /// <see cref="HeroStage"/> and <see cref="HeroFire"/>. This only hands it to Unity.
    /// </summary>
    public sealed class HeroView
    {
        public const string Folder = "Heroes/Jinwoo/";

        // Everything see-through under the heroes comes after the ground and before their skin, so it never hides one. Unity draws opaque things up to 2500.
        public const int BelowQueue = 2300, GhostQueue = 2310, ShadeQueue = 2320, AuraQueue = 2321, SkinQueue = 2350, HairQueue = 2450, RimQueue = 2460, AboveQueue = 3100;
        private const int OwnParts = 2;
        private static readonly int GhostsEach = JinwooEffects.GhostsAt.Length;

        private static readonly int Picture = Shader.PropertyToID("_MainTex"), Mark = Shader.PropertyToID("_Mark"), Operation = Shader.PropertyToID("_Op");

        private readonly HeroBody body;
        private readonly Mesh mesh;
        private readonly Material below, above, shade, aura, rim;
        private readonly Material[] ghostSkins = new Material[GhostsEach];
        private readonly HeroFigure[] figures = new HeroFigure[WorldState.SeatCount];
        private readonly HeroFigure[] ghosts = new HeroFigure[WorldState.SeatCount * GhostsEach];
        private readonly int[] ghostOf = new int[WorldState.SeatCount * GhostsEach]; // the move that each one stands for
        private readonly BodyPose pose;

        /// <param name="parent">What all of it hangs on.</param>
        /// <param name="heroes">Who sits where.</param>
        /// <param name="hasBody">Usually <see cref="IsJinwoo"/>: there is no other body yet. Everybody else keeps his stand-in.</param>
        public HeroView(Transform parent, IReadOnlyList<HeroDef> heroes, Func<HeroDef, bool> hasBody)
        {
            body = new HeroBody(Resources.Load<TextAsset>(Folder + "body").bytes);
            var moves = new JinwooMoves(new HeroMoves(Resources.Load<TextAsset>(Folder + "moves").bytes, body), body);
            Stage = new HeroStage(body, moves, seat => hasBody(heroes[seat]));
            Fire = new HeroFire(Stage, body.Names.Length);
            pose = new BodyPose(body.Names.Length);
            mesh = body.ToMesh();

            var fire = new Material(Resources.Load<Shader>("RelayFire"));
            fire.SetTexture(Picture, Resources.Load<Texture2D>(Folder + "Effects"));
            below = new Material(fire) { renderQueue = BelowQueue };
            above = new Material(fire) { renderQueue = AboveQueue };
            UnityEngine.Object.Destroy(fire);
            var skin = Resources.Load<Material>(Folder + "Skin");
            var hair = Resources.Load<Material>(Folder + "Hair");
            shade = new Material(Resources.Load<Shader>("RelayAura")) { renderQueue = ShadeQueue };
            shade.SetFloat(Operation, (float)UnityEngine.Rendering.BlendOp.Min);
            aura = new Material(Resources.Load<Shader>("RelayAura")) { renderQueue = AuraQueue };
            rim = new Material(Resources.Load<Shader>("RelayRim")) { renderQueue = RimQueue };
            for (int i = 0; i < GhostsEach; i++)
            {
                ghostSkins[i] = new Material(Resources.Load<Shader>("RelayGhost")) { renderQueue = GhostQueue + i };
                ghostSkins[i].SetTexture(Picture, Resources.Load<Texture2D>(Folder + "Colour"));
                ghostSkins[i].SetFloat(Mark, i + 1);
            }

            var own = new[] { skin, hair, shade, aura, rim };
            for (int seat = 0; seat < figures.Length; seat++)
            {
                if (!Stage.Has(EntityIds.FirstHero + seat)) continue;
                figures[seat] = new HeroFigure("Jinwoo " + (seat + 1), parent, body, mesh, own, OwnParts, hasShadow: true);
                for (int i = 0; i < GhostsEach; i++)
                    ghosts[seat * GhostsEach + i] = new HeroFigure("Ghost " + (seat + 1), parent, body, mesh, new[] { ghostSkins[i], ghostSkins[i] }, 0, hasShadow: false);
            }
        }

        public HeroStage Stage { get; }
        public HeroFire Fire { get; }

        /// <summary>Both of his kits are the same man.</summary>
        public static bool IsJinwoo(HeroDef hero) => hero == JinwooKit.Hero || hero == JinwooKit.Practice;

        public HeroFigure Figure(int entityId) => figures[entityId - EntityIds.FirstHero];

        /// <summary>How many afterimages stand on the ground now.</summary>
        public int GhostCount
        {
            get
            {
                int count = 0;
                foreach (HeroFigure ghost in ghosts) count += ghost != null && ghost.IsShown ? 1 : 0;
                return count;
            }
        }

        /// <summary>Another match.</summary>
        public void Forget()
        {
            Stage.Forget();
            Fire.Forget();
            foreach (HeroFigure figure in figures) figure?.Hide();
            foreach (HeroFigure ghost in ghosts) ghost?.Hide();
        }

        public void Hear(CombatEventMessage happened) => Stage.Hear(happened);

        /// <summary>Call it every frame, after the events and when everybody has his place.</summary>
        public void Follow(DuelSession session, IReadOnlyList<HeroPose> poses, IReadOnlyList<UnitPose> units)
        {
            ClientState state = session.Client.State;
            Stage.ReadOwn(state.Newest, session.Client.HeroId);
            Stage.Follow(poses, units, session.Casts, session.Picture.Now, session.Clock.Shown);
            if (state.Result is FinishMessage result) Stage.Finish(result.Outcome == MatchOutcome.BlueWins ? Team.Blue : result.Outcome == MatchOutcome.RedWins ? Team.Red : (Team?)null);
        }

        public void Draw(CastBook casts)
        {
            Fire.Read(casts);
            for (int seat = 0; seat < figures.Length; seat++)
            {
                if (figures[seat] == null) continue;
                HeroActor actor = Stage.Actor(EntityIds.FirstHero + seat);
                if (actor.IsShown)
                {
                    float lean = actor.Lean(out MapPoint toward);
                    figures[seat].Show(actor.Bones(actor.Time, pose), actor.Pose.Position, actor.Facing, lean, toward);
                    figures[seat].Light(actor.Aura(), (float)(actor.Time / Simulation.TicksPerSecond % 1000));
                }
                else if (figures[seat].IsShown) figures[seat].Hide();
                DrawGhosts(seat, actor);
            }
            Fire.Below.Draw(below);
            Fire.Above.Draw(above);
        }

        // Images of himself on the way of the dash, as he stood there. They do not move, so each one is posed once.
        private void DrawGhosts(int seat, HeroActor actor)
        {
            Act dash = null;
            for (int age = 0; age < HeroActor.RecentCount && dash == null && actor.IsShown; age++)
                if (actor.Recent(age) is Act act && Stage.Moves.Of(act.Move).Def.Ghosts) dash = act;
            for (int i = 0; i < GhostsEach; i++)
            {
                int at = seat * GhostsEach + i;
                double start = dash == null ? 0 : dash.Start + JinwooEffects.GhostsAt[i];
                float part = dash == null ? -1f : (float)((actor.Time - start) / JinwooEffects.GhostsLife);
                if (part <= 0f || part >= 1f || start > dash.Cut)
                {
                    if (ghosts[at].IsShown) ghosts[at].Hide();
                    continue;
                }
                if (!ghosts[at].IsShown || ghostOf[at] != dash.Serial)
                {
                    ghostOf[at] = dash.Serial;
                    var (place, facing) = actor.At(start);
                    ghosts[at].Show(actor.Bones(start, pose), place, facing, 0f, default);
                }
                ghosts[at].Light(1f - part, 0f);
            }
        }

        public void Destroy()
        {
            foreach (HeroFigure figure in figures) figure?.Destroy();
            foreach (HeroFigure ghost in ghosts) ghost?.Destroy();
            foreach (Material material in new[] { below, above, shade, aura, rim }) UnityEngine.Object.Destroy(material);
            foreach (Material material in ghostSkins) UnityEngine.Object.Destroy(material);
            UnityEngine.Object.Destroy(mesh);
            Fire.Below.Destroy();
            Fire.Above.Destroy();
        }
    }
}
