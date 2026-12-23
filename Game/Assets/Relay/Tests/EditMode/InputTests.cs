using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Relay.Client;
using Relay.Game.TestKit;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Game.Tests
{
    public class InputTests
    {
        private const int Me = 1, Friend = 2, Foe = 4, OtherFoe = 5;

        private readonly List<OrderMark> marks = new List<OrderMark>();
        private readonly List<HeroPose> shown = new List<HeroPose>();
        private FakeServer server;
        private MatchClient client;
        private long now;

        [SetUp]
        public void Join()
        {
            marks.Clear();
            now = 0;
            server = new FakeServer();
            client = new MatchClient(server, FakeServer.MatchId, 0);
            server.GiveSeat(0);
            Show(10, FakeServer.Hero(Me, 1_000, 2_000), FakeServer.Hero(Foe, 6_000, 2_000));
        }

        private void Show(int tick, params HeroSnapshot[] moved)
        {
            server.Show(tick, FakeServer.Six(moved));
            client.Update(now);
            Interpolation.At(client.State.Recent, tick, shown);
        }

        // One frame with something pressed in it. Gives back what went to the server in that same frame.
        private CommandIntent[] Press(DuelButtons pressed)
        {
            int before = server.Orders.Count;
            DuelInput.Apply(client, pressed, shown, marks);
            now += 100;
            client.Update(now);
            return server.Orders.Skip(before).ToArray();
        }

        [Test]
        public void Clicks_become_commands()
        {
            // Ground: walk there, and the click shows at once, before any answer.
            CommandIntent order = Press(new DuelButtons { RightClick = true, Cursor = new MapPoint(-3.25f, 4.5f) }).Single();
            Assert.AreEqual(Verb.Move, order.Verb);
            Assert.AreEqual(new Vec2(-3_250, 4_500), new Vec2(order.AimXMm, order.AimYMm));
            OrderMark mark = marks.Single();
            Assert.AreEqual(Verb.Move, mark.Verb);
            Assert.IsTrue(mark.IsTaken);
            Assert.AreEqual(-3.25f, mark.At.X, 0.001f);
            Assert.AreEqual(4.5f, mark.At.Y, 0.001f);

            // An enemy: attack it.
            marks.Clear();
            order = Press(new DuelButtons { RightClick = true, Cursor = new MapPoint(6.3f, 1.8f) }).Single();
            Assert.AreEqual(Verb.AttackTarget, order.Verb);
            Assert.AreEqual(Foe, order.TargetId);
            Assert.AreEqual(Foe, marks.Single().TargetId);

            Assert.AreEqual(Verb.Stop, Press(new DuelButtons { Stop = true }).Single().Verb);
            Assert.AreEqual(Verb.Hold, Press(new DuelButtons { Hold = true }).Single().Verb);
            Assert.IsEmpty(Press(new DuelButtons { Cursor = new MapPoint(1f, 1f) }), "Nothing was pressed.");
        }

        /// <summary>A and then a left click, or shift and a right click. Never both a walk and an attack-move, and the click is nobody else's any more.</summary>
        [Test]
        public void Attack_move()
        {
            var key = new AttackMoveKey();
            var at = new MapPoint(6.3f, 1.8f); // on the enemy: the server picks him
            DuelButtons Read(DuelButtons pressed)
            {
                (pressed.HasCursor, pressed.Cursor) = (true, at);
                key.Read(ref pressed);
                return pressed;
            }

            Assert.IsFalse(Read(new DuelButtons { LeftClick = true }).AttackMove, "nobody asked for it");
            Assert.IsFalse(Read(new DuelButtons { AttackKey = true }).AttackMove);
            Assert.IsTrue(key.IsArmed);
            DuelButtons click = Read(new DuelButtons { LeftClick = true });
            Assert.IsTrue(click.AttackMove && !click.LeftClick && !key.IsArmed);
            CommandIntent order = Press(click).Single();
            Assert.AreEqual((Verb.AttackMove, 0, new Vec2(6_300, 1_800)), (order.Verb, order.TargetId, new Vec2(order.AimXMm, order.AimYMm)));
            Assert.AreEqual((Verb.AttackMove, true), (marks.Single().Verb, marks.Single().IsTaken));

            click = Read(new DuelButtons { RightClick = true, HasShift = true });
            Assert.IsTrue(click.AttackMove && !click.RightClick);
            Assert.AreEqual(Verb.AttackMove, Press(click).Single().Verb);
            Assert.AreEqual(Verb.AttackMove, Press(new DuelButtons { AttackMove = true, MarchTo = new MapPoint(9f, 9f), Cursor = at }).Single().Verb);

            // Any other order takes it back.
            foreach (DuelButtons other in new[] { new DuelButtons { RightClick = true }, new DuelButtons { Stop = true }, new DuelButtons { Hold = true }, new DuelButtons { Q = true }, new DuelButtons { Recall = true } })
            {
                Read(new DuelButtons { AttackKey = true });
                Assert.IsFalse(Read(other).AttackMove);
                Assert.IsFalse(Read(new DuelButtons { LeftClick = true }).AttackMove);
            }
            Read(new DuelButtons { AttackKey = true });
            key.Forget();
            Assert.IsFalse(key.IsArmed);

            // The quick way needs no click.
            key.IsQuick = true;
            Assert.IsTrue(Read(new DuelButtons { AttackKey = true }).AttackMove);
            Assert.IsFalse(key.IsArmed);
        }

        /// <summary>In a duel the button does nothing: there is no home.</summary>
        [Test]
        public void B_goes_home_in_a_whole_match()
        {
            Assert.IsEmpty(Press(new DuelButtons { Recall = true }));
            Assert.IsEmpty(marks);
            server.Match = FakeServer.Units();
            Show(12, FakeServer.Six());
            Assert.AreEqual(Verb.Recall, Press(new DuelButtons { Recall = true }).Single().Verb);
            Assert.IsTrue(marks.Single().IsTaken);
        }

        [Test]
        public void Abilities_become_casts()
        {
            // The hero stands on (1, 2), so the cursor is 3 m east and 4 m south of it.
            var cursor = new MapPoint(4f, -2f);
            var presses = new[]
            {
                (new DuelButtons { Q = true, Cursor = cursor }, Verb.CastQ),
                (new DuelButtons { W = true, Cursor = cursor }, Verb.CastW),
                (new DuelButtons { E = true, Cursor = cursor }, Verb.CastE),
                (new DuelButtons { R = true, Cursor = cursor }, Verb.CastR),
            };
            foreach (var (pressed, verb) in presses)
            {
                CommandIntent order = Press(pressed).Single();
                Assert.AreEqual(verb, order.Verb);
                Assert.AreEqual(new Vec2(3_000, -4_000), new Vec2(order.AimXMm, order.AimYMm), $"aim of {verb}");
                Assert.IsTrue(marks.Last().IsTaken);
            }

            // A refused press says why, in words, for every reason there is.
            foreach (OrderRefusal why in System.Enum.GetValues(typeof(OrderRefusal)))
                Assert.IsNotEmpty(DuelText.Of(why));
            StringAssert.Contains("cooldown", DuelText.Of(OrderRefusal.NotReady));
            StringAssert.Contains("Busy", DuelText.Of(OrderRefusal.Busy));
            StringAssert.Contains("stunned", DuelText.Of(OrderRefusal.Disabled));
        }

        [Test]
        public void A_click_outside_the_map_goes_to_its_edge()
        {
            CommandIntent order = Press(new DuelButtons { RightClick = true, Cursor = new MapPoint(-90f, 41f) }).Single();
            Assert.AreEqual(new Vec2(-Crossroads.HalfWidthMm, Crossroads.HalfHeightMm), new Vec2(order.AimXMm, order.AimYMm));
        }

        [Test]
        public void Only_a_living_enemy_can_be_picked()
        {
            Show(12, FakeServer.Hero(Me, 1_000, 2_000), FakeServer.Hero(Friend, 3_000, 2_000), FakeServer.Hero(Foe, 6_000, 2_000), FakeServer.Hero(OtherFoe, 6_800, 2_000));
            Assert.AreEqual(EntityIds.None, DuelInput.EnemyAt(shown, Team.Blue, new MapPoint(3f, 2f)), "a friend");
            Assert.AreEqual(Foe, DuelInput.EnemyAt(shown, Team.Blue, new MapPoint(6.3f, 2f)), "the nearer one");
            Assert.AreEqual(OtherFoe, DuelInput.EnemyAt(shown, Team.Blue, new MapPoint(6.5f, 2f)), "the nearer one");
            Assert.AreEqual(Foe, DuelInput.EnemyAt(shown, Team.Blue, new MapPoint(6f, 2.9f)), "his head, which covers the ground behind him");
            Assert.AreEqual(EntityIds.None, DuelInput.EnemyAt(shown, Team.Blue, new MapPoint(6f, 1f)), "the ground in front of his feet");

            Show(14, FakeServer.Hero(Foe, 6_000, 2_000, hp: 0));
            Assert.AreEqual(EntityIds.None, DuelInput.EnemyAt(shown, Team.Blue, new MapPoint(6f, 2f)), "a dead one");
        }

        /// <summary>He is drawn a little in the past, so he can be clicked when the newest snapshot no longer has him.</summary>
        [Test]
        public void A_click_on_someone_who_has_just_gone_says_so()
        {
            server.ShowChanges(12, FakeServer.Six().Where(h => h.EntityId != Foe).ToArray());
            client.Update(now);
            Assert.IsEmpty(Press(new DuelButtons { RightClick = true, Cursor = new MapPoint(6f, 2f) }));
            OrderMark mark = marks.Single();
            Assert.IsFalse(mark.IsTaken);
            StringAssert.Contains("not see him", DuelText.NotTaken(client, mark));
        }

        [Test]
        public void Nothing_is_sent_before_the_match_runs()
        {
            server = new FakeServer();
            client = new MatchClient(server, FakeServer.MatchId, 0);
            var click = new DuelButtons { RightClick = true, Q = true, Cursor = new MapPoint(1f, 1f) };
            Assert.IsEmpty(Press(click));
            server.GiveSeat(0);
            Show(0);
            Assert.IsEmpty(Press(click), "Tick 0 waits for the other player.");
            Assert.IsTrue(marks.All(m => !m.IsTaken));
            StringAssert.Contains("not started", DuelText.NotTaken(client, marks[0]));
        }
    }
}
