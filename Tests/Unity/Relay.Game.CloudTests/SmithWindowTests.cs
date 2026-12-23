using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Relay.Game.TestKit;
using Relay.Protocol;
using Relay.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityStandIns;

namespace Relay.Game.Tests
{
    /// <summary>T-121, only in the cloud: the Smith and the raised walls in the window of a match.</summary>
    public class SmithWindowTests
    {
        private const int Me = 1, Friend = 2, Foe = 4, Spawn = 4_500; // 02:30
        private DuelScreen screen;
        private FakeServer server;
        private HeroSnapshot[] six;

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
            screen.ShowBodiesOf(_ => false);
        }

        [TearDown]
        public void CloseGame()
        {
            Keyboard.current.fKey.isPressed = false;
            Application.isFocused = true;
            Engine.Clear();
            Mouse.current.position.Value = default;
        }

        private void Join(int seat = 0)
        {
            server = new FakeServer { Match = FakeServer.Units() };
            screen.Join(() => server, seat);
            Engine.Frame();
            server.GiveSeat(seat, FakeServer.Three((seat, SeatHolder.Player, "Jo"), (3, seat == 3 ? SeatHolder.Player : SeatHolder.Bot, seat == 3 ? "Jo" : ""), (4, SeatHolder.Player, "Li")));
            Put(FakeServer.Hero(Me, 2_000, 0), FakeServer.Hero(Foe + 1, 0, -2_500));
        }

        private void Put(params HeroSnapshot[] moved) => six = FakeServer.Six(moved);

        /// <summary>Shows a snapshot on every second tick, and frames until the picture has got there.</summary>
        private void Play(int from, int to, Action<int> before = null)
        {
            for (int tick = from; tick <= to; tick += 2)
            {
                before?.Invoke(tick);
                server.Show(tick, six);
                for (int i = 0; i < 4; i++) Engine.Frame();
            }
        }

        private static SmithSnapshot Smith(int broken = 0, Vec2? aim = null, SmithReturnSnapshot? back = null, SmithRamsSnapshot? blue = null, SmithRamsSnapshot? red = null, bool isHere = true, params SmithClaimSnapshot[] claims) =>
            new SmithSnapshot(isHere, broken, aim is Vec2 way ? FakeServer.Way(way) : (Vec2?)null, back, claims, blue, red);

        private static DrawnShape[] All(string mesh) => Engine.Shapes.Where(s => s.Mesh == mesh).ToArray();
        private static string[] Words() => Engine.Writing.Where(w => w.Text != null).Select(w => w.Text).ToArray();
        private static bool Says(string part) => Words().Any(w => w.Contains(part));

        private static Vector3 End(DrawnShape strip) => strip.Place.MultiplyPoint3x4(new Vector3(0f, 0f, 1f));
        private static Vector3 Begin(DrawnShape strip) => strip.Place.MultiplyPoint3x4(default);
        private static float Width(DrawnShape strip) => (strip.Place.MultiplyPoint3x4(new Vector3(0.5f, 0f, 0f)) - strip.Place.MultiplyPoint3x4(new Vector3(-0.5f, 0f, 0f))).magnitude;
        private static float Length(DrawnShape strip) => (End(strip) - Begin(strip)).magnitude;

        // ---- the walls ------------------------------------------------------------------------------------------------------------------------

        /// <summary>First the seam, then the wall, both exactly where it stops bodies. Whom it hurts sees how far, and the shapes tell the teams apart.</summary>
        [TestCase(Team.Blue)]
        [TestCase(Team.Red)]
        public void A_wall_is_seen_before_it_stands_and_while_it_does(Team team)
        {
            Join();
            WallDef def = BraumKit.Hero.R.Wall.Value;
            const int rise = 1_000;
            var wall = new RampartSnapshot(team, new Vec2(4_000, 1_000), FakeServer.Way(new Vec2(1, 1)), def.LengthMm, def.WidthMm, rise, rise + def.Ticks);
            server.Ramparts = new[] { wall };
            float before = 0f;
            Play(rise - def.RiseTick + 1, rise - 1, tick =>
            {
                if (All("Seam").Length == 0) return;
                Assert.IsEmpty(All("Rampart"));
                DrawnShape line = All("Seam")[1];
                Assert.GreaterOrEqual(Length(line), before);
                before = Length(line);
            });
            Assert.AreEqual(5f, Length(All("Seam")[0]), 0.001f);
            Assert.AreEqual(0.5f, Width(All("Seam")[0]), 0.001f);
            Assert.Greater(before, 3f);
            Vector3 middle = (Begin(All("Seam")[0]) + End(All("Seam")[0])) * 0.5f, way = End(All("Seam")[0]) - Begin(All("Seam")[0]);
            Assert.Less((middle - new Vector3(4f, middle.y, 1f)).magnitude, 0.001f);
            Assert.AreEqual(0f, way.x + way.z, 0.001f, "it lies across the aim");
            Assert.AreEqual(team == Team.Red ? 1 : 0, All("Seam Danger").Length);
            if (team == Team.Red)
            {
                Assert.AreEqual(2.5f, Width(All("Seam Danger")[0]), 0.001f, "a metre to each side");
                Assert.AreEqual(2, All("Seam Edge").Length);
            }

            server.Show(rise + 8, six);
            for (int i = 0; i < 20; i++) Engine.Frame();
            Assert.IsEmpty(All("Seam"));
            DrawnShape stone = All("Rampart").Single();
            Vector3 left = stone.Place.MultiplyPoint3x4(new Vector3(-0.5f, 0f, 0f)), right = stone.Place.MultiplyPoint3x4(new Vector3(0.5f, 0f, 0f)), top = stone.Place.MultiplyPoint3x4(new Vector3(0f, 1f, 0f));
            Assert.AreEqual(5f, (right - left).magnitude, 0.001f);
            Assert.AreEqual(1.5f, top.y, 0.01f);
            Assert.AreEqual(0f, (right - left).x + (right - left).z, 0.001f);
            Assert.AreEqual(team == Team.Blue ? 2 : 0, All("Blue Post").Length);
            Assert.AreEqual(team == Team.Red ? 2 : 0, All("Red Post").Length);
            float Light() => (All("Rampart Time").Single().Place.MultiplyPoint3x4(new Vector3(0.5f, 0f, 0f)) - All("Rampart Time").Single().Place.MultiplyPoint3x4(new Vector3(-0.5f, 0f, 0f))).magnitude;
            float early = Light();
            Play(rise + 60, rise + 68);
            Assert.Less(Light(), early * 0.5f, "its time runs out");
            Assert.Greater(All("Rampart").Single().Place.MultiplyPoint3x4(new Vector3(0f, 1f, 0f)).y, 0.85f, "it stops everybody to the end, so it never looks low");
            // Its owner dies: the snapshots have it no more.
            server.Ramparts = Array.Empty<RampartSnapshot>();
            Play(rise + 70, rise + 72);
            Assert.IsEmpty(All("Rampart"));
        }

        // ---- the Smith -----------------------------------------------------------------------------------------------------------------------

        /// <summary>He is announced, he stands there with two seals, and his line turns, stops, fills and is as wide and as long as what hits.</summary>
        [Test]
        public void His_line_says_where_and_when()
        {
            Join();
            Play(Spawn - 460, Spawn - 440, tick => { if (tick == Spawn - 450) server.Smithed(tick, SmithEventKind.Warned); });
            Assert.IsTrue(Says("The Smith comes in 15"));
            Assert.IsEmpty(All("Smith"));
            server.Smith = Smith();
            Play(Spawn, Spawn + 8, tick => { if (tick == Spawn) server.Smithed(tick, SmithEventKind.Spawned); });
            Assert.AreEqual(1, All("Smith").Length + All("Smith Kneeling").Length);
            Assert.AreEqual(4, All("Seal").Length, "two, each with a dark rim");
            Assert.IsTrue(Says("The Smith   2 of 2 seals   44 s"));
            Assert.IsEmpty(All("Smith Line"));

            const int from = Spawn + 120;
            float filled = 0f;
            Play(from, from + 14, tick =>
            {
                if (tick == from) server.Smithed(tick, SmithEventKind.WindupStarted, way: new Vec2(1, 0));
                server.Smith = Smith(aim: tick < from + 8 ? new Vec2(1, 0) : new Vec2(1, 1));
            });
            DrawnShape line = All("Smith Line").Single(), fill = All("Smith Line Fill").Single();
            Assert.AreEqual(12f, Length(line), 0.001f);
            Assert.AreEqual(2f, Width(line), 0.001f);
            Assert.AreEqual(End(line).x, End(line).z, 0.01f, "it has turned");
            Assert.AreEqual(2, All("Danger Edge").Length);
            Assert.IsEmpty(All("Chevron"), "it may still turn");
            Assert.That(Length(fill), Is.InRange(3f, 7f));
            filled = Length(fill);
            Play(from + 16, from + 28, tick => { if (tick == from + 16) server.Smithed(tick, SmithEventKind.AimLocked, way: new Vec2(1, 1)); });
            Assert.IsNotEmpty(All("Chevron"));
            Assert.Greater(Length(All("Smith Line Fill").Single()), filled + 2f);

            // The wave: along that line, as fast as it hits, and over with the first one it meets.
            server.Smith = Smith();
            Play(from + 30, from + 40, tick => { if (tick == from + 30) server.Smithed(tick, SmithEventKind.WaveLeft, place: default(Vec2), way: new Vec2(1, 1)); });
            Assert.IsEmpty(All("Smith Line"));
            DrawnShape front = All("Wave Front").Single();
            double now = screen.Session.Picture.Now;
            Assert.AreEqual((now - from - 30) * 18 / 30, Begin(front).magnitude, 0.1f);
            Assert.AreEqual(Begin(front).x, Begin(front).z, 0.01f);
            server.Happen(from + 41, 99, EntityIds.Smith, Me, SimEventKind.Damage, 180);
            Play(from + 42, from + 44);
            Assert.IsEmpty(All("Wave Front"));
        }

        /// <summary>A block breaks a seal, and what it throws back is dangerous only for the other side: only they get edges.</summary>
        [TestCase(0, false)]
        [TestCase(3, true)]
        public void What_a_block_throws_back(int seat, bool isDangerous)
        {
            Join(seat);
            server.Smith = Smith(1, back: new SmithReturnSnapshot(Friend, new Vec2(3_000, 0), FakeServer.Way(new Vec2(0, 1)), Spawn + 214));
            Play(Spawn + 200, Spawn + 210, tick => { if (tick == Spawn + 200) server.Smithed(tick, SmithEventKind.SealBroken, Friend, place: new Vec2(3_000, 0), way: new Vec2(0, 1)); });
            Assert.IsTrue(Says("broke a seal of the Smith"));
            Assert.AreEqual((2, 2), (All("Seal").Length, All("Broken Seal").Length), "one whole with its rim, one in two halves");
            Assert.AreEqual(5, All("Chevron").Length);
            float free = screen.Session.Casts.FreeWay(new MapPoint(3f, 0f), new MapPoint(0f, 1f), SmithWaves.Return.RangeMm);
            Assert.Less(free, 15f, "there is a wall");
            Assert.AreEqual(free, Length(All("Smith Line").Single()), 0.001f);
            Assert.AreEqual(3f, Begin(All("Smith Line").Single()).x, 0.001f);
            Assert.AreEqual(isDangerous ? 2 : 0, All("Danger Edge").Length);
            server.Smith = Smith(1);
            Play(Spawn + 214, Spawn + 218, tick => { if (tick == Spawn + 214) server.Smithed(tick, SmithEventKind.ReturnLeft, Friend, place: new Vec2(3_000, 0), way: new Vec2(0, 1)); });
            Assert.AreEqual(1, All("Wave Front").Length);
            Assert.AreEqual(isDangerous ? 2 : 0, All("Danger Edge").Length);
            // It goes through everybody.
            server.Happen(Spawn + 219, 98, Friend, Foe, SimEventKind.Damage, 100);
            Play(Spawn + 220, Spawn + 222);
            Assert.AreEqual(1, All("Wave Front").Length);
        }

        /// <summary>The key is only there for who could use it. A claim is an arc that closes, whole for blue and in pieces for red, and says who.</summary>
        [Test]
        public void Who_claims_him()
        {
            Join();
            server.Smith = Smith(2);
            Play(Spawn + 500, Spawn + 510);
            Assert.AreEqual((0, 1, 1), (All("Smith").Length, All("Smith Kneeling").Length, All("Claim Reach").Length));
            Assert.IsEmpty(All("Broken Seal").Concat(All("Seal")), "he has none left, and what is near him is needed for the claim");
            Assert.AreEqual(3f, (All("Claim Reach").Single().Place.MultiplyPoint3x4(new Vector3(1f, 0f, 0f)) - Begin(All("Claim Reach").Single())).magnitude, 0.001f);
            Assert.IsTrue(Words().Contains("F") && Words().Contains("Hold"));
            Assert.IsTrue(Says("The Smith kneels"));

            // The key is under the ring, where no name of somebody at the ring is, and over the buttons, also when he stands far in the north.
            foreach (int y in new[] { 0, 2_900 })
            {
                Put(FakeServer.Hero(Me, 200, y), FakeServer.Hero(Foe + 1, 0, -2_900));
                Play(Spawn + 512 + y / 100, Spawn + 530 + y / 100);
                Rect key = Engine.Writing.Single(w => w.Text == "F").Place, name = Engine.Writing.First(w => w.Text != null && w.Text.StartsWith("Li (Braum)")).Place;
                Assert.Greater(key.y, name.yMax);
                Assert.Less(key.yMax, Screen.height - FightConsole.Height * key.height / 48f);
            }

            // Too far, but near. Then far away, then dead.
            Put(FakeServer.Hero(Me, 4_500, 0));
            Play(Spawn + 570, Spawn + 580);
            Assert.IsTrue(Words().Contains("F") && Words().Contains("Closer"));
            Put(FakeServer.Hero(Me, 8_000, 0));
            Play(Spawn + 600, Spawn + 610);
            Assert.IsFalse(Words().Contains("F"));
            Put(FakeServer.Hero(Me, 1_000, 0, hp: 0));
            Play(Spawn + 700, Spawn + 710);
            Assert.IsFalse(Words().Contains("F"));

            // Red claims, and is seen doing it.
            Put(FakeServer.Hero(Me, 2_000, 0), FakeServer.Hero(Foe + 1, 0, -2_500));
            server.Smith = Smith(2, claims: new SmithClaimSnapshot(Foe + 1, Spawn + 800, SmithLane.Lower));
            Play(Spawn + 802, Spawn + 830);
            int early = All("Red Claim").Length;
            Assert.Greater(early, 5);
            Assert.IsEmpty(All("Blue Claim"));
            Assert.AreEqual(1, All("Claim Tie").Length);
            Assert.IsTrue(Says("Li (Braum) claims, lower road"));
            Play(Spawn + 832, Spawn + 854);
            Assert.Greater(All("Red Claim").Length, early);
            // Of one that is not seen only the arc.
            six = six.Where(h => h.EntityId != Foe + 1).ToArray();
            Play(Spawn + 856, Spawn + 858);
            for (int i = 0; i < 20; i++) Engine.Frame();
            Assert.IsEmpty(All("Claim Tie"));
            Assert.IsNotEmpty(All("Red Claim"));

            // Both at once: two arcs, one outside the other, and the first one's name.
            server.Smith = Smith(2, claims: new[] { new SmithClaimSnapshot(Me, Spawn + 900, null), new SmithClaimSnapshot(Foe + 1, Spawn + 910, null) });
            Put(FakeServer.Hero(Me, 2_000, 0));
            Play(Spawn + 912, Spawn + 940);
            Assert.IsNotEmpty(All("Blue Claim"));
            Assert.IsNotEmpty(All("Red Claim"));
            Assert.IsTrue(Words().Contains("You claim   +1 more"));
            Assert.IsTrue(Words().Contains("1  upper") && Words().Contains("2  lower"));
            Assert.IsFalse(Words().Contains("F"));
        }

        /// <summary>Where the rams go and when, until they come. Then the line is gone.</summary>
        [Test]
        public void The_rams_that_come()
        {
            Join();
            server.Smith = Smith(isHere: false, red: new SmithRamsSnapshot(SmithLane.Lower, 6_300, 2));
            Play(6_000, 6_010, tick => { if (tick == 6_000) server.Smithed(tick, SmithEventKind.Claimed, Foe + 1, Team.Red, lane: SmithLane.Lower); });
            Assert.IsTrue(Says("Li (Braum) claimed the Smith: rams on the lower road"));
            CollectionAssert.Contains(Words(), "Red: 2 rams lower in 10 s");
            Assert.IsEmpty(All("Smith"));
            server.Smith = Smith(isHere: false, red: new SmithRamsSnapshot(SmithLane.Lower, 6_300, 1), blue: new SmithRamsSnapshot(SmithLane.Upper, 6_300, 1));
            Play(6_012, 6_016);
            Assert.IsTrue(Says("Red: 1 ram lower") && Says("Blue: 1 ram upper"));
            server.Smith = null;
            Play(6_302, 6_304);
            Assert.IsFalse(Says("ram lower"));
        }

        /// <summary>Whoever comes in the middle sees what stands, without any of the events before.</summary>
        [Test]
        public void Who_comes_late_sees_it_too()
        {
            Join();
            server.Smith = Smith(1, aim: new Vec2(1, 1));
            Play(Spawn + 600, Spawn + 604);
            Assert.AreEqual(12f, Length(All("Smith Line").Single()), 0.001f);
            Assert.AreEqual(12f, Length(All("Smith Line Fill").Single()), 0.001f, "nobody knows since when, so it is dangerous now");
            Assert.IsTrue(Says("1 of 2 seals   24 s"));

            Join();
            server.Smith = null;
            Play(Spawn - 100, Spawn - 96);
            Assert.IsTrue(Says("The Smith comes in 4"));
            Assert.IsFalse(Says("seals"), "nothing is left of the match before");
        }

        // ---- F ------------------------------------------------------------------------------------------------------------------------------

        private Verb[] Asked() => server.Orders.Where(o => o.Verb == Verb.Claim || o.Verb == Verb.LetGo || o.Verb == Verb.PingLane).Select(o => o.Verb).ToArray();

        /// <summary>Down is a claim and up lets go, however it comes up: by the finger, by another window, or within one frame.</summary>
        [Test]
        public void F_always_lets_go()
        {
            Join();
            server.Smith = Smith(2);
            Play(Spawn + 500, Spawn + 504);
            Keyboard.current.fKey.isPressed = true;
            Keyboard.current.fKey.wasPressedThisFrame = true;
            Play(Spawn + 506, Spawn + 510);
            CollectionAssert.AreEqual(new[] { Verb.Claim }, Asked());
            Assert.IsTrue(screen.Match.HoldsClaim);
            Keyboard.current.fKey.isPressed = false;
            Play(Spawn + 512, Spawn + 516);
            CollectionAssert.AreEqual(new[] { Verb.Claim, Verb.LetGo }, Asked());

            Keyboard.current.fKey.isPressed = true;
            Keyboard.current.fKey.wasPressedThisFrame = true;
            Play(Spawn + 518, Spawn + 522);
            Application.isFocused = false;
            Play(Spawn + 524, Spawn + 528);
            CollectionAssert.AreEqual(new[] { Verb.Claim, Verb.LetGo, Verb.Claim, Verb.LetGo }, Asked());
            Application.isFocused = true;
            Play(Spawn + 530, Spawn + 534);
            Assert.AreEqual(4, Asked().Length, "still held from before, but that is no press");
            Keyboard.current.fKey.isPressed = false;

            Keyboard.current.fKey.wasPressedThisFrame = true;
            Play(Spawn + 536, Spawn + 542);
            CollectionAssert.AreEqual(new[] { Verb.Claim, Verb.LetGo }, Asked().Skip(4));

            server.Smithed(Spawn + 543, SmithEventKind.ClaimBroken, Me, Team.Blue, why: ClaimBreak.EnemyHeroDamage);
            Play(Spawn + 544, Spawn + 546);
            Assert.IsTrue(Says("You were hit. Claim stopped"));
        }

        /// <summary>1 and 2, or a click on the small map, only while he claims. Outside of it they mean nothing.</summary>
        [Test]
        public void Where_the_rams_should_go()
        {
            Join();
            server.Smith = Smith(2);
            Play(Spawn + 500, Spawn + 504);
            Keyboard.current.digit1Key.wasPressedThisFrame = true;
            Play(Spawn + 506, Spawn + 510);
            Assert.IsEmpty(Asked());
            server.Smith = Smith(2, claims: new SmithClaimSnapshot(Me, Spawn + 510, null));
            Play(Spawn + 512, Spawn + 514);
            Keyboard.current.digit2Key.wasPressedThisFrame = true;
            Play(Spawn + 516, Spawn + 520);
            Rect map = Minimap.Place(Camera.main);
            Mouse.current.position.Value = new Vector2(map.center.x, Screen.height - map.y - map.height * 0.25f);
            Mouse.current.leftButton.wasPressedThisFrame = true;
            Play(Spawn + 522, Spawn + 526);
            CollectionAssert.AreEqual(new[] { (int)SmithLane.Lower, (int)SmithLane.Upper }, server.Orders.Where(o => o.Verb == Verb.PingLane).Select(o => o.TargetId));
            server.Smith = Smith(2, claims: new SmithClaimSnapshot(Me, Spawn + 510, SmithLane.Upper));
            Play(Spawn + 528, Spawn + 530);
            Color On(string road) => Engine.Writing.Single(w => w.Text == road).Color;
            Assert.AreEqual(Look.Hollow.r, On("1  upper").r);
            Assert.AreEqual(Look.Parchment.r, On("2  lower").r);
        }

        // ---- the rest -----------------------------------------------------------------------------------------------------------------------

        [Test]
        public void News_name_the_taker()
        {
            Join();
            Play(100, 104);
            server.Announce(104, MatchEventKind.HeroFell, Foe, Foe - 3, 404);
            server.Announce(104, MatchEventKind.HeroFell, Me, Foe + 1, 404);
            server.Announce(104, MatchEventKind.HeroFell, Friend, EntityIds.None, 404);
            Play(106, 108);
            Assert.IsTrue(Says("YOU took RED Jinwoo Bot down"));
            Assert.IsTrue(Says("Li (Braum) took YOU down"));
            Assert.IsTrue(Says("BLUE Braum Bot has fallen"));
            server.Happen(110, 5, EntityIds.Smith, Me, SimEventKind.Damage, 180);
            Assert.AreEqual("the Smith", MatchText.NameOf(EntityIds.Smith, Me));
        }

        /// <summary>A duel has walls, but no Smith and no F.</summary>
        [Test]
        public void A_duel_has_no_smith()
        {
            Join();
            server.Match = null;
            server.Ramparts = new[] { new RampartSnapshot(Team.Red, default, FakeServer.Way(new Vec2(1, 0)), 5_000, 500, 90, 165) };
            Keyboard.current.fKey.wasPressedThisFrame = true;
            Play(100, 104);
            Assert.AreEqual(1, All("Rampart").Length);
            Assert.IsEmpty(All("Smith"));
            Assert.IsEmpty(Asked());
        }

        /// <summary>With all of it at once a frame makes nothing new.</summary>
        [Test]
        public void Nothing_new_on_a_frame()
        {
            Join();
            long Measure()
            {
                for (int i = 0; i < 300; i++) Engine.Frame();
                long before = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 40; i++) Engine.Frame();
                return (GC.GetAllocatedBytesForCurrentThread() - before) / 40;
            }
            Play(Spawn + 300, Spawn + 320);
            long without = Measure();
            server.Smith = Smith(1, new Vec2(1, 1), new SmithReturnSnapshot(Foe, new Vec2(2_000, 0), FakeServer.Way(new Vec2(1, 0)), Spawn + 10_000));
            server.Ramparts = new[] { new RampartSnapshot(Team.Red, default, FakeServer.Way(new Vec2(1, 0)), 5_000, 500, Spawn + 10_000, Spawn + 10_075), new RampartSnapshot(Team.Blue, default, FakeServer.Way(new Vec2(1, 0)), 5_000, 500, Spawn, Spawn + 10_075) };
            Play(Spawn + 322, Spawn + 330);
            long line = Measure();
            server.Smith = Smith(2, claims: new[] { new SmithClaimSnapshot(Me, Spawn + 300, null), new SmithClaimSnapshot(Foe, Spawn + 330, null) });
            Play(Spawn + 332, Spawn + 340);
            long claims = Measure();
            TestContext.Progress.WriteLine($"without {without} bytes, with a line {line}, with claims {claims}");
            // The stand-in engine keeps a list of what is drawn, which may grow once.
            Assert.LessOrEqual(line, without + 64);
            Assert.LessOrEqual(claims, without + 64);
        }
    }
}
