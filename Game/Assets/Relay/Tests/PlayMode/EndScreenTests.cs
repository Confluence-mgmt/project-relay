using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using Relay.Client;
using Relay.Game.TestKit;
using Relay.Protocol;
using Relay.Sim;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Relay.Game.Tests
{
    /// <summary>The end of a match in the real Boot scene, with the real letters. Any error in the log fails it.</summary>
    public class EndScreenTests
    {
        [UnityTest]
        public IEnumerator The_table_the_end_and_again()
        {
            yield return SceneManager.LoadSceneAsync("Boot");
            yield return null;
            foreach (Face face in Enum.GetValues(typeof(Face))) Assert.IsTrue(Look.FontOf(face) != null, $"no letters for {face}");

            var screen = UnityEngine.Object.FindAnyObjectByType<DuelScreen>();
            FakeServer server = null;
            screen.Join(() => server = new FakeServer { Match = FakeServer.Units() }, 0);
            FakeServer first = server;
            server.GiveSeat(0, FakeServer.Three((4, SeatHolder.Player, "Li")));
            // The table is there while everybody waits for the start.
            server.Show(0, FakeServer.Six());
            yield return null;
            yield return null;
            server.Show(100, FakeServer.Six());
            server.Announce(100, MatchEventKind.HeroFell, 5, amount: 400);
            yield return null;
            server.Score(true, Enumerable.Repeat(new ScoreEntry(3, 1, 2, 80, new FinalScore(2, 9_000, 4_000)), 6).ToArray());
            server.Finish(MatchOutcome.BlueWins, 2_100, FinishReason.CoreDestroyed);
            for (int i = 0; i < 5; i++) yield return null;
            Assert.AreEqual(ClientStatus.Finished, screen.Session.Client.Status);
            Assert.AreEqual((int?)1, screen.Match.Panel.Scores.Of(4).Deaths);

            Assert.IsTrue(screen.Session.PlayAgain());
            yield return null;
            Assert.AreNotSame(first, server);
            Assert.AreEqual(ChannelState.Closed, first.State);
            Assert.AreEqual(ChannelState.Open, server.State);
            LogAssert.NoUnexpectedReceived();
        }
    }
}
