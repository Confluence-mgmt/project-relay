using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Relay.Client;
using Relay.Game.TestKit;
using Relay.Protocol;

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
            }, FakeServer.MatchId, 3, _ => true);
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
