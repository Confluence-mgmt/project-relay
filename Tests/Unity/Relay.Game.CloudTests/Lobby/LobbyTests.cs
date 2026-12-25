using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Relay.Client.Rooms;
using Relay.Game.TestKit;
using Relay.Protocol;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityStandIns;

namespace Relay.Game.Tests
{
    /// <summary>T-125: from the start to a match and back, with the real rules of a room and a made-up service around them.</summary>
    public partial class LobbyTests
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

        // ---- trouble -------------------------------------------------------------------------------------------------------------------------

        private static T[] All<T>() => (T[])Enum.GetValues(typeof(T));

        /// <summary>What happened, and what to do: whole sentences without a word that only we know.</summary>
        private static void AssertPlain(Trouble said, string of)
        {
            Assert.IsFalse(said.IsNone, of);
            foreach (string part in new[] { said.What, said.Todo })
            {
                Assert.IsTrue(part != null && part.Length > 10 && part.EndsWith(".") && char.IsUpper(part[0]), $"{of}: {part}");
                foreach (string ours in new[] { "session", "token", "protocol", "http", "service", "proof", "client", "null", "exception", "seat request", "_" })
                    StringAssert.DoesNotContain(ours, part.ToLowerInvariant(), of);
            }
        }

        /// <summary>It is on the screen, and nothing of it is cut off.</summary>
        private void AssertSeen(Trouble said, string of)
        {
            string all = string.Join(" ", rig.Words);
            foreach (string part in new[] { said.What, said.Todo })
            {
                // It may stand on two or three lines.
                Assert.IsTrue(all.Contains(part), $"{of}: \"{part}\" is not on: {all}");
                foreach (DrawnBox line in Engine.Writing.Where(w => !string.IsNullOrEmpty(w.Text) && part.Contains(w.Text) && w.Text.Length > 8))
                    Assert.LessOrEqual(Probe.WidthOf(line), line.Place.width + 1f, $"{of}: {line.Text}");
            }
        }

        private static readonly WidthProbe Probe = new WidthProbe();

        /// <summary>For every trouble that the service and the room know, those that come later too.</summary>
        [Test]
        public void Every_trouble_has_words()
        {
            foreach (RoomProblem problem in All<RoomProblem>().Except(new[] { RoomProblem.None, RoomProblem.Replaced }))
            {
                Trouble words = LobbyText.Of(problem);
                AssertPlain(words, $"{problem}");
                // Before he is in: that is all he sees.
                rig.Rooms.Status = problem == RoomProblem.WrongVersion || problem == RoomProblem.WrongProof || problem == RoomProblem.SignedInElsewhere ? RoomClientStatus.Refused : RoomClientStatus.Connecting;
                rig.Rooms.Problem = problem;
                rig.Frames();
                AssertSeen(words, $"{problem}");
                rig.Rooms.Status = RoomClientStatus.Online;
                rig.Rooms.Problem = RoomProblem.None;
                rig.Frames();
                Assert.IsFalse(rig.All.Contains(words.What), "and it is gone when it is over");
            }

            // To a press. What he sees for himself needs no words, and there are no others without.
            RoomOutcome[] silent = { RoomOutcome.Done, RoomOutcome.Outdated, RoomOutcome.NotInARoom, RoomOutcome.NobodyThere };
            rig.Click("Play with friends");
            Keyboard.current.Type("kmp493");
            rig.Frames();
            foreach (RoomOutcome outcome in All<RoomOutcome>())
            {
                Trouble words = LobbyText.Of(outcome);
                if (silent.Contains(outcome))
                {
                    Assert.IsTrue(words.IsNone, $"{outcome}");
                    continue;
                }
                AssertPlain(words, $"{outcome}");
                rig.Rooms.NextAnswer = (RoomProblem.None, outcome);
                rig.Click("Join");
                AssertSeen(words, $"{outcome}");
            }
            foreach (RoomProblem problem in new[] { RoomProblem.TooManyRooms, RoomProblem.ServiceIsEnding, RoomProblem.NoAnswer })
            {
                rig.Rooms.NextAnswer = (problem, null);
                rig.Click("Create a room");
                AssertSeen(LobbyText.Of(problem), $"{problem}");
            }
            // Letters that no code has.
            rig.Press(Key.Backspace);
            Keyboard.current.Type("O");
            rig.Frames();
            StringAssert.Contains("No code has the letter O.", rig.All);

            foreach (RoomGoodbye goodbye in All<RoomGoodbye>())
                if (goodbye == RoomGoodbye.None || goodbye == RoomGoodbye.Left) Assert.IsTrue(LobbyText.Of(goodbye).IsNone);
                else AssertPlain(LobbyText.Of(goodbye), $"{goodbye}");
            AssertPlain(LobbyText.Forgotten, "forgotten");
            AssertPlain(LobbyText.LineLost, "line");
            AssertPlain(LobbyText.Ending, "ending");
            foreach (Trouble door in new[] { DuelScreenDoor.NoWay, DuelScreenDoor.NoMap, DuelScreenDoor.Broken, DuelScreenDoor.NotLetIn }) AssertPlain(door, door.What);

            foreach (RoomNote note in All<RoomNote>())
            {
                string named = LobbyText.Of(note, "Mia"), unnamed = LobbyText.Of(note, null);
                Assert.AreEqual(note == RoomNote.None, named == null, $"{note}");
                if (named == null) continue;
                Assert.AreEqual(note != RoomNote.MatchWasVoid, named.Contains("Mia"));
                Assert.IsTrue(unnamed.EndsWith("."), $"{note}");
            }
        }

        /// <summary>The same on the way: in a room, with friends who leave or say no, and without a line.</summary>
        [Test]
        public void Trouble_in_a_room()
        {
            string code = OpenWith("Mia", "Tom");
            rig.Rooms.Status = RoomClientStatus.LineLost;
            rig.Frames();
            AssertSeen(LobbyText.LineLost, "line");
            StringAssert.Contains("Mia", rig.All, "the last that was known stays");
            rig.Rooms.Status = RoomClientStatus.Online;
            rig.Rooms.IsEnding = true;
            rig.Frames();
            AssertSeen(LobbyText.Ending, "ending");
            rig.Rooms.IsEnding = false;

            rig.Click("Fill with bots");
            rig.Click("Start");
            rig.Rooms.Do("Mia", RoomAction.Decline);
            rig.Frames();
            StringAssert.Contains("Mia said \"Not now\".", rig.All);
            rig.Click("Start");
            rig.Rooms.Wait(21_000);
            rig.Frames();
            StringAssert.Contains("Mia and Tom did not answer in time.", rig.All);
            rig.Click("Start");
            rig.Rooms.Do("Tom", RoomAction.Leave);
            rig.Frames();
            StringAssert.Contains("Tom left.", rig.All, "although he is not there any more");

            // A press that came too late says nothing: the room shows what is new.
            rig.Rooms.NextAnswer = (RoomProblem.None, RoomOutcome.Outdated);
            rig.Click("Fill with bots");
            rig.Rooms.NextAnswer = (RoomProblem.None, RoomOutcome.NotNow);
            rig.Click("Fill with bots");
            Assert.IsTrue(rig.Window.Trouble.IsNone);

            // Out, and why.
            rig.Click("Leave");
            Assert.AreEqual(LobbyScreen.Start, rig.Window.Screen);
            Assert.IsTrue(rig.Window.Trouble.IsNone, "he wanted that");
            rig.Rooms.Do("Mia", RoomAction.TakeOut, guest: 1);
            Type(code);
            rig.Click("Join");
            AssertSeen(LobbyText.Of(RoomOutcome.LeaderSaidNo), "taken out");
        }

        /// <summary>The match server is out of reach, gives no pass, or the line to it breaks.</summary>
        [Test]
        public void Trouble_on_the_way_into_the_match()
        {
            StartPlaying(false);
            rig.HasNoWay = false;
            Assert.AreEqual(1, rig.Servers.Count);
            rig.Server.Hang();
            rig.Frames(90);
            Assert.AreEqual(2, rig.Servers.Count, "another pass and another line");
            CollectionAssert.AreNotEqual(rig.Rooms.Passes[0].Token.ToArray(), rig.Server.Joined.Token.ToArray());
            rig.Server.Hang();
            rig.Rooms.NoPass = RoomProblem.NoAnswer;
            rig.Frames(300);
            Assert.AreEqual(2, rig.Servers.Count);
            Assert.LessOrEqual(rig.Rooms.PassesAsked, 8, "about one a second");
            rig.HasNoWay = true;
            rig.Rooms.NoPass = RoomProblem.None;
            rig.Frames(90);
            AssertSeen(DuelScreenDoor.NoWay, "no way");
            int asked = rig.Rooms.PassesAsked;
            rig.Frames(200);
            Assert.AreEqual(asked, rig.Rooms.PassesAsked, "another try would not help");
        }

        /// <summary>The map takes seconds. He can already be with his friends, and when it cannot be made he is told.</summary>
        [Test]
        public void Without_a_map()
        {
            var made = new System.Threading.ManualResetEventSlim();
            var errors = new List<string>();
            Application.LogCallback hear = (text, trace, kind) => errors.Add(text);
            Application.logMessageReceived += hear;
            rig.Duel.Load(() =>
            {
                made.Wait();
                throw new InvalidOperationException("no ways");
            });
            rig.Click("Play with friends");
            Assert.AreEqual(LobbyScreen.Friends, rig.Window.Screen, "while the map is made");
            rig.Press(Key.Escape);
            made.Set();
            for (int i = 0; i < 500 && errors.Count == 0; i++)
            {
                rig.Frames(1);
                System.Threading.Thread.Sleep(5);
            }
            rig.Frames();
            Application.logMessageReceived -= hear;
            AssertSeen(DuelScreenDoor.NoMap, "no map");
            rig.Click("Quit");
            Assert.IsTrue(rig.HasQuit);
        }

        /// <summary>A line that breaks in the fight says so on the fight, and comes back by itself.</summary>
        [Test]
        public void Trouble_in_the_match()
        {
            StartPlaying(true);
            Assert.AreEqual(LobbyScreen.Match, rig.Window.Screen);
            rig.Rooms.NoPass = RoomProblem.NoAnswer;
            rig.Server.Hang();
            rig.Frames(10);
            AssertSeen(LobbyText.MatchLineLost, "line");
            rig.Rooms.NoPass = RoomProblem.None;
            rig.Frames(90);
            Assert.AreEqual(2, rig.Servers.Count);
            // The room itself without a line is no reason to end a fight.
            rig.Server.GiveSeat(0, FakeServer.Three());
            rig.Server.Show(300, FakeServer.Six());
            rig.Frames();
            rig.Rooms.Status = RoomClientStatus.LineLost;
            rig.Frames(30);
            Assert.AreEqual(LobbyScreen.Match, rig.Window.Screen);
            Assert.IsFalse(rig.All.Contains(LobbyText.MatchLineLost.What));
        }

        [Test]
        public void Signed_in_twice_can_be_tried_again()
        {
            rig.Rooms.Status = RoomClientStatus.Refused;
            rig.Rooms.Problem = RoomProblem.WrongVersion;
            rig.Frames();
            CollectionAssert.DoesNotContain(rig.Words, "Try again", "that would not help");
            CollectionAssert.Contains(rig.Words, "Close the game");
            rig.Rooms.Problem = RoomProblem.SignedInElsewhere;
            rig.Frames();
            MadeUpRooms old = rig.Rooms;
            rig.Click("Try again");
            Assert.AreEqual((2, true, LobbyScreen.Start), (rig.Services.Count, old.IsDisposed, rig.Window.Screen));
            rig.Click("Quit");
            Assert.IsTrue(rig.HasQuit);
        }

        // ---- secrets -------------------------------------------------------------------------------------------------------------------------

        /// <summary>
        /// Every frame from the start to a match and back, and every line in the log: never what lets somebody into a match. The code of the room is there for
        /// friends, and with "Hide code" it is nowhere either.
        /// </summary>
        [Test]
        public void Says_no_secret()
        {
            var log = new List<string>();
            Application.LogCallback hear = (text, trace, kind) => log.Add(text + trace);
            Application.logMessageReceived += hear;
            string code = null;
            bool isHidden = false;
            int seen = 0;
            rig.Watch = words =>
            {
                string all = string.Join(" ", words), letters = string.Concat(words.Where(w => w.Length == 1));
                foreach (MatchPass pass in rig.Rooms.Passes)
                {
                    foreach (string secret in new[] { BitConverter.ToString(pass.Token.ToArray()).Replace("-", ""), BitConverter.ToString(pass.Token.ToArray()), string.Join(", ", pass.Token.ToArray()), Convert.ToBase64String(pass.Token.ToArray()) })
                        foreach (string where in new[] { all, string.Join(" ", log), $"{pass}" })
                            Assert.IsTrue(where.IndexOf(secret.Substring(0, 8), StringComparison.OrdinalIgnoreCase) < 0);
                    StringAssert.DoesNotContain($"{pass.Port}", all);
                }
                if (code == null) return;
                StringAssert.DoesNotContain(code, string.Join(" ", log), "not in a log either: those are sent to us");
                bool isThere = all.Contains(code) || letters.Contains(code);
                if (isHidden) Assert.IsFalse(isThere || code.Distinct().Any(c => words.Contains(LobbyText.Word(c))), all);
                else if (isThere) seen++;
            };

            GUIUtility.systemCopyBuffer = "mine";
            code = OpenWith("Mia");
            rig.Frames();
            Assert.Greater(seen, 0, "this test can see it");
            Assert.AreEqual("mine", GUIUtility.systemCopyBuffer, "only when he asks for it");
            rig.Click("Hide code");
            isHidden = true;
            rig.Click("Copy code");
            Assert.AreEqual(code, GUIUtility.systemCopyBuffer);
            StartPlaying(true, isOpen: true);
            rig.Press(Key.Escape);
            rig.Click("Leave match");
            rig.Click("Really? Press again");
            rig.Click("Go back into your match");
            rig.Server.GiveSeat(0, FakeServer.Three((1, SeatHolder.Player, "Mia")));
            rig.Server.Show(300, FakeServer.Six());
            rig.Server.Finish(MatchOutcome.RedWins, 14_100, FinishReason.CoreDestroyed);
            rig.Rooms.End(RoomSide.East);
            rig.Frames();
            CollectionAssert.Contains(rig.Words, "DEFEAT");
            rig.Click("Play again");
            rig.Rooms.Do("Mia", RoomAction.PlayAgain);
            rig.Frames();
            Assert.AreEqual(LobbyScreen.Room, rig.Window.Screen);
            // Also when he comes back with it.
            rig.Click("Leave");
            Type(code);
            rig.Click("Join");
            Assert.AreEqual(LobbyScreen.Room, rig.Window.Screen);
            Assert.AreEqual(2, rig.Rooms.Passes.Count);
            Application.logMessageReceived -= hear;
        }

        // ---- the rest ------------------------------------------------------------------------------------------------------------------------

        private string OpenWith(params string[] friends)
        {
            rig.Click("Play with friends");
            rig.Click("Create a room");
            string code = rig.Rooms.Room.Code;
            foreach (string friend in friends) rig.Rooms.Join(friend, code);
            rig.Frames();
            return code;
        }

        private void Type(string code)
        {
            rig.Click("Play with friends");
            Keyboard.current.Type(code.ToLowerInvariant());
            rig.Frames();
        }

        /// <summary>With Mia and four bots, up to the loading or into the fight.</summary>
        private void StartPlaying(bool isThere, bool isOpen = false)
        {
            if (!isOpen) OpenWith("Mia");
            rig.Click("Fill with bots");
            rig.Click("Start");
            rig.Rooms.Do("Mia", RoomAction.Accept);
            rig.Frames();
            rig.Click("Braum");
            rig.Click("Lock in");
            rig.Rooms.Do("Mia", RoomAction.LockHero, hero: "kite");
            rig.Frames(5);
            if (!isThere) return;
            rig.Server.GiveSeat(0, FakeServer.Three((1, SeatHolder.Player, "Mia")));
            rig.Rooms.AllLoaded();
            rig.Server.Show(200, FakeServer.Six());
            rig.Frames();
        }

        [Test]
        public void Seats_swaps_and_who_may_come_in()
        {
            string code = OpenWith("Mia", "Tom"); // Jo 0, Mia 1, Tom 2
            rig.Click("Ask to swap", 0);
            StringAssert.Contains("Asked  15", rig.All);
            rig.Rooms.Do("Mia", RoomAction.AcceptSwap, 0);
            rig.Frames();
            Assert.AreEqual(1, rig.Rooms.Room.YourSeat);

            rig.Rooms.Wait(1_100);
            rig.Rooms.Do("Tom", RoomAction.AskSwap, 1);
            rig.Frames();
            StringAssert.Contains("Tom wants to swap seats with you (Blue, Lower lane).", rig.All);
            rig.Click("No");
            Assert.AreEqual((1, 0), (rig.Rooms.Room.YourSeat, rig.Rooms.Room.Swaps.Count));

            rig.Click("Beginner");
            Assert.AreEqual("beginner", rig.Rooms.Room.BotLevel);
            Assert.AreEqual("Beginner", rig.Window.Spots.Single(s => s.IsChosen).Text);

            // Two presses to take a friend out, one for a bot.
            rig.Click("Add bot", 0);
            Assert.AreEqual(SeatKind.Bot, rig.Rooms.Room.Seats[3].Kind);
            int players = rig.Rooms.Room.Count(s => s.Kind == SeatKind.Player);
            DrawnBox outOfTom = Engine.Writing.Where(w => w.Text == "Take out").OrderBy(w => w.Place.x).ThenByDescending(w => w.Place.y).First();
            rig.Click(outOfTom.Place.center);
            Assert.AreEqual(players, rig.Rooms.Room.Count(s => s.Kind == SeatKind.Player));
            rig.Click("Sure? Again");
            Assert.AreEqual(SeatKind.Empty, rig.Rooms.Room.Seats[2].Kind);
            Assert.AreEqual(Relay.Rooms.RoomOutcome.LeaderSaidNo, rig.Rooms.Join("Tom", code));
            rig.Click("Let Tom back in");
            Assert.AreEqual(Relay.Rooms.RoomOutcome.Done, rig.Rooms.Join("Tom", code));

            // He falls asleep, is warned, and leads on.
            rig.Rooms.Wait(95_000);
            rig.Frames();
            StringAssert.Contains("Are you still there?", rig.All);
            rig.Click("I am here");
            Assert.IsFalse(rig.All.Contains("Are you still there?"));
        }

        /// <summary>Whoever does not lead sees who does, and has no button for it.</summary>
        [Test]
        public void As_a_guest()
        {
            string code = rig.Rooms.OpenFor("Mia");
            GUIUtility.systemCopyBuffer = $"Come and play! {code.Substring(0, 3)}-{code.Substring(3)}\n";
            rig.Click("Play with friends");
            rig.Click("Paste");
            rig.Click("Join");
            CollectionAssert.Contains(rig.Words, "Room of Mia");
            CollectionAssert.Contains(rig.Words, "Mia starts the match");
            CollectionAssert.Contains(rig.Words, "Bots: Regular");
            rig.Rooms.Do("Mia", RoomAction.SetBotLevel, botLevel: "strong");
            rig.Frames();
            CollectionAssert.Contains(rig.Words, "Bots: Strong");
            Assert.AreEqual("legendary", BotStrength.NameOf("legendary"), "one that is new in the service");
            foreach (string word in new[] { "Start", "Add bot", "Take out", "Fill with bots" }) CollectionAssert.DoesNotContain(rig.Words, word);
        }

        /// <summary>From the first page into a room and out without the mouse.</summary>
        [Test]
        public void Without_a_mouse()
        {
            rig.Press(Key.Enter);
            Assert.AreEqual(LobbyScreen.Friends, rig.Window.Screen);
            rig.Press(Key.Escape);
            rig.Press(Key.DownArrow);
            rig.Press(Key.DownArrow);
            rig.Press(Key.Enter);
            Assert.AreEqual(LobbyScreen.Practice, rig.Window.Screen);
            rig.Press(Key.Escape);
            rig.Press(Key.Enter);
            rig.Press(Key.Enter);
            Assert.AreEqual(LobbyScreen.Room, rig.Window.Screen);
            // Every button can be reached.
            var reached = new HashSet<string>();
            for (int i = 0; i < 40; i++)
            {
                rig.Press(Key.Tab);
                reached.Add($"{rig.Window.Spots.Single(s => rig.Window.IsFocus(s)).Button} {rig.Window.Spots.Single(s => rig.Window.IsFocus(s)).Of}");
            }
            CollectionAssert.AreEquivalent(rig.Window.Spots.Where(s => !s.IsOff).Select(s => $"{s.Button} {s.Of}"), reached);
        }

        [Test] public void PROBE_Q_with_Escape_in_a_room()
        {
            StartPlaying(true); int before = rig.Server.Orders.Count;
            Mouse.current.position.Value = new Vector2(960, 500);
            Keyboard.current.qKey.wasPressedThisFrame = true; rig.Press(Key.Escape); rig.Frames(8);
            Assert.AreEqual(LobbyScreen.Menu, rig.Window.Screen);
            Assert.AreEqual(before, rig.Server.Orders.Count, "PROBE Q went through with Escape");
        }

        /// <summary>The menu lies over the fight: no order goes through it. Escape first closes what is open on the match.</summary>
        [Test]
        public void The_menu_in_a_match()
        {
            StartPlaying(true);
            var other = new Greedy();
            rig.Duel.Windows.Insert(1, other); // between the two of ours, as the shop
            rig.Press(Key.Escape);
            Assert.AreEqual((LobbyScreen.Match, 1), (rig.Window.Screen, other.Closed), "that was for the other window");
            rig.Press(Key.Escape);
            Assert.AreEqual(LobbyScreen.Menu, rig.Window.Screen);
            int orders = rig.Server.Orders.Count;
            Keyboard.current.qKey.wasPressedThisFrame = true;
            Mouse.current.rightButton.wasPressedThisFrame = true;
            rig.Frames(10);
            Assert.AreEqual(orders, rig.Server.Orders.Count);
            rig.Click("Settings");
            Assert.IsTrue(rig.Settings.IsShown);
            rig.Press(Key.Escape);
            Assert.AreEqual((false, LobbyScreen.Menu), (rig.Settings.IsShown, rig.Window.Screen), "one step at a time");
            rig.Press(Key.Escape);
            Assert.AreEqual(LobbyScreen.Match, rig.Window.Screen);
            Mouse.current.position.Value = new Vector2(960, 500);
            Mouse.current.rightButton.wasPressedThisFrame = true;
            rig.Frames(10);
            Assert.Greater(rig.Server.Orders.Count, orders, "and the match has the mouse again");
        }

        private sealed class Greedy : IGameWindow
        {
            private bool isOpen = true;
            public int Closed { get; private set; }
            public void Update(Camera view, float now) { }

            public void Filter(ref DuelButtons pressed, Camera view)
            {
                if (!isOpen) return;
                bool isEscape = pressed.HasKeys && Keyboard.current.escapeKey.wasPressedThisFrame;
                pressed.HasKeys = false;
                if (!isEscape) return;
                isOpen = false;
                Closed++;
            }

            public void Draw(HudPen pen, Camera view) { }
            public void Forget() { }
        }

        /// <summary>One press, and the rest goes by itself up to the choice of a hero.</summary>
        [Test]
        public void Practice_is_one_button()
        {
            rig.Click("Practice against bots");
            rig.Click("Strong");
            rig.Click("Play");
            rig.Frames(8);
            Assert.AreEqual(LobbyScreen.Pick, rig.Window.Screen);
            Assert.AreEqual("strong", rig.Rooms.Room.BotLevel);
        }
    }
    /// <summary>How wide a text really is, as the stand-in for Unity tells it.</summary>
    internal sealed class WidthProbe
    {
        private GUIStyle style;

        public float WidthOf(in DrawnBox text)
        {
            if (style == null)
            {
                style = (GUIStyle)Activator.CreateInstance(typeof(GUIStyle), true);
            }
            style.fontSize = text.Size;
            return style.CalcSize(new GUIContent(text.Text)).x;
        }
    }
}
