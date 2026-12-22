using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Relay.Client;
using Relay.Game.TestKit;
using Relay.Protocol;
using Relay.Sim;

namespace Relay.Game.Tests
{
    public class SessionTests
    {
        private readonly List<FakeServer> servers = new List<FakeServer>();
        private DuelSession session;

        [SetUp]
        public void Open()
        {
            servers.Clear();
            session = new DuelSession(() =>
            {
                servers.Add(new FakeServer());
                return servers.Last();
            }, FakeServer.MatchId, 3, _ => true, null);
        }

        [Test]
        public void It_keeps_asking_until_a_server_has_room()
        {
            servers[0].Refuse(JoinRefusal.MatchOver);
            session.Update(0);
            StringAssert.Contains("closing", session.Problem);
            session.Update(DuelSession.RetryMs - 1);
            Assert.AreEqual(1, servers.Count);
            session.Update(DuelSession.RetryMs);
            Assert.AreEqual(2, servers.Count);

            servers[1].GiveSeat(3);
            servers[1].Show(0, FakeServer.Six());
            session.Update(DuelSession.RetryMs + 1);
            Assert.AreEqual(ClientStatus.Playing, session.Client.Status);
            Assert.IsNull(session.Problem);
            StringAssert.Contains("Waiting for the other player", DuelText.Status(session));

            // The connection breaks, and it comes back by itself.
            servers[1].Hang();
            session.Update(5_000);
            StringAssert.Contains("lost", DuelText.Status(session));
            session.Update(5_000 + DuelSession.RetryMs);
            Assert.AreEqual(3, servers.Count);
        }

        [Test]
        public void Another_version_is_said_once_and_for_all()
        {
            servers[0].Refuse(JoinRefusal.WrongRules);
            for (int i = 0; i < 10; i++) session.Update(i * DuelSession.RetryMs);
            Assert.AreEqual(1, servers.Count);
            Assert.IsTrue(session.IsHopeless);
            StringAssert.Contains("rules", DuelText.Status(session));
        }

        [Test]
        public void Enter_starts_the_next_match_only_after_this_one()
        {
            servers[0].GiveSeat(3);
            servers[0].Show(10, FakeServer.Six());
            session.Update(0);
            Assert.IsFalse(session.PlayAgain());
            servers[0].Finish(MatchOutcome.RedWins, 11);
            servers[0].Hang();
            session.Update(100);
            session.Update(90_000);
            Assert.AreEqual(ClientStatus.Finished, session.Client.Status, "The result stays on the screen.");
            Assert.AreEqual(1, servers.Count);

            Assert.IsTrue(session.PlayAgain());
            Assert.AreEqual(2, servers.Count);
            Assert.IsNull(session.Client.State.Result);
        }

        /// <summary>Everything a match leaves on the screen: clock, casts, windups, shots, cooldowns, a waiting skill. And the same after a lost connection.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void A_new_match_forgets_the_old_one(bool isFinished)
        {
            const int me = 4, foe = 1;
            servers[0].GiveSeat(3);
            servers[0].Mine = FakeServer.Own(h => h.Abilities[0] = new AbilityState(0, 1_100, 0));
            servers[0].Show(900, FakeServer.Six());
            session.Update(0);
            session.Clock.Advance(0, 900);
            session.Picture.Follow(900, 0);
            SnapshotMessage last = session.Client.State.Newest;
            servers[0].Happen(899, 5, me, 0, SimEventKind.CastStarted, (int)AbilitySlot.Q);
            servers[0].Happen(899, 6, foe, me, SimEventKind.AttackStarted);
            servers[0].Happen(899, 7, foe, 0, SimEventKind.CastReleased, (int)AbilitySlot.R);
            servers[0].Happen(899, 8, foe, me, SimEventKind.Damage, 10);
            session.Update(1);
            while (session.Client.State.TryTakeEvent(out var e)) session.Casts.Hear(e, last);
            session.Own.Read(last, me, 900);
            session.Waiting.Order(Verb.CastW, last, null, 0);
            Assert.AreEqual((1, 1, 1, 4), (session.Casts.Casts.Count, session.Casts.Shots.Count, session.Casts.Notes.Count, session.Own.Buttons.Count));
            Assert.AreEqual(900, session.Clock.Now);
            DuelSession old = session;
            var before = (old.Client, old.Clock, old.Casts, old.Own, old.Waiting);

            if (isFinished) servers[0].Finish(MatchOutcome.BlueWins, 901);
            servers[0].Hang();
            session.Update(100);
            if (isFinished) Assert.IsTrue(session.PlayAgain());
            else session.Update(100 + DuelSession.RetryMs);

            Assert.AreEqual(2, servers.Count);
            Assert.AreNotSame(before.Client, session.Client);
            Assert.IsNull(session.Client.State.Newest);
            Assert.IsNull(session.Client.State.Result);
            Assert.AreEqual(0, session.Clock.Now);
            Assert.AreEqual(0, session.Picture.Now);
            Assert.AreEqual(0, session.Casts.Casts.Count + session.Casts.Shots.Count + session.Casts.Windups.Count + session.Casts.Notes.Count);
            Assert.Less(session.Casts.LastHit(me), 0);
            Assert.IsEmpty(session.Own.Buttons);
            Assert.IsNull(session.Waiting.Slot);

            // And the new one starts at its own beginning, not where the old one ended.
            servers[1].GiveSeat(3);
            servers[1].Show(2, FakeServer.Six());
            session.Update(5_000);
            Assert.IsNull(session.Problem);
            session.Clock.Advance(1 / 60.0, session.Client.State.Newest.Tick);
            Assert.AreEqual(2, session.Clock.Now);
            session.Own.Read(session.Client.State.Newest, me, session.Clock.Now);
            Assert.IsTrue(session.Own.Buttons.All(b => b.IsReady));
        }

        [Test]
        public void Options_come_from_the_command_line()
        {
            LaunchOptions none = LaunchOptions.Read(new[] { "Relay.exe" });
            Assert.IsNull(none.Seat);
            Assert.AreEqual(47600, none.Port);
            Assert.AreEqual(1UL, none.MatchId);
            Assert.IsNull(none.Place);

            LaunchOptions all = LaunchOptions.Read(new[] { "Relay.exe", "-relay-seat", "3", "-relay-port", "47601", "-relay-match", "9", "-relay-place", "right" });
            Assert.AreEqual(3, all.Seat);
            Assert.AreEqual(47601, all.Port);
            Assert.AreEqual(9UL, all.MatchId);
            Assert.AreEqual("right", all.Place);

            LaunchOptions wrong = LaunchOptions.Read(new[] { "Relay.exe", "-relay-seat", "6", "-relay-port", "x", "-relay-place", "up", "-relay-match" });
            Assert.IsNull(wrong.Seat);
            Assert.AreEqual(47600, wrong.Port);
            Assert.IsNull(wrong.Place);
        }

        [TestCase("left", 0)]
        [TestCase("right", 960)]
        public void Two_windows_fit_side_by_side(string place, int x)
        {
            var (size, position) = WindowPlace.Fit(place, new UnityEngine.RectInt(0, 0, 1920, 1040));
            Assert.AreEqual(x, position.x);
            Assert.LessOrEqual(size.x, 960);
            Assert.Greater(size.x, 900);
            Assert.AreEqual(16f / 9f, (float)size.x / size.y, 0.01f);
            Assert.GreaterOrEqual(position.y, 0);
            Assert.LessOrEqual(position.y + size.y, 1040);
        }
    }
}
