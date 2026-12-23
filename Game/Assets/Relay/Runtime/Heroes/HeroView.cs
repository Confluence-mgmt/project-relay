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
        public const int BelowQueue = 2300, DragonQueue = 2305, GhostQueue = 2310, ShadeQueue = 2320, AuraQueue = 2321, SkinQueue = 2350, HairQueue = 2450, RimQueue = 2460, DragonOverQueue = 3050, AboveQueue = 3100;
        private const int OwnParts = 2;
        private static readonly int GhostsEach = JinwooEffects.GhostsAt.Length;

        private static readonly int Picture = Shader.PropertyToID("_MainTex"), Mark = Shader.PropertyToID("_Mark"), Operation = Shader.PropertyToID("_Op"),
            Flat = Shader.PropertyToID("_Flat"), Depth = Shader.PropertyToID("_Depth"), Once = Shader.PropertyToID("_Once"), Leave = Shader.PropertyToID("_Leave"), Middle = Shader.PropertyToID("_Middle"), Right = Shader.PropertyToID("_Right"),
            Up = Shader.PropertyToID("_Up"), HeadPlace = Shader.PropertyToID("_HeadPlace"), HeadRight = Shader.PropertyToID("_HeadRight"), HeadUp = Shader.PropertyToID("_HeadUp"),
            Grown = Shader.PropertyToID("_Grown"), Strength = Shader.PropertyToID("_Strength");

        private readonly HeroBody body;
        private readonly Transform parent;
        private readonly Func<HeroDef, bool> hasBody;
        private readonly Mesh mesh, ghostMesh;
        private readonly Material below, above;
        private readonly Material[] own, ghostSkins; // no ghosts without their shader
        private readonly Mesh dragonMesh; // null without its shader, as the next two
        private readonly Material dragonBelow, dragonAbove;
        private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        private IReadOnlyList<HeroDef> seated;
        private readonly HeroFigure[] figures = new HeroFigure[WorldState.SeatCount];
        private readonly HeroFigure[] ghosts = new HeroFigure[WorldState.SeatCount * GhostsEach];
        private readonly int[] ghostOf = new int[WorldState.SeatCount * GhostsEach]; // the move that each one stands for
        private readonly BodyPose pose;

        /// <summary>
        /// Throws when something is missing that he cannot be shown without. Then nobody has a body, and the plain shapes show everybody. The light
        /// around him and his images are left out alone. Either way an error is in the log.
        /// </summary>
        /// <param name="parent">What all of it hangs on.</param>
        /// <param name="hasBody">Usually <see cref="IsJinwoo"/>: there is no other body yet. Everybody else keeps his stand-in.</param>
        public HeroView(Transform parent, Func<HeroDef, bool> hasBody)
        {
            this.parent = parent;
            this.hasBody = hasBody;
            body = new HeroBody(Need<TextAsset>(Folder + "body").bytes);
            var moves = new JinwooMoves(new HeroMoves(Need<TextAsset>(Folder + "moves").bytes, body), body);
            Stage = new HeroStage(body, moves, _ => false);
            var beast = new DragonBody(Need<TextAsset>(Folder + "dragon").bytes);
            Fire = new HeroFire(Stage, body.Names.Length, beast.Length);
            pose = new BodyPose(body.Names.Length);

            // What cannot be done without comes first, so that nothing is left behind when it fails.
            var skin = Need<Material>(Folder + "Skin");
            var hair = Need<Material>(Folder + "Hair");
            if (!skin.shader.isSupported || !hair.shader.isSupported) throw new InvalidOperationException("The shader of his skin does not work here.");
            Shader fire = Working("RelayFire") ?? throw new InvalidOperationException("Without his fire nobody would see what he does.");
            var pictures = Need<Texture2D>(Folder + "Effects");
            Shader light = Working("RelayAura"), edge = Working("RelayRim"), image = Working("RelayGhost");
            var colours = Need<Texture2D>(Folder + "Colour");

            below = new Material(fire) { renderQueue = BelowQueue };
            above = new Material(fire) { renderQueue = AboveQueue };
            below.SetTexture(Picture, pictures);
            above.SetTexture(Picture, pictures);
            bool hasLight = light != null && edge != null;
            mesh = body.ToMesh(hasLight);
            // Unity's editor puts every solid material of URP back to 2000, whatever its file says. Then his own fire would lie over him. So the game
            // draws with copies of its own.
            skin = new Material(skin) { renderQueue = SkinQueue };
            hair = new Material(hair) { renderQueue = HairQueue };
            own = new[] { skin, hair };
            if (hasLight)
            {
                Material shade = new Material(light) { renderQueue = ShadeQueue }, aura = new Material(light) { renderQueue = AuraQueue };
                shade.SetFloat(Operation, (float)UnityEngine.Rendering.BlendOp.Min);
                aura.SetFloat(Operation, (float)UnityEngine.Rendering.BlendOp.Max);
                own = new[] { skin, hair, shade, aura, new Material(edge) { renderQueue = RimQueue } };
            }
            Shader scales = Working("RelayDragon");
            Fire.HasDragon = scales != null;
            if (scales != null)
            {
                dragonMesh = beast.ToMesh();
                dragonBelow = new Material(scales) { renderQueue = DragonQueue };
                dragonAbove = new Material(scales) { renderQueue = DragonOverQueue };
                dragonAbove.SetFloat(Flat, 0f);
                dragonAbove.SetFloat(Depth, 0f);
                dragonAbove.SetFloat(Once, (float)UnityEngine.Rendering.CompareFunction.NotEqual);
                dragonAbove.SetFloat(Leave, (float)UnityEngine.Rendering.StencilOp.Replace);
            }
            if (image == null) return;
            ghostSkins = new Material[GhostsEach];
            for (int i = 0; i < GhostsEach; i++)
            {
                ghostSkins[i] = new Material(image) { renderQueue = GhostQueue + i };
                ghostSkins[i].SetTexture(Picture, colours);
                ghostSkins[i].SetFloat(Mark, i + 1);
            }
            ghostMesh = body.ToMesh(false);
        }

        private static T Need<T>(string name) where T : UnityEngine.Object
        {
            T found = Resources.Load<T>(name);
            return found != null ? found : throw new InvalidOperationException($"{name} is not in this build.");
        }

        // Null when it is missing or does not compile. Unity would draw pink with it, or nothing.
        private static Shader Working(string name)
        {
            Shader shader = Resources.Load<Shader>(name);
            if (shader != null && shader.isSupported) return shader;
            Debug.LogError($"The shader {name} does not work here, so what it draws is left out.");
            return null;
        }

        // Who plays whom is only known after the join, and every match has its own.
        private void Seat(IReadOnlyList<HeroDef> heroes)
        {
            seated = heroes;
            Stage.Seat(seat => heroes != null && hasBody(heroes[seat]));
            Fire.Forget();
            for (int seat = 0; seat < figures.Length; seat++)
            {
                if (!Stage.Has(EntityIds.FirstHero + seat))
                {
                    figures[seat]?.Hide();
                    for (int i = 0; i < GhostsEach; i++) ghosts[seat * GhostsEach + i]?.Hide();
                    continue;
                }
                if (figures[seat] != null) continue;
                figures[seat] = new HeroFigure("Jinwoo " + (seat + 1), parent, body, mesh, own, OwnParts, hasShadow: true);
                for (int i = 0; i < GhostsEach && ghostSkins != null; i++)
                    ghosts[seat * GhostsEach + i] = new HeroFigure("Ghost " + (seat + 1), parent, body, ghostMesh, new[] { ghostSkins[i], ghostSkins[i] }, 0, hasShadow: false);
            }
        }

        public HeroStage Stage { get; }
        public HeroFire Fire { get; }

        /// <summary>Both of his kits are the same man.</summary>
        public static bool IsJinwoo(HeroDef hero) => HeroKinds.Of(hero) == HeroKind.Jinwoo;

        public HeroFigure Figure(int entityId) => figures[entityId - EntityIds.FirstHero];

        /// <summary>One of the images of this hero's last dash. Null without them.</summary>
        public HeroFigure Ghost(int entityId, int number) => ghosts[(entityId - EntityIds.FirstHero) * GhostsEach + number];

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

        /// <summary>What he is drawn with: skin, hair, and the light around him and on him.</summary>
        public IReadOnlyList<Material> Materials => own;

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
            if (!ReferenceEquals(seated, session.Client.Heroes)) Seat(session.Client.Heroes);
            Stage.Follow(poses, units, session.Casts, session.Picture.Now, session.Clock.Shown);
            Stage.ReadOwn(state.Newest, session.Client.HeroId);
            if (state.Result is FinishMessage result) Stage.Finish(result.Outcome == MatchOutcome.BlueWins ? Team.Blue : result.Outcome == MatchOutcome.RedWins ? Team.Red : (Team?)null);
        }

        public void Draw(CastBook casts)
        {
            Fire.Read(casts);
            for (int seat = 0; seat < figures.Length; seat++)
            {
                HeroActor actor = Stage.Actor(EntityIds.FirstHero + seat);
                if (actor == null) continue;
                if (actor.IsShown)
                {
                    float lean = actor.Lean(out MapPoint toward);
                    figures[seat].Show(actor.Bones(actor.Time, pose), actor.Pose.Position, actor.Facing, lean, toward);
                    figures[seat].Light(actor.Aura(), (float)(actor.Time / Simulation.TicksPerSecond % 1000));
                }
                else if (figures[seat].IsShown) figures[seat].Hide();
                DrawGhosts(seat, actor);
            }
            for (int seat = 0; seat < figures.Length && dragonMesh != null; seat++)
                if (Fire.DragonOf(seat).IsShown) DrawDragon(Fire.DragonOf(seat));
            Fire.Below.Draw(below);
            Fire.Above.Draw(above);
        }

        private void DrawDragon(DragonShape shape)
        {
            block.SetVectorArray(Middle, shape.Middle);
            block.SetVectorArray(Right, shape.Right);
            block.SetVectorArray(Up, shape.Up);
            block.SetVector(HeadPlace, Four(shape.HeadPlace));
            block.SetVector(HeadRight, Four(shape.HeadRight));
            block.SetVector(HeadUp, Four(shape.HeadUp));
            block.SetFloat(Grown, shape.Grown);
            // Unity takes what is in the block with each call.
            block.SetFloat(Strength, shape.Strength);
            Graphics.RenderMesh(new RenderParams(dragonBelow) { matProps = block }, dragonMesh, 0, Matrix4x4.TRS(default, new Quaternion(0f, 0f, 0f, 1f), Vector3.one));
            block.SetFloat(Strength, shape.Cover);
            Graphics.RenderMesh(new RenderParams(dragonAbove) { matProps = block }, dragonMesh, 0, Matrix4x4.TRS(default, new Quaternion(0f, 0f, 0f, 1f), Vector3.one));
        }

        private static Vector4 Four(Vector3 a) => new Vector4(a.x, a.y, a.z, 0f);

        // Images of himself on the way of the dash, as he stood there. They do not move, so each one is posed once.
        private void DrawGhosts(int seat, HeroActor actor)
        {
            if (ghostSkins == null) return;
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
            UnityEngine.Object.Destroy(below);
            UnityEngine.Object.Destroy(above);
            foreach (Material material in own) UnityEngine.Object.Destroy(material);
            for (int i = 0; ghostSkins != null && i < GhostsEach; i++) UnityEngine.Object.Destroy(ghostSkins[i]);
            UnityEngine.Object.Destroy(mesh);
            if (dragonMesh != null)
            {
                UnityEngine.Object.Destroy(dragonMesh);
                UnityEngine.Object.Destroy(dragonBelow);
                UnityEngine.Object.Destroy(dragonAbove);
            }
            if (ghostMesh != null) UnityEngine.Object.Destroy(ghostMesh);
            Fire.Below.Destroy();
            Fire.Above.Destroy();
        }
    }
}
