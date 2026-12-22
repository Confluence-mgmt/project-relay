using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Relay.Client;
using Relay.Content;
using Relay.Game.TestKit;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Game.Tests
{
    /// <summary>What the own hero does shows at once, and once. What comes of it waits for the server (docs/MUST-HOLD.md, line 3).</summary>
    public class OwnHeroTests
    {
        private const int Me = 1, Foe = 4;
        private static readonly Vec2 North = new Vec2(0, 5_000);

        private readonly List<HeroPose> poses = new List<HeroPose>();
        private readonly List<FakeServer> servers = new List<FakeServer>();
        private DuelSession session;
        private long now;

        private FakeServer Server => servers.Last();

        [SetUp]
        public void Begin()
        {
            servers.Clear();
            now = 0;
            HeroDef[] heroes = Enumerable.Repeat(JinwooKit.Practice, WorldState.SeatCount).ToArray();
            session = new DuelSession(() =>
            {
                servers.Add(new FakeServer());
                return Server;
            }, FakeServer.MatchId, 0, _ => true, new OwnHeroRules(heroes, null)); // open ground
            Server.GiveSeat(0);
            Server.Show(100, View());
            Wait(0);
        }

        private static HeroSnapshot[] View(int x = 0, int hp = 1_200) => FakeServer.Six(FakeServer.Hero(Me, x, 0, hp), FakeServer.Hero(Foe, 1_500, 0));

        // Frames of 10 ms, as the screen does them.
        private void Wait(int ms)
        {
            for (long end = now + ms; ; now += 10)
            {
                session.Update(now);
                SnapshotMessage newest = session.Client.State.Newest;
                session.Casts.FollowOwn(session.Client.HeroId, session.Client.Own);
                while (session.Client.State.TryTakeEvent(out var e)) session.Casts.Hear(e, newest);
                if (newest != null) session.Clock.Advance(0.01, newest.Tick);
                session.Casts.Update(newest, session.Clock.Now);
                DrawnHeroes.At(session.Client, session.Clock, poses);
                if (now >= end) return;
            }
        }

        [Test]
        public void It_walks_before_the_server_says_so()
        {
            Assert.IsTrue(session.Client.Move(North));
            Wait(150);
            HeroPose me = poses.Single(p => p.EntityId == Me), foe = poses.Single(p => p.EntityId == Foe);
            Assert.Greater(me.Position.Y, 0.3f);
            Assert.AreEqual(1f, me.Facing.Y, 0.01f);
            Assert.AreEqual(1.5f, foe.Position.X, 0.001f, "Everybody else waits for the server.");
            Assert.IsTrue(me.IsAlive);

            // Dead is what the newest snapshot says, not the one that the others are drawn by.
            Server.Show(106, View(hp: 0));
            Wait(0);
            Assert.IsFalse(poses.Single(p => p.EntityId == Me).IsAlive);
        }

        [Test]
        public void A_cast_starts_once()
        {
            Assert.IsTrue(session.Client.Cast(AbilitySlot.Q, North));
            Wait(100);
            CastShow shown = session.Casts.Casts.Single();
            Assert.AreEqual(AbilitySlot.Q, shown.Slot);
            Assert.AreEqual(1f, shown.Facing.Y, 0.01f);
            int start = shown.StartTick;
            Assert.IsEmpty(session.Casts.Notes, "Nothing is said about hits.");

            // The server took it two ticks later than was guessed.
            Server.Happen(start + 2, 9, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.Q);
            Server.Mine = FakeServer.Own(me =>
            {
                me.Cast = new ActiveCast(9, AbilitySlot.Q, start + 2, Direction.From(North));
                me.Abilities[(int)AbilitySlot.Q] = new AbilityState(0, start + 212, start + 2);
            });
            Server.Show(start + 4, View());
            Wait(100);
            Assert.AreSame(shown, session.Casts.Casts.Single());
            Assert.AreEqual(start, shown.StartTick);

            // His first blow swings by itself, and the event of it does not swing again.
            Wait(100);
            Assert.AreEqual(1, shown.Releases);
            Server.Happen(start + 7, 9, Me, 0, SimEventKind.CastReleased, (int)AbilitySlot.Q);
            Wait(0);
            Assert.AreEqual(1, shown.Releases);
            Assert.AreEqual(1, session.Casts.Casts.Count);
        }

        [Test]
        public void A_cast_that_the_server_refused_goes_away()
        {
            Assert.IsTrue(session.Client.Cast(AbilitySlot.Q, North));
            Wait(100);
            Assert.AreEqual(1, session.Casts.Casts.Count);
            // It has read the order, and there is no cast.
            Server.Mine = FakeServer.Own(me => me.Abilities[(int)AbilitySlot.Q] = new AbilityState(0, 300, 90));
            Server.RefuseOrder(1, OrderRefusal.NotReady);
            Server.Show(104, View());
            Wait(50);
            Assert.IsEmpty(session.Casts.Casts);
        }

        [Test]
        public void A_windup_starts_once()
        {
            Assert.IsTrue(session.Client.Attack(Foe));
            Wait(100);
            WindupShow shown = session.Casts.Windups.Single();
            Assert.AreEqual((Me, Foe), (shown.SourceId, shown.TargetId));
            int start = shown.StartTick;
            Server.Happen(start + 1, 9, Me, Foe, SimEventKind.AttackStarted);
            Server.Mine = FakeServer.Own(me =>
            {
                me.Order = OrderKind.Attack;
                me.OrderTargetId = Foe;
            });
            Server.Show(start + 2, FakeServer.Six(FakeServer.Hero(Me, 0, 0, windup: new WindupSnapshot(9, Foe, start + 1, start + 7)), FakeServer.Hero(Foe, 1_500, 0)));
            Wait(50);
            Assert.AreEqual(start, session.Casts.Windups.Single().StartTick);
            Wait(150);
            Assert.IsEmpty(session.Casts.Windups);
            Assert.AreEqual(shown.ReleaseTick, session.Casts.LastPunch(Me));

            // Only now the server tells of the hit. It takes the HP and does not swing the fist again.
            Server.Happen(start + 7, 9, Me, Foe, SimEventKind.Damage, 100);
            Wait(0);
            Assert.AreEqual(shown.ReleaseTick, session.Casts.LastPunch(Me));
            Assert.AreEqual("-100", session.Casts.Notes.Single().Text);
        }

        [Test]
        public void A_guard_is_the_servers_word()
        {
            Assert.IsTrue(session.Client.Cast(AbilitySlot.W, North));
            Wait(150);
            Assert.IsEmpty(session.Casts.Casts);
            Server.Happen(103, 9, Me, 0, SimEventKind.CastStarted, (int)AbilitySlot.W);
            Wait(0);
            Assert.AreEqual(AbilitySlot.W, session.Casts.Casts.Single().Slot);
        }

        [Test]
        public void Corrections_can_be_read()
        {
            StringAssert.StartsWith("own hero: 0 corrected, 0 snapped", DuelText.Corrections(session));
            Wait(100);
            Server.Show(104, View(x: 200));
            Wait(0);
            Assert.AreEqual("own hero: 1 corrected, 0 snapped, last 200 mm", DuelText.Corrections(session));
            Server.Show(106, View(x: 9_200));
            Wait(0);
            Assert.AreEqual("own hero: 2 corrected, 1 snapped, last 9000 mm (snap)", DuelText.Corrections(session));

            // The next match has its own hero and counts from nothing.
            MatchClient old = session.Client;
            Server.Finish(MatchOutcome.BlueWins, 107);
            Wait(0);
            Assert.IsTrue(session.PlayAgain());
            Assert.IsNull(session.LastCorrection);
            Assert.IsNull(DuelText.Corrections(session));
            Assert.AreNotSame(old.Own, session.Client.Own);
            Assert.IsFalse(session.Client.Own.IsKnown);
        }

        [Test]
        public void The_kit_comes_from_the_start_script()
        {
            Assert.IsFalse(LaunchOptions.Read(new[] { "Relay.exe" }).IsPractice);
            Assert.IsFalse(LaunchOptions.Read(new[] { "Relay.exe", "-relay-kit", "real" }).IsPractice);
            Assert.IsTrue(LaunchOptions.Read(new[] { "Relay.exe", "-relay-kit", "practice" }).IsPractice);
            Assert.IsTrue(DuelRules.Of(true).Heroes.All(h => h == JinwooKit.Practice));
            Assert.IsTrue(DuelRules.Of(false).Heroes.All(h => h == JinwooKit.Hero));
            Assert.AreSame(MatchMaps.Crossroads.Map, DuelRules.Of(true).Map);
        }
    }
}
