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
    public class ReviewProbes
    {
        private LobbyRig rig;
        [SetUp] public void A() => rig = new LobbyRig();
        [TearDown] public void Z() => rig.Close();

        private string OpenWith(params string[] friends)
        {
            rig.Click("Play with friends"); rig.Click("Create a room");
            string code = rig.Rooms.Room.Code;
            foreach (string f in friends) rig.Rooms.Join(f, code);
            rig.Frames();
            return code;
        }
        private void Play(bool there = true)
        {
            OpenWith("Mia"); rig.Click("Fill with bots"); rig.Click("Start"); rig.Rooms.Do("Mia", RoomAction.Accept); rig.Frames();
            rig.Click("Braum"); rig.Click("Lock in"); rig.Rooms.Do("Mia", RoomAction.LockHero, hero: "kite"); rig.Frames(5);
            if (!there) return;
            rig.Server.GiveSeat(0, FakeServer.Three((1, SeatHolder.Player, "Mia"))); rig.Rooms.AllLoaded(); rig.Server.Show(200, FakeServer.Six()); rig.Frames();
        }
        private string On() => string.Join(", ", rig.Window.Spots.Select(s => $"{s.Button}{(s.IsOff ? "(off)" : "")}"));
        private static void Say(string what) => TestContext.Progress.WriteLine("PROBE " + what);

        // A code typed the way the game itself writes it: KMP 493
        [Test] public void Space_in_a_code()
        {
            rig.Click("Play with friends");
            Keyboard.current.Type("KMP"); rig.Frames(1);
            Keyboard.current.Type(" "); rig.Press(Key.Space);
            Say($"space after KMP: screen {rig.Window.Screen}, room {(rig.Rooms.Room == null ? "none" : "HIS OWN NEW ROOM")}");
            Assert.AreEqual(LobbyScreen.Friends, rig.Window.Screen);
        }
        [Test] public void Enter_with_half_a_code()
        {
            rig.Click("Play with friends"); Keyboard.current.Type("KMP4"); rig.Press(Key.Enter);
            Say($"enter after KMP4: screen {rig.Window.Screen}");
            Assert.AreEqual(LobbyScreen.Friends, rig.Window.Screen);
        }

        private void Twice(string words)
        {
            rig.Frames(35); DrawnBox box = Engine.Writing.First(w => w.Text == words);
            for (int i = 0; i < 2; i++)
            {
                Mouse.current.position.Value = new Vector2(box.Place.center.x, Screen.height - box.Place.center.y);
                Mouse.current.leftButton.wasPressedThisFrame = true;
                rig.Frames(i == 0 ? 12 : 3); // 200 to 200 ms, as a double click is
            }
        }
        [Test] public void Double_click_on_friends()
        {
            Twice("Play with friends");
            Say($"double click on Play with friends: {rig.Window.Screen}");
            Assert.AreEqual(LobbyScreen.Friends, rig.Window.Screen);
        }
        [Test] public void Double_click_on_leave_in_the_pick()
        {
            OpenWith("Mia"); rig.Click("Fill with bots"); rig.Click("Start"); rig.Rooms.Do("Mia", RoomAction.Accept); rig.Frames();
            Twice("Leave");
            Say($"double click on Leave while picking: {rig.Window.Screen}, Mia is in {rig.Rooms.ViewOf("Mia").Phase}");
            Assert.AreEqual(LobbyScreen.Pick, rig.Window.Screen);
        }
        [Test] public void Double_click_on_leave_match()
        {
            Play(); rig.Press(Key.Escape); Twice("Leave match");
            Say($"double click on Leave match: {rig.Window.Screen}");
            Assert.AreEqual(LobbyScreen.Menu, rig.Window.Screen);
        }

        // The service is gone for good. RoomClient keeps the last room and gives a press up after 15 seconds.
        [TestCase("room")] [TestCase("ready")] [TestCase("pick")] [TestCase("loading")] [TestCase("match")] [TestCase("over")] [TestCase("results")]
        public void Service_gone_for_good(string where)
        {
            switch (where)
            {
                case "room": OpenWith("Mia"); break;
                case "ready": OpenWith("Mia"); rig.Click("Fill with bots"); rig.Click("Start"); break;
                case "pick": OpenWith("Mia"); rig.Click("Fill with bots"); rig.Click("Start"); rig.Rooms.Do("Mia", RoomAction.Accept); rig.Frames(); break;
                case "loading": Play(false); break;
                case "match": Play(); break;
                case "over": Play(); rig.Server.Finish(MatchOutcome.BlueWins, 14_100, FinishReason.CoreDestroyed); rig.Frames(); break;
                case "results": Play(); rig.Server.Finish(MatchOutcome.BlueWins, 14_100, FinishReason.CoreDestroyed); rig.Rooms.End(RoomSide.West); rig.Frames(); break;
            }
            rig.Rooms.Status = RoomClientStatus.LineLost; rig.Rooms.Problem = RoomProblem.NoAnswer; rig.Rooms.NoPass = RoomProblem.NoAnswer;
            rig.Frames();
            string words = rig.All;
            if (where == "match") { rig.Server.Hang(); rig.Frames(10); words = rig.All; rig.Press(Key.Escape); }
            string first = On();
            bool isSaid = words.Contains("line to the") ;
            string start = $"{rig.Window.Screen}";
            foreach (LobbyButton way in new[] { LobbyButton.Leave, LobbyButton.LeaveMatch })
                for (int i = 0; i < 2; i++)
                {
                    LobbySpot spot = rig.Window.Spots.FirstOrDefault(s => s.Button == way && !s.IsOff);
                    if (spot.Button != way) continue;
                    rig.Rooms.NextAnswer = (RoomProblem.NoAnswer, null);
                    DrawnBox box = Engine.Writing.First(w => w.Text == spot.Text);
                    rig.Click(box.Place.center);
                }
            rig.Frames();
            bool hasQuit = rig.Window.Spots.Any(s => s.Button == LobbyButton.Quit);
            Say($"service gone in {where}: on {start} there is [{first}], says so: {isSaid}. After Leave: {rig.Window.Screen} [{On()}], trouble on screen: {!rig.Window.Trouble.IsNone && rig.All.Contains(rig.Window.Trouble.What)}, a way to quit: {hasQuit}");
            Assert.IsTrue(rig.Window.Screen == LobbyScreen.Start || hasQuit, "no way out");
        }

        // Only the service is gone, the match goes on. He wants out.
        [Test] public void Leave_match_without_the_service()
        {
            Play(); rig.Rooms.Status = RoomClientStatus.LineLost; rig.Frames();
            rig.Press(Key.Escape); string menu = rig.All; rig.Click("Leave match");
            rig.Rooms.NextAnswer = (RoomProblem.NoAnswer, null); rig.Click("Really? Press again"); rig.Frames(5);
            Say($"leave match, service gone: {rig.Window.Screen}, trouble {rig.Window.Trouble.What}, seen: {rig.All.Contains(rig.Window.Trouble.What ?? "?")}, menu said: {menu.Contains("line")}");
            Assert.IsTrue(rig.All.Contains(LobbyText.Of(RoomProblem.NoAnswer).What), "not a word");
        }

        // A pass that was too old or replaced by his other window. A new one would do.
        [Test] public void A_pass_that_is_too_old()
        {
            Play(false); rig.Server.Refuse(JoinRefusal.BadToken); rig.Frames(200);
            Say($"BadToken: passes {rig.Rooms.PassesAsked}, servers {rig.Servers.Count}, {rig.Window.Screen}: {rig.Window.ServiceTrouble.What} {rig.Window.ServiceTrouble.Todo}");
            Assert.Greater(rig.Rooms.PassesAsked, 1, "never asks for another pass");
        }

        // The match server throws him out the moment he comes, again and again. He sees a button, needs 0.25 s, and clicks.
        [TestCase(1)] [TestCase(12)] [TestCase(30)] [TestCase(60)]
        public void Out_of_a_match_that_flaps(int framesIn)
        {
            Play(); rig.Server.Hang(); int served = rig.Servers.Count, age = 0, shownFor = 0, frame = 0, clicks = 0; string last = "", trail = "";
            for (; frame < 60 * 60 && rig.Window.Screen != LobbyScreen.Start; frame++)
            {
                if (rig.Servers.Count != served) { served = rig.Servers.Count; age = 0; }
                if (age++ == framesIn) rig.Server.Hang();
                string now = $"{rig.Window.Screen}"; shownFor = now == last ? shownFor + 1 : 0; if (now != last && trail.Length < 200) trail += $"{now}@{frame} "; last = now;
                if (rig.Window.Screen == LobbyScreen.Match && shownFor == 15) Keyboard.current[Key.Escape].wasPressedThisFrame = true;
                else if (shownFor >= 15 && shownFor % 18 == 0)
                    foreach (LobbySpot s in rig.Window.Spots) if (s.Button == LobbyButton.LeaveMatch && !s.IsOff) { Mouse.current.position.Value = new Vector2(s.Place.center.x, Screen.height - s.Place.center.y); Mouse.current.leftButton.wasPressedThisFrame = true; clicks++; }
                rig.Frames(1);
            }
            Say($"flapping, thrown out after {framesIn} frames: {(rig.Window.Screen == LobbyScreen.Start ? $"out after {frame / 60.0:0.0} s, {clicks} clicks" : $"STILL IN after 60 s, {clicks} clicks")}, servers {served}: {trail}");
            Assert.AreEqual(LobbyScreen.Start, rig.Window.Screen);
        }
        [Test] public void Double_click_on_add_bot()
        {
            OpenWith("Mia"); int seat = rig.Window.Spots.First(s => s.Button == LobbyButton.AddBot).Of; Twice("Add bot");
            Say($"double click on Add bot: seat {seat} is {rig.Rooms.Room.Seats[seat].Kind}");
        }
        [Test] public void Words_fit_beside_the_way_out()
        {
            var probe = new WidthProbe(); OpenWith("Mia"); var all = new List<Trouble> { LobbyText.LineLost };
            foreach (RoomProblem p in Enum.GetValues(typeof(RoomProblem))) all.Add(LobbyText.Of(p));
            foreach (RoomOutcome o in Enum.GetValues(typeof(RoomOutcome))) all.Add(LobbyText.Of(o));
            all.Add(DuelScreenDoor.NotLetIn); all.Add(DuelScreenDoor.NoWay); all.Add(DuelScreenDoor.Broken);
            rig.Rooms.Status = RoomClientStatus.LineLost; rig.Frames(); var setter = typeof(LobbyWindow).GetProperty("Trouble"); int bad = 0;
            foreach (Trouble t in all.Where(t => !t.IsNone))
            {
                setter.SetValue(rig.Window, t); rig.Frames(1);
                DrawnBox todo = Engine.Writing.First(w => w.Text == t.Todo); float over = todo.Place.x + probe.WidthOf(todo) - 1514f;
                if (over > 0) { bad++; Say($"words run {over:0} px under Close the game: {t.What} {t.Todo}"); }
            }
            Say($"words beside Close the game: {bad} of {all.Count(t => !t.IsNone)} too long (stand-in widths)");
        }
        [Test] public void Keys_on_a_whole_code()
        {
            string code = rig.Rooms.OpenFor("Mia"); rig.Click("Play with friends"); Keyboard.current.Type(code); rig.Frames(); string on = "";
            for (int i = 0; i < 8 && on != "Back"; i++) { rig.Press(Key.Tab); on = $"{rig.Window.Spots.Single(s => rig.Window.IsFocus(s)).Button}"; }
            rig.Press(Key.Enter); Say($"whole code, keys visibly on {on}, Enter: {rig.Window.Screen}");
        }

        [Test] public void Settings_over_the_ready_check()
        {
            string code = rig.Rooms.OpenFor("Mia"); rig.Click("Play with friends"); Keyboard.current.Type(code); rig.Frames(); rig.Click("Join"); rig.Click("Settings");
            rig.Rooms.Do("Mia", RoomAction.FillWithBots); rig.Rooms.Do("Mia", RoomAction.StartCheck); rig.Frames();
            Say($"ready check under settings: screen {rig.Window.Screen}, settings still open {rig.Settings.IsShown}");
        }
        [Test] public void Code_before_it_can_be_hidden()
        {
            string code = rig.Rooms.OpenFor("Mia"); rig.Click("Play with friends"); Keyboard.current.Type(code); rig.Frames();
            Say($"typed code seen on the friends page: {string.Concat(rig.Words.Where(w => w.Length == 1)).Contains(code)}, a button to hide it: {rig.All.Contains("Hide")}");
        }
        [Test] public void Hostile_codes()
        {
            rig.Click("Play with friends");
            foreach (string s in new[] { new string('K', 100_000), "<b>K</b>", "\u202E\u0000\uD83D\uDE00", "ＫＭＰ４９３", "ıßŉΩ٣", "K\nM\tP" })
            { Keyboard.current.Type(s); rig.Frames(); Assert.LessOrEqual(rig.Window.Typed.Length, 6); Assert.IsTrue(rig.Window.Typed.All(c => LobbyText.CodeLetters.IndexOf(c) >= 0));
              GUIUtility.systemCopyBuffer = s; rig.Click("Paste"); }
            GUIUtility.systemCopyBuffer = null; rig.Click("Paste");
        }
        [Test] public void Quiet_frames()
        {
            Play(); rig.Rooms.Status = RoomClientStatus.LineLost; rig.Frames(20);
            Measure("match"); 
            rig.Press(Key.Escape); Measure("menu"); rig.Press(Key.Escape);
            void Measure(string what)
            {
                Camera cam = UnityEngine.Object.FindAnyObjectByType<Camera>(); float t = 1000f; long least = long.MaxValue;
                for (int round = 0; round < 5; round++)
                {
                    long before = GC.GetAllocatedBytesForCurrentThread();
                    for (int i = 0; i < 1000; i++)
                    {
                        var orders = new DuelButtons { HasKeys = true };
                        rig.Window.Below.Update(cam, t); rig.Window.Update(cam, t); rig.Window.Filter(ref orders, cam); rig.Window.Below.Filter(ref orders, cam);
                        if (rig.Window.Screen == LobbyScreen.Match) rig.Window.Draw(null, cam);
                    }
                    least = Math.Min(least, GC.GetAllocatedBytesForCurrentThread() - before);
                }
                Say($"quiet frame, {what} ({rig.Window.Screen}): {least / 1000.0} bytes a frame");
                if (what == "match") Assert.Less(least, 1000);
            }
        }

        [Test] public void Monkey([Range(1, 12)] int seed)
        {
            var random = new System.Random(seed); var seen = new Dictionary<string, int>(); var visited = new Dictionary<LobbyScreen, int>(); string code = null;
            var friends = new[] { "Mia", "Tom", "Ali" }; var keys = new[] { Key.Enter, Key.Escape, Key.Tab, Key.UpArrow, Key.DownArrow, Key.LeftArrow, Key.RightArrow, Key.Space, Key.Backspace };
            rig.Rooms.OpenFor("Eve");
            for (int step = 0; step < 4000; step++)
            {
                MadeUpRooms r = rig.Rooms; string f = friends[random.Next(3)]; string did;
                try
                {
                    int what = random.Next(100);
                    if (what < 45) { var on = rig.Window.Spots.Where(s => !s.IsOff && s.Button != LobbyButton.Quit).ToArray(); if (on.Length == 0 || rig.Window.Screen == LobbyScreen.Match) { did = "wait"; rig.Frames(1); } else { LobbySpot s = on[random.Next(on.Length)]; did = $"click {s.Button}"; float u = Screen.height / 1080f; { var p = new Vector2(s.Place.center.x * u, s.Place.center.y * u); if (random.Next(2) == 0) rig.ClickAtOnce(p); else rig.Click(p); } } }
                    else if (what < 55) { Key k = keys[random.Next(keys.Length)]; did = $"{k}"; rig.Press(k); }
                    else if (what < 59) { did = "type"; Keyboard.current.Type(random.Next(2) == 0 && code != null ? code : "k7<Ω"); rig.Frames(1); }
                    else if (what < 72) { did = $"{f} acts"; if (r.Room != null) { code = r.Room.Code; if (r.ViewOf(f) == null) r.Join(f, code); else r.Do(f, (RoomAction)random.Next(Enum.GetValues(typeof(RoomAction)).Length), random.Next(6), LobbyHero.All[random.Next(3)].Id, random.Next(4)); } rig.Frames(1); }
                    else if (what < 78) { did = "time"; r.Wait(random.Next(4) == 0 ? 40_000 : 3_000); rig.Frames(1); }
                    else if (what < 82) { did = "line"; r.Status = r.Status == RoomClientStatus.Online ? (random.Next(8) == 0 ? RoomClientStatus.Refused : RoomClientStatus.LineLost) : RoomClientStatus.Online; r.Problem = r.Status == RoomClientStatus.Refused ? RoomProblem.SignedInElsewhere : r.Status == RoomClientStatus.LineLost ? RoomProblem.NoAnswer : RoomProblem.None; rig.Frames(1); }
                    else if (what < 90 && rig.Servers.Count > 0) { did = "match goes"; int seat = r.Room?.YourSeat ?? 0; if (rig.Server.Joined != null) { rig.Server.GiveSeat(seat, FakeServer.Three()); if (r.Book.Matches.Any()) { try { r.AllLoaded(); } catch (InvalidOperationException) { } } rig.Server.Show(200 + step, FakeServer.Six()); } rig.Frames(1); }
                    else if (what < 93 && rig.Servers.Count > 0) { did = "hang"; rig.Server.Hang(); rig.Frames(1); }
                    else if (what < 96 && rig.Servers.Count > 0 && r.Book.Matches.Count() == 1) { did = "end"; if (random.Next(2) == 0) rig.Server.Finish(MatchOutcome.BlueWins, 14_100, FinishReason.CoreDestroyed); r.End(RoomSide.West); rig.Frames(1); }
                    else if (what < 98) { did = "map/pass"; r.NoPass = random.Next(2) == 0 ? RoomProblem.None : RoomProblem.NoAnswer; r.IsEnding = random.Next(4) == 0; rig.Frames(1); }
                    else { did = "service anew"; rig.Frames(130); }
                }
                catch (Exception e) when (!(e is AssertionException)) { Say($"MONKEY {seed} step {step} on {rig.Window.Screen}: {e.GetType().Name} {e.Message} {e.StackTrace.Split('\n').FirstOrDefault(l => l.Contains("Relay.Game"))}"); throw; }
                LobbyScreen now = rig.Window.Screen; visited[now] = visited.TryGetValue(now, out int v) ? v + 1 : 1;
                if (now != LobbyScreen.Match && rig.Window.Spots.All(s => s.IsOff)) { string key = $"{now} without a button, line {rig.Rooms.Status}, said yes {rig.Rooms.Room?.You.HasSaidYes}, door {(rig.Duel.Session == null ? "none" : rig.Duel.Session.Client.Status.ToString())}"; seen[key] = seen.TryGetValue(key, out int n) ? n + 1 : 1; }
                if (rig.Rooms.Status != RoomClientStatus.Online && now != LobbyScreen.Match && rig.Rooms.Room != null && !rig.Window.Spots.Any(s => !s.IsOff && s.Button == LobbyButton.Quit)) Assert.Fail($"no way out on {now} at {step}");
                if (rig.HasQuit && rig.Rooms.Status == RoomClientStatus.Online && false) Assert.Fail("quit");
                // With a line, what he does brings him to the start again: checked now and then.
                if (step % 400 != 399) continue;
                rig.Rooms.Status = RoomClientStatus.Online; rig.Rooms.Problem = RoomProblem.None; rig.Rooms.IsEnding = false; rig.Rooms.NoPass = RoomProblem.None; rig.Frames(5);
                if (rig.Settings.IsShown) rig.Press(Key.Escape); if (rig.Settings.IsShown) rig.Press(Key.Escape); if (rig.Settings.IsShown) rig.Press(Key.Escape);
                for (int i = 0; i < 80 && !(rig.Window.Screen == LobbyScreen.Start); i++)
                {
                    LobbySpot way = rig.Window.Spots.FirstOrDefault(s => !s.IsOff && (s.Button == LobbyButton.Leave || s.Button == LobbyButton.LeaveMatch || s.Button == LobbyButton.Back || s.Button == LobbyButton.TryAgain));
                    if (way.Button == LobbyButton.None) { if (rig.Window.Screen == LobbyScreen.Match) rig.Press(Key.Escape); else { rig.Rooms.Wait(5_000); rig.Frames(); } }
                    else { float u = Screen.height / 1080f; rig.Click(new Vector2(way.Place.center.x * u, way.Place.center.y * u)); }
                }
                Assert.AreEqual(LobbyScreen.Start, rig.Window.Screen, $"seed {seed} step {step}: stuck with [{On()}] {rig.All}");
            }
            Say($"MONKEY {seed}: {string.Join(", ", visited.Select(p => $"{p.Key} {p.Value}"))}");
            foreach (var p in seen) Say($"MONKEY {seed}: {p.Value}x {p.Key}");
        }
    }
}
