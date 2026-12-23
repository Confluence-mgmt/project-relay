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
    /// <summary>T-121: the Smith, his claim and his rams.</summary>
    public class SmithViewTests : SmithStage
    {
        /// <summary>He is announced, he stands there with two seals, and his line turns, stops, fills and is as wide and as long as what hits.</summary>
        [Test]
        public void Shows_what_he_does()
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
            Assert.IsTrue(Words().Contains("Li (Braum) claims for red, lower road"));
            Play(Spawn + 832, Spawn + 854);
            Assert.Greater(All("Red Claim").Length, early);
            // Of one that is not seen only the arc.
            six = six.Where(h => h.EntityId != Foe + 1).ToArray();
            Play(Spawn + 856, Spawn + 858);
            for (int i = 0; i < 20; i++) Engine.Frame();
            Assert.IsEmpty(All("Claim Tie"));
            Assert.IsNotEmpty(All("Red Claim"));

            // A person of the own side, and a bot, whose name says it already.
            server.Change(FakeServer.Three((4, SeatHolder.Player, "Li"), (1, SeatHolder.Player, "Ann")));
            server.Smith = Smith(2, claims: new SmithClaimSnapshot(Friend, Spawn + 860, null));
            Play(Spawn + 862, Spawn + 870);
            Assert.IsTrue(Words().Contains("Ann (Braum) claims for blue"));
            server.Change(FakeServer.Three((4, SeatHolder.Player, "Li")));
            server.Smith = Smith(2, claims: new SmithClaimSnapshot(Foe, Spawn + 872, null));
            Play(Spawn + 874, Spawn + 880);
            Assert.IsTrue(Words().Contains("RED Jinwoo Bot claims"));

            // Both at once: two arcs, one outside the other, and the first one's name.
            server.Smith = Smith(2, claims: new[] { new SmithClaimSnapshot(Me, Spawn + 900, null), new SmithClaimSnapshot(Foe + 1, Spawn + 910, null) });
            Put(FakeServer.Hero(Me, 2_000, 0));
            Play(Spawn + 912, Spawn + 940);
            Assert.IsNotEmpty(All("Blue Claim"));
            Assert.IsNotEmpty(All("Red Claim"));
            Assert.Greater(Out(All("Red Claim")[0]), Out(All("Blue Claim")[0]) + 0.3f);
            // Without colours: the blue arc is whole, and the red one has gaps.
            Assert.AreEqual(0, Gaps("Blue Claim"));
            Assert.Greater(Gaps("Red Claim"), 5);

            float Out(DrawnShape part) => (End(part) - Begin(part)).magnitude;
            int Gaps(string arc)
            {
                float[] at = All(arc).Select(p => (float)(Math.Atan2((End(p) - Begin(p)).x, (End(p) - Begin(p)).z) * 180 / Math.PI + 360) % 360f).OrderBy(a => a).ToArray();
                return at.Skip(1).Zip(at, (next, one) => next - one).Count(step => step > 8f);
            }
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

            // A line ends where the wave does, at the forest.
            server.Smith = Smith(1, aim: new Vec2(0, 1));
            Play(Spawn + 606, Spawn + 608);
            float free = screen.Session.Casts.FreeWay(default, new MapPoint(0f, 1f), SmithWaves.Strike.RangeMm);
            Assert.Less(free, 11.5f);
            Assert.AreEqual(free, Length(All("Smith Line").Single()), 0.001f);

            Join();
            server.Smith = null;
            Play(Spawn - 100, Spawn - 96);
            Assert.IsTrue(Says("The Smith comes in 4"));
            Assert.IsFalse(Says("seals"), "nothing is left of the match before");
        }

        private Verb[] Asked() => server.Orders.Where(o => o.Verb == Verb.Claim || o.Verb == Verb.LetGo || o.Verb == Verb.PingLane).Select(o => o.Verb).ToArray();

        /// <summary>Down is a claim and up lets go, however it comes up: by the finger, by another window, or within one frame.</summary>
        [Test]
        public void F_and_letting_go()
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

        /// <summary>That a foe's claim was broken is nothing that happened to me.</summary>
        [Test]
        public void A_claim_of_another_that_breaks()
        {
            Join();
            server.Smith = Smith(2);
            Play(Spawn + 500, Spawn + 504);
            server.Smithed(Spawn + 505, SmithEventKind.ClaimBroken, Foe + 1, Team.Red, why: ClaimBreak.EnemyHeroDamage);
            Play(Spawn + 506, Spawn + 508);
            Assert.IsFalse(Says("Claim stopped"));
        }

        /// <summary>Still held when the next match begins: that one knows nothing of it, so there is nothing to let go.</summary>
        [Test]
        public void F_held_into_the_next_match()
        {
            Join();
            server.Smith = Smith(2);
            Play(Spawn + 500, Spawn + 504);
            Keyboard.current.fKey.isPressed = Keyboard.current.fKey.wasPressedThisFrame = true;
            Play(Spawn + 506, Spawn + 510);
            Assert.IsTrue(screen.Match.HoldsClaim);
            Join();
            Assert.IsFalse(screen.Match.HoldsClaim);
            Play(100, 104);
            Keyboard.current.fKey.isPressed = false;
            Play(106, 110);
            Assert.IsEmpty(Asked());
        }

        /// <summary>A window over the game that takes everything also takes F: who can no longer hold it lets go, and no road is told.</summary>
        [Test]
        public void F_under_a_window()
        {
            Join();
            var window = new Taker();
            screen.Windows.Add(window);
            server.Smith = Smith(2, claims: new SmithClaimSnapshot(Me, Spawn + 500, null));
            Play(Spawn + 502, Spawn + 504);
            Keyboard.current.fKey.isPressed = Keyboard.current.fKey.wasPressedThisFrame = true;
            Play(Spawn + 506, Spawn + 510);
            window.TakesAll = true;
            Play(Spawn + 512, Spawn + 516);
            Keyboard.current.fKey.wasPressedThisFrame = Keyboard.current.digit1Key.wasPressedThisFrame = true;
            Play(Spawn + 518, Spawn + 522);
            CollectionAssert.AreEqual(new[] { Verb.Claim, Verb.LetGo }, Asked());
        }

        private sealed class Taker : IGameWindow
        {
            public bool TakesAll;
            public void Update(Camera view, float now) { }
            public void Filter(ref DuelButtons pressed, Camera view) => pressed = TakesAll ? new DuelButtons() : pressed;
            public void Draw(HudPen pen, Camera view) { }
            public void Forget() { }
        }

        /// <summary>Who has held F since before the Smith knelt gets no claim (ruling R27), so he is told to press again.</summary>
        [Test]
        public void An_old_press_is_told()
        {
            Join();
            server.Smith = Smith(1);
            Play(Spawn + 500, Spawn + 502);
            Keyboard.current.fKey.isPressed = Keyboard.current.fKey.wasPressedThisFrame = true;
            Engine.Frame();
            server.Smith = Smith(2);
            Play(Spawn + 504, Spawn + 508);
            Assert.IsTrue(Words().Contains("Hold") && !Words().Contains("Again"), "the answer may still come");
            Play(Spawn + 510, Spawn + 540);
            Assert.IsTrue(Words().Contains("Again") && !Words().Contains("Hold"));
            Keyboard.current.fKey.isPressed = false;
            Engine.Frame();
            Engine.Frame();
            Assert.IsTrue(Words().Contains("Hold"));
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

        /// <summary>A ring on the small map while he stands, and a full one when he can be claimed. The rows of the overtime do not lie on his.</summary>
        [Test]
        public void On_the_small_map_and_in_overtime()
        {
            Join();
            Play(Spawn - 700, Spawn - 698);
            int without = Brass();
            server.Smith = Smith(1);
            Play(Spawn + 100, Spawn + 104);
            Assert.AreEqual((without + 1, 1), (Brass(), Hollows()));
            server.Smith = Smith(2);
            Play(Spawn + 106, Spawn + 110);
            Assert.AreEqual((without + 1, 0), (Brass(), Hollows()));

            float early = Line().y;
            MatchSnapshot plain = FakeServer.Units();
            server.Match = new MatchSnapshot(0, new MatchPhase(MatchStatus.Overtime, Team.Red, 30), plain.Timers, plain.Returns, plain.Units);
            Play(Spawn + 112, Spawn + 116);
            Assert.Greater(Line().y, early);
            foreach (DrawnBox other in Engine.Writing.Where(w => !string.IsNullOrEmpty(w.Text) && !w.Text.StartsWith("The Smith kneels   "))) Assert.IsTrue(other.Place.yMax <= Line().y || other.Place.y >= Line().yMax || other.Place.xMax <= Line().x || other.Place.x >= Line().xMax, other.Text);

            Rect Line() => Engine.Writing.Single(w => w.Text != null && w.Text.StartsWith("The Smith kneels   ")).Place;
            int Brass() => OnMap(Look.Brass, 22f);
            int Hollows() => OnMap(Look.Hollow, 14f);
            int OnMap(Color color, float size)
            {
                Rect map = Minimap.Place(Camera.main);
                return Engine.Writing.Count(w => w.Color.r == color.r && w.Color.g == color.g && Mathf.Abs(w.Place.width - w.Place.height) < 0.01f && Mathf.Abs(w.Place.width - size * HudPen.ScaleOf(Camera.main)) < 3f && Mathf.Abs(w.Place.center.x - map.center.x) + Mathf.Abs(w.Place.center.y - map.center.y) < 1f);
            }
        }

        /// <summary>A duel has walls, but no Smith and no F.</summary>
        [Test]
        public void A_duel_has_no_smith()
        {
            Join();
            server.Match = null;
            server.Ramparts = new[] { new RampartSnapshot(Team.Red, default, FakeServer.Way(new Vec2(1, 0)), 5_000, 500, 90, 165) };
            Play(100, 104);
            Keyboard.current.fKey.wasPressedThisFrame = true;
            Play(106, 110);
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

        [Test]
        public void ZShopAndClaim()
        {
            Join(); var made = new MadeUpShop(); var shop = new ShopScreen(() => made); screen.Windows.Add(shop);
            server.Smith = Smith(2, claims: new SmithClaimSnapshot(Me, Spawn + 500, null)); Play(Spawn + 502, Spawn + 504);
            Keyboard.current.pKey.wasPressedThisFrame = true; Engine.Frame(); Engine.Frame();
            TestContext.Progress.WriteLine($"ZZ shop open {shop.Window.IsShown}");
            Keyboard.current.fKey.isPressed = Keyboard.current.fKey.wasPressedThisFrame = true; Play(Spawn + 506, Spawn + 510);
            Keyboard.current.digit1Key.wasPressedThisFrame = true; Play(Spawn + 512, Spawn + 514);
            Rect map = Minimap.Place(Camera.main);
            Mouse.current.position.Value = new Vector2(map.center.x, Screen.height - map.yMax + 3f); Mouse.current.leftButton.wasPressedThisFrame = true; Play(Spawn + 516, Spawn + 518);
            Keyboard.current.fKey.isPressed = false; Play(Spawn + 520, Spawn + 524);
            TestContext.Progress.WriteLine($"ZZ with the shop open: {string.Join(",", Asked())} bought {string.Join(",", made.Asked)}");
        }
    }
}
