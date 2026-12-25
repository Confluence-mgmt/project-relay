using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Relay.Client.Rooms;
using Relay.Game.TestKit;
using Relay.Protocol;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityStandIns;

namespace Relay.Game.Tests
{
    /// <summary>What goes wrong in the hands of a player: a key too many, a click too many, and a service that never comes back.</summary>
    public partial class LobbyTests
    {
        private bool Has(LobbyButton button) => rig.Window.Spots.Any(s => s.Button == button && !s.IsOff);

        // ---- the keys while he writes ----------------------------------------------------------------------------------------------------

        /// <summary>The game itself shows a code as "KMP 493", so he types it like that.</summary>
        [Test]
        public void A_space_is_no_button_on_the_page_with_the_code()
        {
            rig.Click("Play with friends");
            rig.Press(Key.Space);
            Assert.AreEqual(LobbyScreen.Friends, rig.Window.Screen, "before the first letter");
            Keyboard.current.Type("KMP ");
            rig.Press(Key.Space);
            Assert.AreEqual((LobbyScreen.Friends, "KMP"), (rig.Window.Screen, rig.Window.Typed));
            rig.Press(Key.Tab);
            rig.Press(Key.Space);
            Assert.AreEqual((LobbyScreen.Friends, "KMP"), (rig.Window.Screen, rig.Window.Typed), "not even where the keys are");
        }

        [Test]
        public void Enter_only_joins_when_something_is_typed()
        {
            string code = rig.Rooms.OpenFor("Mia");
            rig.Click("Play with friends");
            Keyboard.current.Type("O");
            rig.Press(Key.Enter);
            Assert.AreEqual(LobbyScreen.Friends, rig.Window.Screen, "a letter that no code has is typed too");
            Keyboard.current.Type(code.Substring(0, 4));
            rig.Press(Key.Enter);
            Assert.AreEqual(LobbyScreen.Friends, rig.Window.Screen, "half a code");
            for (int i = 0; i < 6; i++)
            {
                rig.Press(Key.Tab);
                rig.Press(Key.Enter);
                Assert.AreEqual((LobbyScreen.Friends, code.Substring(0, 4), false), (rig.Window.Screen, rig.Window.Typed, rig.Window.IsCodeHidden), "wherever the keys are");
            }
            Keyboard.current.Type(code.Substring(4));
            rig.Press(Key.Enter);
            Assert.AreEqual((LobbyScreen.Room, code), (rig.Window.Screen, rig.Rooms.Room?.Code));
        }

        /// <summary>For people who stream: before he is in a room is just when others would like to come in.</summary>
        [Test]
        public void The_code_can_be_hidden_while_he_types_it()
        {
            string code = rig.Rooms.OpenFor("Mia");
            Type(code);
            StringAssert.Contains(code, string.Concat(rig.Words.Where(w => w.Length == 1)));
            foreach (DrawnBox line in Engine.Writing.Where(w => w.Text == "Hide code")) Assert.LessOrEqual(Probe.WidthOf(line), line.Place.width, line.Text);
            rig.Click("Hide code");
            foreach (char letter in code) CollectionAssert.DoesNotContain(rig.Words, letter.ToString());
            Assert.AreEqual(6, rig.Words.Count(w => w == "•"));
            rig.Click("Show code");
            StringAssert.Contains(code, string.Concat(rig.Words.Where(w => w.Length == 1)));
            rig.Click("Hide code");
            rig.Click("Join");
            Assert.AreEqual(LobbyScreen.Room, rig.Window.Screen);
            foreach (char letter in code) CollectionAssert.DoesNotContain(rig.Words, letter.ToString(), "and it stays hidden");
        }

        // ---- double clicks ---------------------------------------------------------------------------------------------------------------

        [Test]
        public void A_double_click_is_one_press()
        {
            rig.DoubleClick("Play with friends");
            Assert.AreEqual(LobbyScreen.Friends, rig.Window.Screen, "no room of his own");
            rig.Click("Create a room");
            rig.Rooms.Join("Mia", rig.Rooms.Room.Code);
            rig.Frames();
            rig.DoubleClick("Take out");
            Assert.AreEqual(2, rig.Rooms.Room.Count(s => s.Kind == SeatKind.Player), "Mia is still there");
            rig.Click("Fill with bots");
            rig.Click("Start");
            rig.Rooms.Do("Mia", RoomAction.Accept);
            rig.Frames();
            rig.DoubleClick("Leave");
            Assert.AreEqual(LobbyScreen.Pick, rig.Window.Screen);
            rig.Click("Really? Press again");
            Assert.AreEqual(LobbyScreen.Start, rig.Window.Screen, "but the second press works");
        }

        [Test]
        public void A_double_click_does_not_leave_the_match()
        {
            StartPlaying(true);
            rig.Press(Key.Escape);
            rig.DoubleClick("Leave match");
            Assert.AreEqual(LobbyScreen.Menu, rig.Window.Screen);
            // Two quick presses of a key are the same.
            rig.Frames(320);
            CollectionAssert.Contains(rig.Words, "Leave match", "it has forgotten the first");
            rig.Press(Key.UpArrow);
            for (int i = 0; i < 4 && !rig.Window.Spots.Any(s => s.Button == LobbyButton.LeaveMatch && rig.Window.IsFocus(s)); i++) rig.Press(Key.DownArrow);
            rig.Press(Key.Enter);
            rig.Press(Key.Enter);
            Assert.AreEqual(LobbyScreen.Menu, rig.Window.Screen);
            rig.Frames(35);
            rig.Press(Key.Enter);
            Assert.AreEqual(LobbyScreen.Start, rig.Window.Screen);
        }

        /// <summary>He wanted to click on something in the room, and in that moment the question came up.</summary>
        [Test]
        public void A_page_that_has_just_come_takes_no_click()
        {
            Type(rig.Rooms.OpenFor("Mia"));
            rig.Click("Join");
            rig.Frames(60);
            rig.Rooms.Do("Mia", RoomAction.FillWithBots);
            rig.Rooms.Do("Mia", RoomAction.StartCheck);
            rig.Frames();
            Assert.AreEqual(LobbyScreen.Ready, rig.Window.Screen);
            DrawnBox no = Engine.Writing.Single(w => w.Text == "Not now");
            rig.ClickAtOnce(no.Place.center);
            Assert.AreEqual(LobbyScreen.Ready, rig.Window.Screen);
            rig.Click("Not now");
            Assert.AreEqual(LobbyScreen.Room, rig.Window.Screen);
        }

        // ---- the ready check -------------------------------------------------------------------------------------------------------------

        [Test]
        public void The_ready_check_closes_the_settings()
        {
            Type(rig.Rooms.OpenFor("Mia"));
            rig.Click("Join");
            rig.Click("Settings");
            Assert.IsTrue(rig.Settings.IsShown);
            rig.Rooms.Do("Mia", RoomAction.FillWithBots);
            rig.Rooms.Do("Mia", RoomAction.StartCheck);
            rig.Frames();
            Assert.AreEqual((LobbyScreen.Ready, false), (rig.Window.Screen, rig.Settings.IsShown));
            rig.Click("Ready");
            Assert.IsTrue(rig.Rooms.Room.You.HasSaidYes);
        }

        // ---- the service does not come back ----------------------------------------------------------------------------------------------

        private void LoseService()
        {
            rig.Rooms.Status = RoomClientStatus.LineLost;
            rig.Rooms.Problem = rig.Rooms.NoPass = RoomProblem.NoAnswer;
            rig.Frames();
        }

        /// <summary>It says what is wrong, and he can close the game from right here, without an answer of anybody.</summary>
        private void AssertWayOut(LobbyScreen on)
        {
            Assert.AreEqual(on, rig.Window.Screen);
            AssertSeen(LobbyText.LineLost, $"{on}");
            rig.DoubleClick("Close the game");
            Assert.IsFalse(rig.HasQuit, "not by chance");
            rig.Click("Really? Press again");
            Assert.IsTrue(rig.HasQuit);
        }

        [Test]
        public void No_service_in_the_room()
        {
            OpenWith("Mia");
            CollectionAssert.DoesNotContain(rig.Words, "Close the game", "with a line he leaves first");
            LoseService();
            AssertWayOut(LobbyScreen.Room);
        }

        [Test]
        public void No_service_after_his_yes()
        {
            OpenWith("Mia");
            rig.Click("Fill with bots");
            rig.Click("Start");
            Assert.IsTrue(rig.Rooms.Room.You.HasSaidYes);
            LoseService();
            AssertWayOut(LobbyScreen.Ready);
        }

        [Test]
        public void No_service_in_the_pick()
        {
            OpenWith("Mia");
            rig.Click("Fill with bots");
            rig.Click("Start");
            rig.Rooms.Do("Mia", RoomAction.Accept);
            rig.Frames();
            LoseService();
            AssertWayOut(LobbyScreen.Pick);
        }

        [Test]
        public void No_service_while_loading()
        {
            StartPlaying(false);
            LoseService();
            AssertWayOut(LobbyScreen.Loading);
        }

        [Test]
        public void No_service_when_the_match_is_over([Values] bool isKnown)
        {
            StartPlaying(true);
            rig.Server.Finish(MatchOutcome.BlueWins, 14_100, FinishReason.CoreDestroyed);
            if (isKnown) rig.Rooms.End(RoomSide.West);
            rig.Frames();
            LoseService();
            AssertWayOut(LobbyScreen.Result);
        }

        /// <summary>With the line to the match or without.</summary>
        [Test]
        public void No_service_in_the_match([Values] bool isMatchGone)
        {
            StartPlaying(true);
            LoseService();
            if (isMatchGone) rig.Server.Hang();
            rig.Frames(10);
            Assert.AreEqual(LobbyScreen.Match, rig.Window.Screen);
            rig.Press(Key.Escape);
            AssertWayOut(LobbyScreen.Menu);
        }

        [Test]
        public void No_service_while_practice_is_made()
        {
            rig.Click("Practice against bots");
            rig.Click("Play");
            for (int i = 0; i < 5 && rig.Window.Screen != LobbyScreen.Preparing; i++) rig.Frames(1);
            LoseService();
            AssertWayOut(LobbyScreen.Preparing);
        }

        /// <summary>He is told at once, in the menu, and on the fight when he has gone back to it. There it goes away by itself.</summary>
        [Test]
        public void A_leave_that_fails_is_said()
        {
            StartPlaying(true);
            LoseService();
            Trouble why = LobbyText.Of(RoomProblem.NoAnswer);
            rig.Press(Key.Escape);
            TryToLeave();
            Assert.AreEqual(LobbyScreen.Menu, rig.Window.Screen);
            AssertSeen(why, "menu");
            rig.Press(Key.Escape);
            Assert.AreEqual(LobbyScreen.Match, rig.Window.Screen);
            AssertSeen(why, "match");
            rig.Frames(700);
            Assert.IsFalse(rig.All.Contains(why.What), "he has a fight to look at");

            void TryToLeave()
            {
                rig.Click("Leave match");
                rig.Rooms.NextAnswer = (RoomProblem.NoAnswer, null);
                rig.Click("Really? Press again");
            }
        }

        // ---- into the match --------------------------------------------------------------------------------------------------------------

        /// <summary>A pass was too old, or another one came after it. The next one does it. But not for ever.</summary>
        [Test]
        public void A_pass_that_is_no_good_any_more()
        {
            StartPlaying(false);
            rig.Server.Refuse(JoinRefusal.BadToken);
            rig.Frames(90);
            Assert.AreEqual(2, rig.Servers.Count, "a new pass");
            Assert.IsTrue(rig.Window.ServiceTrouble.IsNone);
            for (int i = 0; i < 20; i++)
            {
                rig.Server.Refuse(JoinRefusal.BadToken);
                rig.Frames(90);
            }
            Assert.That(rig.Servers.Count, Is.InRange(4, 6));
            Assert.AreEqual(rig.Servers.Count, rig.Rooms.PassesAsked);
            AssertSeen(DuelScreenDoor.NotLetIn, "it gives up");
            Assert.IsTrue(Has(LobbyButton.Leave));
        }

        /// <summary>Only those in a row count: one bad pass at each return is no reason to give up.</summary>
        [Test]
        public void Bad_passes_are_forgotten_when_he_is_in()
        {
            StartPlaying(true);
            for (int i = 0; i < 8; i++)
            {
                rig.Server.Hang();
                rig.Frames(90);
                rig.Server.Refuse(JoinRefusal.BadToken);
                rig.Frames(90);
                rig.Server.GiveSeat(0, FakeServer.Three());
                rig.Server.Show(300 + i, FakeServer.Six());
                rig.Frames();
                Assert.IsTrue(rig.Window.ServiceTrouble.IsNone, $"{i}");
            }
            Assert.AreEqual(17, rig.Servers.Count);
        }

        /// <summary>The last try can work too. And when none did: he leaves, comes back, and it tries anew.</summary>
        [Test]
        public void After_bad_passes_he_can_still_get_in([Values(4, 5)] int bad)
        {
            StartPlaying(true);
            rig.Server.Hang();
            rig.Frames(90);
            for (int i = 0; i < bad; i++)
            {
                rig.Server.Refuse(JoinRefusal.BadToken);
                rig.Frames(90);
            }
            Assert.AreEqual(bad == 5, rig.Window.ServiceTrouble.What == DuelScreenDoor.NotLetIn.What);
            if (bad == 5)
            {
                rig.Press(Key.Escape);
                rig.Click("Leave match");
                rig.Click("Really? Press again");
                rig.Click("Go back into your match");
                rig.Server.Refuse(JoinRefusal.BadToken);
                rig.Frames(90);
            }
            rig.Server.GiveSeat(0, FakeServer.Three());
            rig.Server.Show(300, FakeServer.Six());
            rig.Frames();
            Assert.AreEqual(LobbyScreen.Match, rig.Window.Screen);
            Assert.IsTrue(rig.Window.ServiceTrouble.IsNone);
        }

        /// <summary>The token is good for one connection. A second one with it would be refused, and could throw out the one that came after.</summary>
        [Test]
        public void A_session_with_a_token_tries_nothing_again()
        {
            var servers = new List<FakeServer>();
            using var session = new DuelSession(() =>
            {
                servers.Add(new FakeServer());
                return servers.Last();
            }, FakeServer.MatchId, 0, _ => true, null, token: new byte[] { 1, 2, 3 });
            servers[0].Hang();
            for (int second = 0; second < 10; second++) session.Update(second * 1000);
            Assert.AreEqual((1, true, false), (servers.Count, session.IsLost, session.IsHopeless));
        }

        // ---- the rest --------------------------------------------------------------------------------------------------------------------

        /// <summary>Whoever is thrown out of the service, by his other window or a new version, still ends his fight.</summary>
        [Test]
        public void Refused_in_a_fight()
        {
            StartPlaying(true);
            rig.Rooms.Status = RoomClientStatus.Refused;
            rig.Rooms.Problem = RoomProblem.SignedInElsewhere;
            rig.Frames(30);
            Assert.AreEqual(LobbyScreen.Match, rig.Window.Screen);
            rig.Press(Key.Escape);
            Assert.AreEqual(LobbyScreen.Menu, rig.Window.Screen);
            AssertSeen(LobbyText.Of(RoomProblem.SignedInElsewhere), "menu");
            Assert.IsTrue(Has(LobbyButton.Quit));
            rig.Press(Key.Escape);
            rig.Server.Finish(MatchOutcome.BlueWins, 14_100, FinishReason.CoreDestroyed);
            rig.Frames();
            Assert.AreEqual(LobbyScreen.Refused, rig.Window.Screen);
        }

        /// <summary>One press of the practice went wrong: he sees why, in the room, and nothing is pressed for him any more.</summary>
        [Test]
        public void Practice_stops_at_a_trouble()
        {
            rig.Click("Practice against bots");
            rig.Click("Play");
            rig.Rooms.NextAnswer = (RoomProblem.None, RoomOutcome.TooSoon);
            for (int i = 0; i < 5 && rig.Rooms.NextAnswer != null; i++) rig.Frames(1);
            Assert.IsNull(rig.Rooms.NextAnswer, "a press after the first");
            rig.Frames(20);
            Assert.AreEqual(LobbyScreen.Room, rig.Window.Screen);
            AssertSeen(LobbyText.Of(RoomOutcome.TooSoon), "why");
        }

        /// <summary>What he shows to get in, and the code of the room, go over this line. Without encryption only inside this PC.</summary>
        [TestCase("https://rooms.example.com", true)]
        [TestCase("http://127.0.0.1:5000", true)]
        [TestCase("http://localhost:5000", true)]
        [TestCase("http://rooms.example.com", false)]
        [TestCase("http://192.168.1.20:5000", false)]
        [TestCase("ftp://127.0.0.1", false)]
        [TestCase("rooms", false)]
        public void Where_the_service_may_be(string address, bool isGood) =>
            Assert.AreEqual(isGood ? new Uri(address) : null, LaunchOptions.Read(new[] { LaunchOptions.ServiceArgument, address }).Service);
    }
}
