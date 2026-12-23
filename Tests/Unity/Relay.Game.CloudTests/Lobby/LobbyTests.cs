using System.Linq;
using NUnit.Framework;
using Relay.Client.Rooms;
using Relay.Game.TestKit;
using Relay.Protocol;
using UnityEngine.InputSystem;

namespace Relay.Game.Tests
{
    /// <summary>T-125: from the start to a match and back, with the real rules of a room and a made-up service around them.</summary>
    public class LobbyTests
    {
        private LobbyRig rig;

        [SetUp]
        public void OpenGame() => rig = new LobbyRig();

        [TearDown]
        public void CloseGame() => rig.Close();

        /// <summary>A code for a friend, seats, ready, a hero, the match, its result, and all of it once more. Only by what is written on the screen.</summary>
        [Test]
        public void There_and_back()
        {
            rig.Click("Play with friends");
            rig.Click("Create a room");
            string code = rig.Rooms.Room.Code;
            foreach (char letter in code) CollectionAssert.Contains(rig.Words, letter.ToString());
            Assert.AreEqual("Done", $"{rig.Rooms.Join("Mia", code)}");
            rig.Frames();
            CollectionAssert.Contains(rig.Words, "Mia");
            CollectionAssert.Contains(rig.Words, "4 seats are free");
            rig.Click("Fill with bots");

            for (int match = 1; match <= 2; match++)
            {
                rig.Click("Start");
                Assert.AreEqual(LobbyScreen.Ready, rig.Window.Screen);
                rig.Rooms.Do("Mia", RoomAction.Accept);
                rig.Frames();
                Assert.AreEqual(LobbyScreen.Pick, rig.Window.Screen);
                rig.Click("Kite", 0);
                rig.Click("Lock in");
                rig.Rooms.Do("Mia", RoomAction.LockHero, hero: "jinwoo");
                rig.Frames(5);
                Assert.AreEqual(LobbyScreen.Loading, rig.Window.Screen);
                Assert.AreEqual(match, rig.Servers.Count, "once into each match");
                CollectionAssert.AreEqual(rig.Rooms.Passes.Last().Token.ToArray(), rig.Server.Joined.Token.ToArray(), "with what lets him in");

                rig.Server.GiveSeat(0, FakeServer.Three((1, SeatHolder.Player, "Mia")));
                rig.Rooms.AllLoaded();
                rig.Server.Show(200, FakeServer.Six());
                rig.Frames();
                Assert.AreEqual(LobbyScreen.Match, rig.Window.Screen);
                CollectionAssert.DoesNotContain(rig.Words, "Leave match");
                if (match == 2) break;

                rig.Server.Finish(MatchOutcome.BlueWins, 14_100, FinishReason.CoreDestroyed);
                rig.Rooms.End(RoomSide.West);
                rig.Frames();
                CollectionAssert.Contains(rig.Words, "VICTORY");
                rig.Click("Play again");
                Assert.AreEqual(LobbyScreen.Result, rig.Window.Screen, "Mia has not chosen yet");
                rig.Rooms.Do("Mia", RoomAction.PlayAgain);
                rig.Frames();
                Assert.AreEqual((LobbyScreen.Room, code), (rig.Window.Screen, rig.Rooms.Room.Code), "the same room");
                Assert.IsNull(rig.Duel.Session, "nothing of the match is left");
            }

            rig.Press(Key.Escape);
            rig.Click("Leave match");
            Assert.AreEqual(LobbyScreen.Menu, rig.Window.Screen, "it asks once more");
            rig.Click("Really? Press again");
            Assert.AreEqual(LobbyScreen.Start, rig.Window.Screen);
            Assert.IsNull(rig.Duel.Session);
            rig.Click("Go back into your match");
            Assert.AreEqual(3, rig.Servers.Count, "in again, with a new pass");
        }

        /// <summary>One press, and the rest goes by itself up to the choice of a hero.</summary>
        [Test]
        public void Practice_is_one_button()
        {
            rig.Click("Practice against bots");
            rig.Click("Strong");
            rig.Click("Play");
            rig.Frames(6);
            Assert.AreEqual((LobbyScreen.Pick, 2), (rig.Window.Screen, rig.Rooms.OpenedWithLevel.Value));
        }
    }
}
