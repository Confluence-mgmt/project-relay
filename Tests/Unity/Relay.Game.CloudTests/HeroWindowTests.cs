using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Relay.Client;
using Relay.Game.TestKit;
using Relay.Protocol;
using Relay.Sim;
using UnityEngine;
using UnityStandIns;

namespace Relay.Game.Tests
{
    /// <summary>Only in the cloud, as <see cref="WindowTests"/>: the window with Jinwoo's own body in it, what it hands to Unity and what that costs.</summary>
    public class HeroWindowTests
    {
        private const int Me = 1, Foe = 4;
        private DuelScreen screen;
        private FakeServer server;

        [SetUp]
        public void OpenGame()
        {
            Engine.Scenes["Boot"] = () =>
            {
                var camera = new GameObject("Main Camera");
                camera.AddComponent<Camera>();
                var boot = new GameObject("Boot").AddComponent<BootScene>();
                boot.View = camera.AddComponent<RelayCamera>();
                boot.Plain = new Material(new Shader());
            };
            UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Boot");
            Engine.Frame();
            screen = UnityEngine.Object.FindAnyObjectByType<DuelScreen>();
        }

        [TearDown]
        public void CloseGame()
        {
            Shader.Broken.Clear();
            Engine.Clear();
        }

        private void Join()
        {
            server = new FakeServer();
            screen.Join(() => server, 0);
            Engine.Frame();
            server.GiveSeat(0);
        }

        private void Stand(int tick)
        {
            server.Show(tick, FakeServer.Six(FakeServer.Hero(Me, 0, 0), FakeServer.Hero(Foe, 2_000, 0)));
            for (int i = 0; i < 4; i++) Engine.Frame();
        }

        /// <summary>Who plays whom comes with the seat. Until then the client only has a guess, and that is Jinwoo for everybody.</summary>
        [Test]
        public void Only_jinwoo_has_his_body()
        {
            for (int match = 0; match < 2; match++)
            {
                server = new FakeServer();
                screen.Join(() => server, 0);
                Engine.Frame();
                server.GiveSeat(0, match == 0 ? FakeServer.Three() : null);
                Stand(100);
                foreach (int id in Enumerable.Range(1, 6)) Assert.AreEqual(match == 1 || id == 1 || id == 4, Stage.Has(id), $"{id} in match {match}");
                Assert.AreEqual(match == 0 ? 2 : 0, Count("Braum Body"));
                Assert.AreEqual(match == 0 ? 2 : 0, Count("Kite Body"));
                Assert.AreEqual(0, Count("Body"));
                Assert.IsTrue(screen.Bodies.Figure(Me).IsShown && screen.Bodies.Figure(Foe).IsShown);
                Assert.AreEqual(match == 1, screen.Bodies.Figure(2)?.IsShown ?? false);
            }
            // And back: the bodies of the match before are gone.
            server = new FakeServer();
            screen.Join(() => server, 0);
            Engine.Frame();
            server.GiveSeat(0, FakeServer.Three());
            Stand(100);
            Assert.IsFalse(screen.Bodies.Figure(2).IsShown);
        }

        /// <summary>A shader that does not compile must never make him vanish.</summary>
        [TestCase("RelayFire", false)]
        [TestCase("Shader of Heroes/Jinwoo/Skin", false)]
        [TestCase("RelayAura", true)]
        [TestCase("RelayRim", true)]
        [TestCase("RelayGhost", true)]
        [TestCase("RelayDragon", true)]
        public void A_broken_shader_leaves_somebody_to_see(string name, bool hasBody)
        {
            Shader.Broken.Add(name);
            var errors = new List<string>();
            Application.LogCallback note = (text, _, type) => { if (type != LogType.Log) errors.Add(text); };
            Application.logMessageReceived += note;
            try
            {
                screen.ShowBodiesOf(HeroView.IsJinwoo);
            }
            finally
            {
                Application.logMessageReceived -= note;
            }
            Assert.IsNotEmpty(errors);
            Join();
            for (int tick = 100; tick < 120; tick += 2)
            {
                if (tick == 104) server.Happen(104, 5, Foe, 0, SimEventKind.CastStarted, (int)AbilitySlot.E);
                Stand(tick);
                Assert.AreEqual(hasBody ? 0 : 6, Count("Body"));
                Assert.AreEqual(hasBody, screen.Bodies != null);
            }
            if (!hasBody) return;
            SkinnedMeshRenderer skin = screen.Bodies.Figure(Foe).Skin;
            Assert.AreEqual(skin.sharedMesh.subMeshCount, skin.sharedMaterials.Length);
            Assert.AreEqual(name == "RelayGhost" || name == "RelayDragon" ? 5 : 2, skin.sharedMaterials.Length);
        }

        /// <summary>Nor may anything else that goes wrong with a picture end the match.</summary>
        [Test]
        public void A_fault_in_a_body_brings_the_plain_shape_back()
        {
            Join();
            Stand(100);
            Assert.AreEqual(0, Count("Body"));
            screen.Bodies.Figure(Foe).Skin.sharedMaterials = new Material[0];
            Stand(102);
            Assert.IsNull(screen.Bodies);
            Assert.AreEqual(6, Count("Body"));
        }

        [Test]
        public void A_fault_before_he_is_drawn_does_the_same()
        {
            screen.ShowBodiesOf(_ => throw new InvalidOperationException("a planted fault"));
            Join();
            Stand(100);
            Assert.IsNull(screen.Bodies);
            Assert.AreEqual(6, Count("Body"));
        }

        /// <summary>The event and the snapshot come in the same frame, or one after the other. It is heard once.</summary>
        [TestCase(false)]
        [TestCase(true)]
        public void My_own_stun_is_heard(bool isEventFirst)
        {
            Join();
            var heard = new List<HeroCue>();
            for (int tick = 100; tick < 140; tick += 2)
            {
                if (tick == 110) server.Mine = FakeServer.Own(h => h.Statuses = new[] { new Status(StatusKind.Stun, Foe, 0, 130) });
                if (tick == 130) server.Mine = FakeServer.Own();
                if (tick == 110) server.Happen(109, 9, Foe, Me, SimEventKind.StatusApplied, (int)StatusKind.Stun);
                if (tick == 110 && isEventFirst) Frame();
                server.Show(tick, FakeServer.Six(FakeServer.Hero(Me, 0, 0), FakeServer.Hero(Foe, 2_000, 0)));
                for (int i = 0; i < 4; i++) Frame();
            }
            Assert.AreEqual(1, heard.Count(c => c.Kind == CueKind.Stunned && c.HeroId == Me));

            void Frame()
            {
                Engine.Frame();
                heard.AddRange(Stage.Cues);
            }
        }

        [Test]
        public void The_light_around_him_burns_in_his_colours()
        {
            Join();
            for (int tick = 100; tick < 146; tick += 2)
            {
                if (tick == 104) server.Happen(104, 5, Foe, 0, SimEventKind.CastStarted, (int)AbilitySlot.Q);
                Stand(tick);
            }
            SkinnedMeshRenderer his = screen.Bodies.Figure(Foe).Skin, mine = screen.Bodies.Figure(Me).Skin;
            for (int part = 2; part < 5; part++)
            {
                Assert.AreEqual(Stage.Actor(Foe).Aura(), his.NumberOf(part, "_Strength"), 0.001f);
                Assert.Greater(his.NumberOf(part, "_Strength"), 0.5f);
                Assert.AreEqual(0f, mine.NumberOf(part, "_Strength"));
            }
            // First it darkens the ground, then it glows. The other way round there would be nothing but a dark edge.
            Assert.AreEqual((float)UnityEngine.Rendering.BlendOp.Min, his.sharedMaterials[2].GetFloat("_Op"));
            Assert.AreEqual((float)UnityEngine.Rendering.BlendOp.Max, his.sharedMaterials[3].GetFloat("_Op"));
        }

        [Test]
        public void A_hit_throws_him_back_and_not_forward()
        {
            Join();
            float most = 0f;
            for (int tick = 100; tick < 112; tick += 2)
            {
                if (tick == 104) server.Happen(104, 5, Me, Foe, SimEventKind.Damage, 50);
                server.Show(tick, FakeServer.Six(FakeServer.Hero(Me, 0, 0), FakeServer.Hero(Foe, 2_000, 0)));
                for (int i = 0; i < 4; i++)
                {
                    Engine.Frame();
                    Vector3 up = screen.Bodies.Figure(Foe).Skin.transform.rotation * new Vector3(0f, 1f, 0f);
                    // He swings back and forth after it, but the first and furthest is away from the fist.
                    if (Mathf.Abs(up.x) > Mathf.Abs(most)) most = up.x;
                }
            }
            // I stand west of him.
            Assert.Greater(most, 0.02f);
        }

        private static int Count(string mesh) => Engine.Shapes.Count(s => s.Mesh == mesh);

        private HeroStage Stage => screen.Bodies.Stage;

        [Test]
        public void His_own_body_stands_where_the_stand_in_stood()
        {
            Join();
            for (int tick = 100; tick < 110; tick += 2)
            {
                server.Show(tick, FakeServer.Six(FakeServer.Hero(Me, 1_000, 2_000, faceX: 1), FakeServer.Hero(Foe, 4_000, 2_000, hp: tick < 104 ? 900 : 0)));
                for (int i = 0; i < 4; i++) Engine.Frame();
            }
            foreach (string part in new[] { "Body", "Fist", "Blue Hat", "Red Horns" }) Assert.AreEqual(0, Count(part), part);
            // Friend or foe is told by the rings, whatever his fire looks like. A dead one has none.
            Assert.AreEqual((3, 2, 1), (Count("Blue Ring"), Count("Red Ring"), Count("Own Ring")));
            SkinnedMeshRenderer skin = screen.Bodies.Figure(Me).Skin;
            Assert.AreEqual(1f, skin.transform.position.x, 0.001f);
            Assert.AreEqual(2f, skin.transform.position.z, 0.001f);
            Assert.AreEqual(1f, skin.transform.forward.x, 0.001f);
            Assert.AreEqual(5, skin.sharedMaterials.Length);
            Assert.AreEqual(skin.sharedMesh.subMeshCount, skin.sharedMaterials.Length, "Unity draws a part twice when there are more materials than parts.");
            CollectionAssert.AreEqual(new[] { HeroView.SkinQueue, HeroView.HairQueue, HeroView.ShadeQueue, HeroView.AuraQueue, HeroView.RimQueue }, skin.sharedMaterials.Select(m => m.renderQueue));
            CollectionAssert.IsOrdered(new[] { HeroView.BelowQueue, HeroView.DragonQueue, HeroView.GhostQueue, HeroView.ShadeQueue, HeroView.AuraQueue, HeroView.SkinQueue, HeroView.HairQueue, HeroView.RimQueue });
            Assert.LessOrEqual(HeroView.RimQueue, 2500, "Unity draws the rest after everything opaque, and then it hides the heroes.");

            screen.ShowBodiesOf(_ => false);
            server.Show(112, FakeServer.Six());
            for (int i = 0; i < 4; i++) Engine.Frame();
            Assert.AreEqual(6, Count("Body"));
        }

        /// <summary>The player's own blow swings at once. That it hit comes with the server's word.</summary>
        [Test]
        public void My_own_move_starts_before_the_server_says_so()
        {
            Join();
            for (int tick = 100; tick < 110; tick += 2) Play(tick);
            server.Mine = FakeServer.Own(h => h.Cast = new ActiveCast(1, AbilitySlot.Q, 110, h.Facing));
            for (int tick = 110; tick < 136; tick += 2) Play(tick);
            Act q = Stage.Actor(Me).Newest;
            Assert.AreEqual(Move.Q, q?.Move, "No event has come, only his own rules know of it.");
            Assert.AreEqual(1, Stage.CountOf(JinwooEffects.Q));
            Assert.AreEqual(0, Stage.CountOf(JinwooEffects.QHit));
            // The server's word for the same cast does not start it again.
            server.Happen(135, 77, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.Q);
            server.Happen(135, 77, Me, Foe, SimEventKind.Damage, 55);
            Play(136);
            Assert.AreEqual(1, Stage.CountOf(JinwooEffects.Q));
            Assert.AreEqual(1, Stage.CountOf(JinwooEffects.QHit));
            Assert.AreSame(q, Stage.Actor(Me).Newest);

            void Play(int tick)
            {
                server.Show(tick, FakeServer.Six(FakeServer.Hero(Me, 0, 0), FakeServer.Hero(Foe, 2_000, 0)));
                for (int i = 0; i < 4; i++) Engine.Frame();
            }
        }

        [Test]
        public void Images_stay_behind_a_dash_and_go()
        {
            Join();
            int most = 0;
            var places = new float[3];
            for (int tick = 100; tick < 140; tick += 2)
            {
                server.Show(tick, FakeServer.Six(FakeServer.Hero(Foe, 5_000 - (int)(4_500 * Math.Min(1, Math.Max(0, (tick - 104) / 7.0))), 0, faceX: -1)));
                if (tick == 104) server.Happen(104, 5, Foe, 0, SimEventKind.CastStarted, (int)AbilitySlot.E);
                for (int i = 0; i < 4; i++)
                {
                    Engine.Frame();
                    most = Math.Max(most, screen.Bodies.GhostCount);
                    if (screen.Bodies.GhostCount == 3)
                        for (int image = 0; image < 3; image++) places[image] = screen.Bodies.Ghost(Foe, image).Skin.transform.position.x;
                }
            }
            Assert.AreEqual(3, most);
            Assert.AreEqual(5f, places[0], 0.3f, "the first one stands where he left");
            Assert.Less(places[1], places[0] - 1f);
            Assert.Less(places[2], places[1] - 1f);
            Assert.AreEqual(0, screen.Bodies.GhostCount);
            Assert.AreEqual(0, Count("Strip") - 6, "only the noses of the rings are left of the plain shapes");
        }

        [Test]
        public void His_dragon_is_not_drawn_twice()
        {
            Join();
            for (int tick = 100; tick < 112; tick += 2)
            {
                server.Show(tick, FakeServer.Six(FakeServer.Hero(Foe, 0, 0)));
                if (tick == 104) server.Happen(104, 5, Foe, 0, SimEventKind.CastReleased, (int)AbilitySlot.R);
                for (int i = 0; i < 4; i++) Engine.Frame();
            }
            Assert.AreEqual(1, screen.Session.Casts.Shots.Count);
            Assert.AreEqual(0, Count("Ball") + Count("Disc"));
            Assert.AreEqual(2, Count("Dragon"), "under the heroes and faintly over them");
            // Only the one on top marks what it has drawn. If the lower one did, the faint one would find every point taken and never lie over a hero.
            Material[] dragon = Engine.Shapes.Where(s => s.Mesh == "Dragon").Select(s => s.Material).OrderBy(m => m.renderQueue).ToArray();
            Assert.AreEqual((float)UnityEngine.Rendering.StencilOp.Keep, dragon[0].GetFloat("_Leave"));
            Assert.AreEqual((float)UnityEngine.Rendering.StencilOp.Replace, dragon[1].GetFloat("_Leave"));
            Assert.AreEqual((float)UnityEngine.Rendering.CompareFunction.NotEqual, dragon[1].GetFloat("_Once"));
            string shader = File.ReadAllText(Path.Combine(ProjectTests.Root, "Game/Assets/Relay/Resources/RelayDragon.shader"));
            StringAssert.Contains("Pass [_Leave]", shader);
            StringAssert.IsMatch(@"_Leave \(.*\) = 0\s", shader);
            screen.ShowBodiesOf(_ => false);
            Engine.Frame();
            Assert.Greater(Count("Ball"), 0);
        }

        /// <summary>The own hero, when the player comes back in the middle of his block: his arms are up at once, one time, and come down when it ends.</summary>
        [Test]
        public void Who_comes_back_behind_his_arms_finds_them_up()
        {
            Join();
            MoveClips guard = Stage.Moves.Of(Move.W);
            const int start = 70;
            int end = start + JinwooKit.Practice.W.Guard.Value.WindowTicks;
            Act held = null;
            for (int tick = 100; tick < end + 24; tick += 2)
            {
                bool isUp = tick < end;
                server.Mine = FakeServer.Own(h => { if (isUp) h.Cast = new ActiveCast(5, AbilitySlot.W, start, h.Facing); });
                server.Show(tick, FakeServer.Six(FakeServer.Hero(Me, 0, 0, isBlocking: isUp), FakeServer.Hero(Foe, 2_000, 0)));
                for (int i = 0; i < 4; i++) Engine.Frame();
                HeroActor he = Stage.Actor(Me);
                Act act = he.Newest;
                if (tick < 104) continue;
                held ??= act;
                Assert.AreSame(held, act, $"tick {tick}: he never raises them again");
                Assert.AreEqual(Move.W, act.Move);
                if (tick < end - 8)
                {
                    Assert.Greater(he.Time - act.Start, guard.Ticks, $"tick {tick}: they were up before he came");
                    Assert.IsTrue(double.IsPositiveInfinity(act.Released), $"tick {tick}");
                }
            }
            Assert.AreEqual(end, held.Released, 6);
        }

        /// <summary>Without its shader the dragon is the plain one, and never nothing.</summary>
        [Test]
        public void A_dragon_is_always_seen()
        {
            Shader.Broken.Add("RelayDragon");
            screen.ShowBodiesOf(HeroView.IsJinwoo);
            Join();
            server.Happen(100, 5, Foe, 0, SimEventKind.CastReleased, (int)AbilitySlot.R);
            for (int tick = 100; tick < 108; tick += 2) Stand(tick);
            Assert.AreEqual(0, Count("Dragon"));
            Assert.Greater(Count("Ball"), 0);
            Assert.IsTrue(Stage.Has(Foe));
        }

        [Test]
        public void Another_match_begins_without_the_fire_of_the_last_one()
        {
            Join();
            for (int tick = 100; tick < 110; tick += 2)
            {
                server.Show(tick, FakeServer.Six());
                if (tick == 104) server.Happen(104, 5, Foe, 0, SimEventKind.CastStarted, (int)AbilitySlot.Q);
                if (tick == 104) server.Happen(104, 6, Me, Foe, SimEventKind.StatusApplied, (int)StatusKind.Stun);
                for (int i = 0; i < 4; i++) Engine.Frame();
            }
            server.Happen(110, 7, Foe, Me, SimEventKind.Damage, 10);
            server.Show(110, FakeServer.Six());
            Engine.Frame();
            Assert.Greater(screen.Bodies.Fire.Above.Count, 0);
            Assert.IsNotNull(Stage.Actor(Foe).Newest);
            Join();
            server.Show(100, FakeServer.Six());
            for (int i = 0; i < 4; i++) Engine.Frame();
            Assert.IsNull(Stage.Actor(Foe).Newest);
            Assert.IsFalse(Stage.IsStunned(Foe));
            Assert.AreEqual(0, screen.Bodies.Fire.Below.Count + screen.Bodies.Fire.Above.Count);
            Assert.AreEqual(0, Stage.CountOf(JinwooEffects.BasicHit));
        }

        /// <summary>
        /// Six of them in one fight, everybody with stolen power, in Q, hit all the time. New memory in every frame would make the game stutter.
        /// The time is that of this machine and without Unity's own work, so it only catches something foolish.
        /// </summary>
        [TestCase(AbilitySlot.Q)]
        [TestCase(AbilitySlot.R)]
        public void Six_of_them_make_nothing_new_on_a_frame(AbilitySlot slot)
        {
            Join();
            int next = 100;
            for (int tick = 100; tick < 190; tick += 2) Fight(tick);
            foreach (int id in Enumerable.Range(1, 6))
            {
                Assert.AreEqual(slot == AbilitySlot.Q ? Move.Q : Move.R, Stage.Actor(id).Newest?.Move, $"{id} does not fight");
                if (slot == AbilitySlot.R) Assert.IsTrue(screen.Bodies.Fire.DragonOf(id - 1).IsShown, $"{id} has no dragon");
                Assert.Greater(Stage.Actor(id).Flame(false), 0.1f, $"{id} has no power");
            }

            List<HeroPose> poses = screen.Poses.ToList();
            CastBook casts = screen.Session.Casts;
            double now = screen.Session.Picture.Now;
            var pose = new BodyPose(43);
            // Until .NET has made fast code of it.
            double begun = now;
            for (int i = 0; i < 400; i++)
            {
                now = begun;
                Draw();
            }
            int quads = screen.Bodies.Fire.Below.Count + screen.Bodies.Fire.Above.Count;
            Assert.Greater(quads, 60);
            Assert.Less(screen.Bodies.Fire.Above.Count, EffectSheet.Most);
            var watch = new Stopwatch();
            long before = GC.GetAllocatedBytesForCurrentThread();
            watch.Start();
            for (int i = 0; i < 100; i++) Draw();
            watch.Stop();
            long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            string about = $"six Jinwoos, {slot}: {bytes / 100} bytes and {watch.Elapsed.TotalMilliseconds / 100:0.000} ms a frame, {quads} pictures of fire";
            TestContext.Progress.WriteLine(about);
            Assert.AreEqual(0, bytes, about);
            Assert.Less(watch.Elapsed.TotalMilliseconds / 100, 8, about);

            // All that happens on a frame between two snapshots, but for Unity.
            void Draw()
            {
                now += 0.02;
                Stage.Follow(poses, Array.Empty<UnitPose>(), casts, now, now - 4);
                screen.Bodies.Fire.Read(casts);
                for (int id = 1; id <= 6; id++)
                {
                    HeroActor actor = Stage.Actor(id);
                    actor.Bones(actor.Time, pose);
                    actor.Aura();
                    actor.Lean(out _);
                }
            }

            void Fight(int tick)
            {
                int begins = slot == AbilitySlot.Q ? 140 : 176;
                if (tick == begins) server.Mine = FakeServer.Own(h => h.Cast = new ActiveCast(501, slot, begins, h.Facing));
                server.Show(tick, Enumerable.Range(1, 6).Select(id => FakeServer.Hero(id, id * 900, (tick - 100) * 20, faceX: id % 2 == 0 ? 1 : -1)).ToArray());
                for (int id = 1; id <= 6; id++)
                {
                    int foe = id <= 3 ? id + 3 : id - 3;
                    if (tick == 104) server.Happen(tick, ++next, id, 0, SimEventKind.CastStarted, (int)AbilitySlot.W);
                    if (tick == 106) server.Happen(tick, ++next, foe, id, SimEventKind.Blocked, 300);
                    if (tick == begins) server.Happen(tick, 500 + id, id, 0, SimEventKind.CastStarted, (int)slot);
                    if (tick == 186 && slot == AbilitySlot.R) server.Happen(tick, 500 + id, id, 0, SimEventKind.CastReleased, (int)slot);
                    if (tick == 188 && slot == AbilitySlot.Q) server.Happen(tick, 500 + id, id, foe, SimEventKind.Damage, 10);
                }
                for (int i = 0; i < 4; i++) Engine.Frame();
            }
        }

        // ---- the files, as text ----------------------------------------------------------------------------------------------------------

        private static string Assets
        {
            get
            {
                string folder = AppContext.BaseDirectory;
                while (!File.Exists(Path.Combine(folder, "Relay.slnx"))) folder = Path.GetDirectoryName(folder);
                return Path.Combine(folder, "Game", "Assets", "Relay");
            }
        }

        private static string Files => Path.Combine(Assets, "Resources", "Heroes", "Jinwoo");

        /// <summary>Nobody has to click anything in Unity: the settings are in the .meta files. HeroImportTests ask Unity itself.</summary>
        [Test]
        public void Unity_is_told_how_to_read_the_pictures()
        {
            foreach (var (name, isColour, kind) in new[] { ("Colour", 1, 0), ("HairColour", 1, 0), ("Effects", 1, 0), ("Metal", 0, 0), ("Relief", 0, 1) })
            {
                string meta = File.ReadAllText(Path.Combine(Files, name + ".png.meta"));
                foreach (string line in new[] { $"sRGBTexture: {isColour}", $"textureType: {kind}", "alphaIsTransparency: 0", "enableMipMap: 1" }) StringAssert.Contains(line + "\n", meta, name);
                byte[] head = File.ReadAllBytes(Path.Combine(Files, name + ".png")).Take(24).ToArray();
                int width = head[16] << 24 | head[17] << 16 | head[18] << 8 | head[19];
                foreach (Match size in Regex.Matches(meta, @"maxTextureSize: (\d+)")) Assert.GreaterOrEqual(int.Parse(size.Groups[1].Value), width, name);
            }
        }

        [Test]
        public void Materials_name_files_that_are_there()
        {
            string[] known = Directory.GetFiles(Assets, "*.meta", SearchOption.AllDirectories).Select(f => Regex.Match(File.ReadAllText(f), "guid: ([0-9a-f]{32})").Groups[1].Value).ToArray();
            CollectionAssert.AllItemsAreUnique(known);
            foreach (string name in new[] { "Skin", "Hair" })
            {
                string material = File.ReadAllText(Path.Combine(Files, name + ".mat"));
                string[] pictures = Regex.Matches(material, @"fileID: 2800000, guid: ([0-9a-f]{32})").Select(m => m.Groups[1].Value).Distinct().ToArray();
                Assert.AreEqual(name == "Skin" ? 3 : 1, pictures.Length);
                CollectionAssert.IsSubsetOf(pictures, known, name);
                // What Unity's editor makes of them, so that it does not change the files. The game itself draws with HeroView.Materials.
                StringAssert.Contains($"m_CustomRenderQueue: {(name == "Skin" ? 2000 : HeroView.HairQueue)}\n", material);
                if (name == "Hair") StringAssert.Contains("  - _ALPHATEST_ON\n", material);
                // URP's own Lit, the same as the ground's, so it is in every build.
                string shader = Regex.Match(material, @"m_Shader: \{fileID: 4800000, guid: ([0-9a-f]{32})").Groups[1].Value;
                StringAssert.Contains(shader, File.ReadAllText(Path.Combine(Assets, "Placeholder", "Ground.mat")));
            }
        }

        [Test]
        public void A_missing_or_broken_file_is_refused()
        {
            byte[] body = File.ReadAllBytes(Path.Combine(Files, "body.bytes")), moves = File.ReadAllBytes(Path.Combine(Files, "moves.bytes"));
            Assert.Throws<ArgumentException>(() => new HeroBody(moves));
            Assert.Throws<ArgumentException>(() => new HeroBody(body.Take(body.Length - 1).ToArray()));
            Assert.Throws<ArgumentException>(() => new HeroBody(body.Append((byte)0).ToArray()));
            Assert.Throws<ArgumentException>(() => new HeroMoves(moves.Take(5_000).ToArray(), new HeroBody(body)));
        }

        /// <summary>GitHub refuses a file of more than 100 MB, and everybody who gets the repo gets these.</summary>
        [Test]
        public void His_files_are_small()
        {
            long[] sizes = Directory.GetFiles(Files).Select(f => new FileInfo(f).Length).ToArray();
            Assert.Less(sizes.Sum(), 20_000_000);
            Assert.Less(sizes.Max(), 8_000_000);
        }
    }
}
