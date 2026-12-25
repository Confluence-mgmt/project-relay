using System;
using System.Linq;
using NUnit.Framework;
using Relay.Client;
using Relay.Content;
using Relay.DevNet;
using Relay.Game.TestKit;
using Relay.Protocol;
using Relay.Server;
using Relay.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityStandIns;
using OwnHero = Relay.Client.OwnHero; // the bots have one too

namespace Relay.Game.Tests
{
    /// <summary>T-091, only in the cloud: who is who in the window, and that everybody is drawn and played as the hero he is.</summary>
    public class LineUpWindowTests
    {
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
            // Here it is about the plain shapes and names. For Jinwoo's own body see HeroWindowTests.
            screen.ShowBodiesOf(_ => false);
        }

        [TearDown]
        public void CloseGame()
        {
            Keyboard.current.tabKey.isPressed = false;
            Engine.Clear();
            Mouse.current.position.Value = default;
        }

        private void Join(int seat, LineUp lineUp)
        {
            var kits = lineUp.Kits(out _);
            server = new FakeServer { Match = FakeServer.Units() };
            if (kits != null) server.Mine = OwnSnapshot.From(new WorldState(1, kits).Heroes[seat], 0, 0);
            screen.Join(() => server, seat);
            Engine.Frame();
            server.GiveSeat(seat, lineUp);
        }

        // Three of each team, one beside the other, on the upper road.
        private void Show(int tick)
        {
            server.Show(tick, Enumerable.Range(1, 6).Select(id => FakeServer.Hero(id, 3_000 * (id - 3), id <= 3 ? 26_000 : 24_000)).ToArray());
            Engine.Frame();
        }

        private static string[] Words() => Engine.Writing.Where(w => w.Text != null).Select(w => w.Text).ToArray();

        private static int Count(string mesh) => Engine.Shapes.Count(s => s.Mesh == mesh);

        [Test]
        public void Three_bodies_and_all_their_names()
        {
            Join(0, FakeServer.Three((4, SeatHolder.Player, "Li"), (5, SeatHolder.Nobody, "")));
            Show(100);
            foreach (string part in new[] { "Body", "Fist", "Braum Body", "Braum Shield", "Kite Body", "Kite Bow" }) Assert.AreEqual(2, Count(part), part);
            Assert.AreEqual((3, 3), (Count("Blue Hat"), Count("Red Horns")));
            foreach (string name in new[] { "YOU  1200", "BLUE Braum Bot  1200", "BLUE Kite Bot  1200", "RED Jinwoo Bot  1200", "Li (Braum)  1200", "RED 3  1200" })
                CollectionAssert.Contains(Words(), name, string.Join(" | ", Words()));
        }

        /// <summary>The words on the buttons, where nothing is, and how far his own blow reaches.</summary>
        [TestCase(0, "Hundred Fists", "Perfect Counter", "Phantom Step", "Dragon Kick")]
        [TestCase(1, "Sweep", "Brace", "Shoulder", "Rampart")]
        [TestCase(2, "Thread", "Turn", "Vault", "Rail")]
        public void The_buttons_are_his_own(int seat, params string[] names)
        {
            Join(seat, FakeServer.Three());
            Show(100);
            foreach (string name in names) CollectionAssert.Contains(Words(), name);
            var others = new[] { "Hundred Fists", "Sweep", "Thread" }.Except(names);
            foreach (string name in others) CollectionAssert.DoesNotContain(Words(), name);

            // An ability on cooldown counts from his own number: half of Braum's six seconds is half the cover.
            HeroDef kit = HeroKinds.DefOf((HeroKind)(seat + 1), true);
            var hero = new WorldState(1, FakeServer.Three().Kits(out _)).Heroes[seat];
            hero.Abilities[0] = new AbilityState(0, 102 + kit.Q.CooldownTicks / 2, 102 + kit.Q.CooldownTicks / 2);
            server.Mine = OwnSnapshot.From(hero, 0, 0);
            Show(102);
            Assert.AreEqual(0.5f, screen.Session.Own.Buttons[0].WaitPart, 0.03f);
            Assert.AreEqual(kit, screen.Session.Client.Heroes[seat]);
        }

        /// <summary>A foe's blow is announced as far as his own weapon reaches, and an arrow flies to whom it was meant for.</summary>
        [Test]
        public void Everybody_strikes_with_his_own_weapon()
        {
            Join(0, FakeServer.Three());
            Show(100);
            foreach (int foe in new[] { 4, 5, 6 })
            {
                server.Happen(100, 10 + foe, foe, 1, SimEventKind.AttackStarted);
                server.Happen(100, 20 + foe, foe, 0, SimEventKind.CastStarted, (int)AbilitySlot.W);
            }
            Engine.Frame();
            // By half their angle: Jinwoo's guard is not Braum's. All three are there.
            Assert.AreEqual(3, Count("Guard"));
            float longest = 0f;
            int arrows = 0;
            server.Happen(130, 41, 5, 1, SimEventKind.AttackStarted);
            server.Happen(130, 42, 6, 1, SimEventKind.AttackStarted);
            for (int tick = 130; tick < 150; tick += 2)
            {
                Show(tick);
                for (int i = 0; i < 3; i++) Engine.Frame();
                foreach (var strip in Engine.Shapes.Where(s => s.Mesh == "Strip" && Mathf.Abs((s.Place.MultiplyPoint3x4(new Vector3(0.5f, 0f, 0f)) - s.Place.MultiplyPoint3x4(new Vector3(-0.5f, 0f, 0f))).magnitude - 0.4f) < 0.01f))
                    longest = Mathf.Max(longest, (strip.Place.MultiplyPoint3x4(new Vector3(0f, 0f, 1f)) - strip.Place.MultiplyPoint3x4(default)).magnitude);
                arrows = Math.Max(arrows, Count("Bolt"));
            }
            Assert.Greater(longest, 5f, "Kite reaches seven metres");
            Assert.LessOrEqual(longest, 7.01f);
            Assert.AreEqual(1, arrows, "only hers flies");
        }

        /// <summary>Braum's shield is seen for as long as it is up.</summary>
        [Test]
        public void A_brace_is_seen_to_its_end()
        {
            Join(0, FakeServer.Three());
            Show(100);
            foreach (int foe in new[] { 4, 5 }) server.Happen(100, 20 + foe, foe, 0, SimEventKind.CastStarted, (int)AbilitySlot.W);
            for (int tick = 102; tick <= 126; tick += 2)
            {
                Show(tick);
                for (int i = 0; i < 3; i++) Engine.Frame();
            }
            // The other one is Jinwoo, with his arms up for 75 ticks (ruling R101).
            var shields = Engine.Shapes.Where(s => s.Mesh == "Guard").Select(s => s.Color.a).OrderBy(a => a).ToArray();
            Assert.AreEqual(2, shields.Length);
            Assert.AreEqual(0.95f, shields[0], 0.01f);
            Assert.AreEqual(0.95f, shields[1], 0.01f);
        }

        /// <summary>Whether a skill waits for its turn depends on how long the one before it holds him.</summary>
        [Test]
        public void What_waits_goes_by_his_own_kit()
        {
            int dash = JinwooKit.Practice.E.ControlTick, shoulder = BraumKit.Hero.E.ControlTick;
            Assert.Greater(shoulder, dash);
            // Q comes back in time for the end of Braum's E, and too late for the end of Jinwoo's.
            AbilitySlot? Pressed(HeroDef kit, Verb verb, int back)
            {
                var waiting = new WaitingSkill(() => kit);
                waiting.Order(verb, new SnapshotMessage(101, 0, FakeServer.Six(), OwnSnapshot.From(InE(kit, 0, back), 1, 0)), null, 0);
                return waiting.Slot;
            }
            HeroState InE(HeroDef kit, int seat, int back)
            {
                var hero = new WorldState(1, Enumerable.Repeat(kit, 6).ToArray()).Heroes[seat];
                hero.Cast = new ActiveCast(1, AbilitySlot.E, 100, hero.Facing);
                hero.Abilities[(int)AbilitySlot.Q] = new AbilityState(0, back, 0);
                return hero;
            }
            Assert.AreEqual(AbilitySlot.Q, Pressed(JinwooKit.Practice, Verb.CastQ, 100 + dash));
            Assert.IsNull(Pressed(JinwooKit.Practice, Verb.CastQ, 100 + shoulder));
            Assert.AreEqual(AbilitySlot.Q, Pressed(BraumKit.Hero, Verb.CastQ, 100 + shoulder));
            Assert.IsNull(Pressed(BraumKit.Hero, Verb.CastQ, 100 + shoulder + 1));

            // And the window asks with the kit of its own hero.
            Join(1, FakeServer.Three());
            server.Mine = OwnSnapshot.From(InE(BraumKit.Hero, 1, 100 + shoulder), 1, 0);
            Show(101);
            screen.Session.Waiting.Order(Verb.CastQ, screen.Session.Client.State.Newest, null, 0);
            Assert.AreEqual(AbilitySlot.Q, screen.Session.Waiting.Slot);
        }

        [Test]
        public void Kites_thread_is_no_dragon()
        {
            Join(0, FakeServer.Three());
            Show(100);
            server.Happen(100, 7, 6, 0, SimEventKind.CastStarted, (int)AbilitySlot.Q);
            Engine.Frame();
            Assert.AreEqual(0, Count("Cone"), "she does not punch");
            server.Happen(106, 7, 6, 0, SimEventKind.CastReleased, (int)AbilitySlot.Q);
            // It goes through the first one and on.
            server.Happen(108, 7, 6, 3, SimEventKind.Damage, 145);
            Show(108);
            for (int i = 0; i < 8; i++) Engine.Frame();
            Assert.AreEqual(0, Count("Ball"));
            Assert.AreEqual(1, screen.Session.Casts.Shots.Count);
            Assert.AreEqual(KiteKit.Practice.Q.Shot.Value.RangeMm / 1000f, (screen.Session.Casts.Shots[0].PositionAt(screen.Session.Casts.Shots[0].EndTick) - screen.Session.Casts.Shots[0].Origin).Length, 0.05f);
        }

        /// <summary>
        /// Sable's mantle and prism, the words on her buttons, and the three outlines on the ground. One of the enemy has a second edge, and a blast that is over flashes.
        /// </summary>
        [Test]
        public void Sable_draws_on_the_ground()
        {
            var seats = Enumerable.Range(0, 6).Select(i => new SeatEntry(i % 3 == 0 ? HeroKind.Sable : i % 3 == 1 ? HeroKind.Braum : HeroKind.Kite, i == 0 ? SeatHolder.Player : SeatHolder.Bot, i == 0 ? "Jo" : "")).ToArray();
            Join(0, new LineUp(seats, true));
            Show(100);
            Assert.AreEqual((2, 2), (Count("Sable Mantle"), Count("Sable Prism")));
            Assert.AreEqual("Glyph", HeroKit.NameOf(screen.Session.Own.Kit, AbilitySlot.E));
            Assert.AreEqual(0, Count("Ground Strip") + Count("Ground Disc") + Count("Ground Ring"));

            // Her own strip, on the frame after the press: two edges and the front, and no fill, because that means danger (ruling R134).
            Keyboard.current.qKey.wasPressedThisFrame = true;
            for (int i = 0; i < 8 && screen.Session.Client.Own.Areas.Count == 0; i++) Engine.Frame();
            Assert.AreEqual(1, screen.Session.Client.Own.Areas.Count);
            int own = Count("Ground Strip");
            Assert.AreEqual(4, own);
            Assert.AreEqual(0, Count("Ground Disc"));

            var at = new Vec2(0, 25_000);
            AreaSnapshot Of(Team team, HeroDef kit, AbilitySlot slot) =>
                AreaSnapshot.From(new GroundArea(team, 1, 1, kit.Ability(slot).Area.Value, at, Direction.From(new Vec2(1, 0)), 102));
            foreach (var (team, edges) in new[] { (Team.Blue, 1), (Team.Red, 2) })
            {
                server.Areas = new[] { Of(team, SableKit.Hero, AbilitySlot.R) };
                Show(team == Team.Blue ? 104 : 108);
                Assert.AreEqual((edges - 1, edges, 1), (Count("Ground Disc"), Count("Ground Ring"), Count("Ground Closing")), $"Eclipse of {team}");
                server.Areas = new[] { Of(team, SableKit.Hero, AbilitySlot.E) };
                Show(team == Team.Blue ? 106 : 110);
                Assert.AreEqual((edges - 1, edges, 0), (Count("Ground Disc"), Count("Ground Ring"), Count("Ground Closing")), $"Glyph of {team}");
            }
        }

        /// <summary>Everybody at once while Tab is down and before the start, and what changes is said in the news.</summary>
        [Test]
        public void The_list_and_the_news()
        {
            LineUp all = FakeServer.Three((4, SeatHolder.Player, "Li"));
            var nobody = Enumerable.Range(1, 5).Where(s => s != 4).Select(s => (s, SeatHolder.Nobody, "")).Append((4, SeatHolder.Player, "Li")).ToArray();
            Join(0, FakeServer.Three(nobody));
            Show(0);
            server.Change(all);
            Assert.AreEqual("Jinwoo You", ResultScreenTests.RowOf(0, 2));
            Show(100);
            Assert.AreEqual("", ResultScreenTests.RowOf(0, 2));
            Assert.IsEmpty(screen.Match.Panel.News, "that bots play is no news");
            Keyboard.current.tabKey.isPressed = true;
            Engine.Frame();
            CollectionAssert.AreEqual(new[] { "Jinwoo You", "Braum Bot", "Kite Bot", "Jinwoo Bot", "Braum Li", "Kite Bot" }, Enumerable.Range(0, 6).Select(seat => ResultScreenTests.RowOf(seat, 2)));
            Keyboard.current.tabKey.isPressed = false;

            server.Change(FakeServer.Three((4, SeatHolder.Nobody, "")));
            Show(102);
            server.Change(FakeServer.Three((4, SeatHolder.Bot, "")));
            Show(104);
            server.Announce(104, MatchEventKind.HeroFell, 5, amount: 404);
            server.Change(FakeServer.Three((4, SeatHolder.Player, "Li")));
            Show(106);
            server.Change(FakeServer.Three((4, SeatHolder.Player, "Li"), (2, SeatHolder.Player, "Ann")));
            Show(108);
            string[] news = screen.Match.Panel.News.Select(n => n.Text).ToArray();
            CollectionAssert.AreEquivalent(new[] { "Li has left (RED Braum)", "A bot plays RED Braum for Li", "Li is back as RED Braum", "Ann plays BLUE Kite" }, news.Where(n => !n.Contains("fallen")));
            Assert.IsTrue(news.Any(n => n.Contains("Braum") && n.Contains("fallen")));
            CollectionAssert.Contains(Words(), "Ann (Kite)  1200");
        }

        [TestCase("Jo", "Jo")]
        [TestCase("<b>Jo</b>", "bJo/b")]
        [TestCase(null, "")]
        public void The_name_of_the_start_script_goes_along(string given, string sent)
        {
            var another = new GameObject("Another").AddComponent<DuelScreen>();
            another.Open(UnityEngine.Object.FindAnyObjectByType<RelayCamera>(), new Material(new Shader()), LaunchOptions.Read(given == null ? new string[0] : new[] { LaunchOptions.NameArgument, given }));
            server = new FakeServer();
            another.Join(() => server, 0);
            Engine.Frame();
            Assert.AreEqual(sent, server.Joined.Name);
        }

        [TestCase(0)]
        [TestCase(9)]
        public void A_hero_from_another_version_is_said_and_not_drawn(int number)
        {
            var seats = FakeServer.Three().Seats.ToArray();
            seats[3] = new SeatEntry((HeroKind)number, SeatHolder.Bot);
            Join(0, new LineUp(seats, true));
            for (int i = 0; i < 180; i++) Engine.Frame();
            Assert.AreEqual(ClientStatus.Refused, screen.Session.Client.Status);
            Assert.IsTrue(screen.Session.IsHopeless);
            Assert.AreEqual(DuelText.UnknownHero(number), screen.Session.Problem);
            Assert.IsTrue(Words().Any(w => w.Contains(DuelText.UnknownHero(number))), string.Join(" | ", Words()));
            Assert.AreEqual(0, screen.Poses.Count);
        }

        /// <summary>The window as Kite and as Braum in a real match with five bots: she walks, dashes and shoots at once, and the server agrees.</summary>
        [TestCase(1)]
        [TestCase(2)]
        public void Against_the_real_server(int seat)
        {
            // Started without a word about the kit. Nobody can join before the map is there.
            screen = new GameObject("Another").AddComponent<DuelScreen>();
            screen.Open(UnityEngine.Object.FindAnyObjectByType<RelayCamera>(), new Material(new Shader()), LaunchOptions.Read(new[] { LaunchOptions.MapArgument, "full" }));
            for (int i = 0; i < 12_000 && !screen.IsReady; i++)
            {
                Engine.Frame();
                System.Threading.Thread.Sleep(5);
            }
            Assert.IsTrue(screen.IsReady);
            var host = new MatchHost(new MatchSettings { StartPlayers = 1, Map = MatchMaps.FullCrossroads, Bots = BotSkill.Regular, PracticeKit = true });
            screen.Join(() =>
            {
                var (near, far) = MemoryChannel.CreatePair(new LinkConditions(delayMs: 40, jitterMs: 5), 3);
                host.Add(far);
                return near;
            }, seat);
            Play(60);
            HeroState me = host.World.Heroes[seat];
            CollectionAssert.AreEqual(host.World.Heroes.Select(h => h.Def), screen.Session.Client.Heroes);
            Assert.AreEqual(me.Def, screen.Session.Own.Kit);
            me.Position = new Vec2(-32_000, 0); // his wall may not stand in the pit
            Play(60);
            OwnHero own = screen.Session.Client.Own;
            int snaps = own.Snaps;
            Mouse.current.position.Value = On(Mine().X + 12f, Mine().Y);
            Mouse.current.rightButton.wasPressedThisFrame = true;
            float from = Mine().X;
            Play(60);
            Assert.AreEqual(me.Def.SpeedMmPerSec / 1000f, Mine().X - from, 0.25f);
            Mouse.current.position.Value = On(Mine().X + 5f, Mine().Y);
            foreach (var key in new[] { Keyboard.current.qKey, Keyboard.current.wKey, Keyboard.current.eKey, Keyboard.current.rKey })
            {
                key.wasPressedThisFrame = true;
                Play(80);
            }
            Assert.AreEqual((0, snaps), (own.Faults, own.Snaps), DuelText.Corrections(screen.Session));
            // The server has done the same three or four things.
            for (int slot = 0; slot < AbilitySlots.Count; slot++)
                if (me.Def.Ability((AbilitySlot)slot) != null) Assert.Greater(me.Abilities[slot].NextChargeTick, 0, $"{(AbilitySlot)slot}");
            Play(300);
            Assert.AreEqual(0, own.Faults);

            void Play(int frames)
            {
                for (; frames > 0; frames--)
                {
                    Engine.Frame();
                    host.Advance((long)(Engine.Seconds * 1000));
                }
            }

            MapPoint Mine() => Interpolation.TryFind(screen.Poses, seat + 1, out HeroPose pose) ? pose.Position : default;

            Vector2 On(float x, float y)
            {
                Vector3 at = Camera.main.WorldToScreenPoint(new Vector3(x, 0f, y));
                return new Vector2(at.x, at.y);
            }
        }
    }
}
