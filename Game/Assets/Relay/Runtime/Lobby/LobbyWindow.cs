using System;
using System.Collections.Generic;
using Relay.Client.Rooms;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Relay.Game
{
    /// <summary>
    /// Everything around a match: the start, the room with friends, picking a hero, loading, and what comes after. It shows what <see cref="IRooms"/> says
    /// and takes him into the match through <see cref="IMatchDoor"/>. What it looks like is in <see cref="LobbyPainter"/>, and where in <see cref="LobbyPlaces"/>.
    /// <para>The room decides what is on the screen. Nothing here remembers a phase, so nothing can be out of step with the service.</para>
    /// </summary>
    public sealed class LobbyWindow : IGameWindow, IDisposable
    {
        private const float AskAgainSeconds = 1f, ArmedSeconds = 5f, CopiedSeconds = 2f, SaySeconds = 10f;

        // Longer than between the two clicks of a double click, which Windows takes for one up to half a second.
        private const float SettleSeconds = 0.5f;

        private readonly Func<IRooms> connect;
        private readonly IMatchDoor door;
        private readonly SettingsWindow settings;
        private readonly SettingsControls controls = new SettingsControls();
        private readonly Action quit;
        private readonly LobbyPainter painter = new LobbyPainter();
        private readonly List<LobbySpot> spots = new List<LobbySpot>();
        private readonly string[] names = new string[LobbyRoom.SeatCount];

        private IRoomPress press;
        private LobbyButton pressed;
        private IMatchPassWish wish;
        private float askAt, armedAt, armedUntil, copiedUntil, sayUntil, settledAt, now;
        private ulong entered;
        private long seenRevision = -1;
        private LobbyRoom seen;
        private LobbyButton focus, armed;
        private int focusOf, armedOf;
        private Keyboard heard;
        private IGameWindow below;
        private bool isPractice;
        private (LobbyScreen, bool) drawn;
        private SettingsButtons buttons;

        /// <param name="connect">A new line to the service. Again when the player wants a new try after it was refused.</param>
        /// <param name="settings">Opened from here, and drawn over all this.</param>
        /// <param name="quit">Closes the game.</param>
        public LobbyWindow(Func<IRooms> connect, IMatchDoor door, SettingsWindow settings, Action quit)
        {
            (this.connect, this.door, this.settings, this.quit) = (connect, door, settings, quit);
            Rooms = connect();
        }

        public IRooms Rooms { get; private set; }

        public LobbyScreen Screen { get; private set; }

        /// <summary>Which of the three pages is there while he is in no room.</summary>
        public LobbyScreen Page { get; private set; }

        /// <summary>What went wrong last. None after the next press.</summary>
        public Trouble Trouble { get; private set; }

        /// <summary>For people who stream. It stays for the next rooms, until he takes it back.</summary>
        public bool IsCodeHidden { get; private set; }

        /// <summary>The code of a friend, as far as he has typed it.</summary>
        public string Typed { get; private set; } = "";

        /// <summary>A letter that he typed and that no code has.</summary>
        public char? Stray { get; private set; }

        public int Level { get; private set; }

        /// <summary>The hero that he looks at.</summary>
        public string Hero { get; private set; }

        /// <summary>Why the room is open again although a match was about to start.</summary>
        public string Note { get; private set; }

        public bool IsMenuOpen { get; private set; }
        public bool IsByKeys { get; private set; }
        public bool IsCopied => now < copiedUntil;
        public IReadOnlyList<LobbySpot> Spots => spots;

        /// <summary>In 1080 lines.</summary>
        public Vector2 Mouse { get; private set; }

        /// <summary>Whether the mouse, or the arrow keys, are on this one.</summary>
        public bool IsPointedAt(in LobbySpot spot) => !spot.IsOff && spot.Place.Contains(Mouse);

        public bool IsFocus(in LobbySpot spot) => IsByKeys && spot.Is(focus, focusOf);

        /// <summary>The service itself is in the way of everything, or was a moment ago.</summary>
        public Trouble ServiceTrouble
        {
            get
            {
                if (!door.Problem.IsNone) return door.Problem;
                if (Rooms.Status == RoomClientStatus.LineLost) return Rooms.Room != null ? LobbyText.LineLost : LobbyText.Of(RoomProblem.NoAnswer);
                if (Rooms.Status != RoomClientStatus.Online) return LobbyText.Of(Rooms.Problem);
                return Rooms.IsEnding ? LobbyText.Ending : default;
            }
        }

        // ---- every frame -----------------------------------------------------------------------------------------------------------------

        public void Update(Camera view, float seconds)
        {
            now = seconds;
            Rooms.Update((long)(Time.realtimeSinceStartupAsDouble * 1000));
            if (seenRevision != (Rooms.Room?.Revision ?? -1) || seen?.Code != Rooms.Room?.Code) See();
            Hear();
            GoOnWithPractice();
            FollowMatch();
            Screen = Which();
            if (Screen != LobbyScreen.Match && Screen != LobbyScreen.Menu) IsMenuOpen = false;
            if (now >= armedUntil) armed = LobbyButton.None;
            // He has 20 seconds, and the settings lie over everything.
            if (Screen == LobbyScreen.Ready && settings.IsShown) settings.Close();
            // The menu keeps it until his next press. In a fight it has to go by itself.
            if (Screen == LobbyScreen.Match && now >= sayUntil) Trouble = default;
            Listen(Screen == LobbyScreen.Friends && !settings.IsShown);

            buttons = controls.Read(settings.IsCatching);
            // A click right after something else has come up was meant for what was there before.
            if (drawn != (Screen, settings.IsShown)) (drawn, settledAt) = ((Screen, settings.IsShown), now + SettleSeconds);
            if (now < settledAt) buttons.Click = false;
            Mouse = InWindow(view, buttons.Mouse);
            Arrange();
        }

        public void Filter(ref DuelButtons orders, Camera view)
        {
            if (settings.IsShown) settings.Update(buttons, view, now);
            else if (Screen == LobbyScreen.Match)
            {
                // Only the button on our own screens plays again. All else is for the match and the windows on it.
                orders.Again = false;
                return;
            }
            else if (!settings.TakesInput) Answer(buttons);
            // Where the mouse is stays known, or the hero would look somewhere else.
            orders = new DuelButtons { Mouse = orders.Mouse, HasCursor = orders.HasCursor, Cursor = orders.Cursor };
        }

        public void Draw(HudPen pen, Camera view)
        {
            if (Screen != LobbyScreen.Match || door.State == DoorState.Lost || !Trouble.IsNone)
            {
                Arrange();
                pen.Prepare(view);
                painter.Draw(pen, HudPen.Area(view), this, door);
            }
            settings.Draw(pen, view);
        }

        public void Forget() { }

        /// <summary>Goes below all other windows of the match: Escape closes those first, and opens the menu only when nobody else wanted it.</summary>
        public IGameWindow Below => below ??= new EscapeWindow(this);

        public void Dispose()
        {
            Listen(false);
            settings.SaveNow();
            Rooms.Dispose();
        }

        /// <summary>On top of the first screen: something of his own that he has asked for.</summary>
        private LobbyScreen Which()
        {
            if (Rooms.Status == RoomClientStatus.Refused && door.State != DoorState.Playing) return LobbyScreen.Refused;
            LobbyRoom room = Rooms.Room;
            if (room == null || room.You.IsAway) return Page;
            switch (room.Phase)
            {
                case RoomPhase.Open: return isPractice ? LobbyScreen.Preparing : LobbyScreen.Room;
                case RoomPhase.ReadyCheck: return isPractice ? LobbyScreen.Preparing : LobbyScreen.Ready;
                case RoomPhase.Picking: return LobbyScreen.Pick;
                case RoomPhase.Results: return LobbyScreen.Result;
                default:
                    if (door.State == DoorState.Over) return LobbyScreen.Result;
                    return door.State == DoorState.Playing || door.State == DoorState.Lost && room.Phase == RoomPhase.Playing ? IsMenuOpen ? LobbyScreen.Menu : LobbyScreen.Match : LobbyScreen.Loading;
            }
        }

        // ---- what the service says -------------------------------------------------------------------------------------------------------

        private void See()
        {
            LobbyRoom room = Rooms.Room;
            bool isNew = seen?.Code != room?.Code;
            if (room == null)
            {
                Trouble = Rooms.IsForgotten ? LobbyText.Forgotten : LobbyText.Of(Rooms.Goodbye);
                isPractice = false;
                Page = LobbyScreen.Start;
            }
            else if (isNew)
            {
                Trouble = default;
                Typed = "";
                Page = LobbyScreen.Start;
            }
            if (room == null || isNew) Array.Clear(names, 0, names.Length);
            if (room != null)
            {
                // Whoever has left is not in the room any more, but in the one before.
                Note = LobbyText.Of(room.Note, NamesOf(room));
                for (int i = 0; i < names.Length; i++) names[i] = room.Seats[i].Name;
                if (room.Phase != RoomPhase.Picking) Hero = null;
                else if (room.You.Hero != null || seen?.Phase == RoomPhase.Picking && seen.You.Hero != null) Hero = room.You.Hero;
                if (room.Phase == RoomPhase.Open && room.Note != RoomNote.None) isPractice = false;
                if (room.Phase != seen?.Phase) Trouble = default;
            }
            seen = room;
            seenRevision = room?.Revision ?? -1;
        }

        private string NamesOf(LobbyRoom room)
        {
            string all = null;
            for (int i = 0; i < room.NoteSeats.Count; i++)
            {
                int seat = room.NoteSeats[i];
                string name = (room.Note == RoomNote.SomeoneLeft ? names[seat] : null) ?? room.Seats[seat].Name;
                if (seat == room.YourSeat && room.Note != RoomNote.SomeoneLeft) name = "You";
                if (name == null) continue;
                all = all == null ? name : i == room.NoteSeats.Count - 1 ? $"{all} and {name}" : $"{all}, {name}";
            }
            return all;
        }

        private void Hear()
        {
            if (press == null || !press.IsDone) return;
            IRoomPress done = press;
            press = null;
            Trouble why = done.Outcome is RoomOutcome outcome ? LobbyText.Of(outcome) : LobbyText.Of(done.Problem);
            // In the room it means only that the room was faster, and he sees that.
            if (done.Outcome == RoomOutcome.NotNow && pressed != LobbyButton.Join) why = default;
            if (why.IsNone) return;
            Trouble = why;
            sayUntil = now + SaySeconds;
            isPractice = false;
        }

        /// <summary>A room with bots needs nobody to press "Fill" and "Start". It is one button on the first page.</summary>
        private void GoOnWithPractice()
        {
            if (!isPractice || press != null || !(Rooms.Room is LobbyRoom room) || room.Phase != RoomPhase.Open || !room.IsYours) return;
            if (room.BotLevel != BotStrength.All[Level].Id) Do(LobbyButton.Practice, RoomAction.SetBotLevel, botLevel: BotStrength.All[Level].Id);
            else Do(LobbyButton.Practice, room.Count(s => s.Kind == SeatKind.Empty) > 0 ? RoomAction.FillWithBots : RoomAction.StartCheck);
        }

        /// <summary>He is in the match whenever the room says so, whatever happened before.</summary>
        private void FollowMatch()
        {
            LobbyRoom room = Rooms.Room;
            bool isRunning = room != null && room.MatchId != null && (room.Phase == RoomPhase.Loading || room.Phase == RoomPhase.Playing) && !room.You.IsAway;
            if (!isRunning)
            {
                wish = null;
                askAt = 0f;
                bool isLooking = room != null && room.Phase == RoomPhase.Results && room.MatchId == entered && door.State != DoorState.Lost;
                // Without a line nobody knows, so the match goes on.
                if (door.State != DoorState.Outside && !isLooking && (room != null || Rooms.Status == RoomClientStatus.Online)) door.Leave();
                return;
            }
            if (door.State != DoorState.Outside && entered != room.MatchId) door.Leave();
            if (door.State != DoorState.Outside && door.State != DoorState.Lost || !door.IsReady || !door.Problem.IsNone) return;
            if (wish == null)
            {
                if (now >= askAt) wish = Rooms.AskForPass(room.MatchId.Value);
                return;
            }
            if (!wish.IsDone) return;
            askAt = now + AskAgainSeconds;
            MatchPass pass = wish.Pass;
            wish = null;
            if (pass == null) return;
            entered = pass.MatchId;
            door.Enter(pass);
        }

        // ---- what he does ----------------------------------------------------------------------------------------------------------------

        private void Answer(in SettingsButtons buttons)
        {
            if (buttons.Escape)
            {
                Escape();
                return;
            }
            bool isWriting = Screen == LobbyScreen.Friends;
            if (isWriting && Edit(buttons)) return;
            if (buttons.Click)
            {
                IsByKeys = false;
                for (int i = 0; i < spots.Count; i++)
                    if (IsPointedAt(spots[i]))
                    {
                        Press(spots[i]);
                        return;
                    }
                return;
            }
            int at = Focused();
            if (at < 0) return;
            if (buttons.NextPage) Focus(Next(at));
            else if (buttons.Up || buttons.Down || buttons.Left || buttons.Right)
                Focus(IsByKeys ? LobbyPlaces.Beside(spots, at, buttons.Right ? 1 : buttons.Left ? -1 : 0, buttons.Down ? 1 : buttons.Up ? -1 : 0) : at);
            else if (buttons.Enter)
            {
                // A code is shown as "KMP 493", so he may type the space too. And whoever has begun to type wants to join, and no room of his own.
                if (isWriting && Keyboard.current[Key.Space].wasPressedThisFrame) return;
                if (isWriting && (Typed.Length > 0 || Stray != null)) at = spots.FindIndex(s => s.Button == LobbyButton.Join);
                // Without the arrows Enter is for the one main button, not for the first that happens to be there.
                if (!spots[at].IsOff && (spots[at].IsMain || IsFocus(spots[at]))) Press(spots[at]);
            }
        }

        private void Escape()
        {
            switch (Screen)
            {
                case LobbyScreen.Friends:
                case LobbyScreen.Practice: Turn(LobbyScreen.Start); break;
                case LobbyScreen.Menu: IsMenuOpen = false; break;
                default: armed = LobbyButton.None; break;
            }
        }

        /// <summary>Where the keys are. Before he has used them: on the one thing to press.</summary>
        private int Focused()
        {
            int first = -1;
            for (int i = 0; i < spots.Count; i++)
            {
                if (IsByKeys && spots[i].Is(focus, focusOf) && !spots[i].IsOff) return i;
                if (!spots[i].IsOff && (first < 0 || spots[i].IsMain && !spots[first].IsMain)) first = i;
            }
            return first;
        }

        private int Next(int from)
        {
            if (!IsByKeys) return from;
            for (int i = 1; i <= spots.Count; i++)
                if (!spots[(from + i) % spots.Count].IsOff) return (from + i) % spots.Count;
            return from;
        }

        private void Focus(int at)
        {
            IsByKeys = true;
            (focus, focusOf) = (spots[at].Button, spots[at].Of);
        }

        private void Turn(LobbyScreen page)
        {
            Page = page;
            Trouble = default;
            Stray = null;
            IsByKeys = false;
        }

        private void Do(LobbyButton button, RoomAction action, int seat = -1, string hero = null, int guest = 0, string botLevel = null)
        {
            pressed = button;
            press = Rooms.Do(action, seat, hero, guest, botLevel);
        }

        private void Press(in LobbySpot spot)
        {
            // What cannot be taken back takes two presses, and says so.
            bool isGrave = spot.Button == LobbyButton.TakeOut || spot.Button == LobbyButton.LeaveMatch || spot.Button == LobbyButton.Leave && Screen != LobbyScreen.Room && Screen != LobbyScreen.Result
                || spot.Button == LobbyButton.Quit && Screen != LobbyScreen.Start && Screen != LobbyScreen.Refused;
            if (isGrave && !spot.Is(armed, armedOf))
            {
                (armed, armedOf, armedAt, armedUntil) = (spot.Button, spot.Of, now, now + ArmedSeconds);
                return;
            }
            if (isGrave && now < armedAt + SettleSeconds) return;
            armed = LobbyButton.None;
            Trouble = default;
            LobbyRoom room = Rooms.Room;
            switch (spot.Button)
            {
                case LobbyButton.Friends: Turn(LobbyScreen.Friends); break;
                case LobbyButton.Practice: Turn(LobbyScreen.Practice); break;
                case LobbyButton.Back: Turn(LobbyScreen.Start); break;
                case LobbyButton.Settings: settings.Open(); break;
                case LobbyButton.Quit: quit(); break;
                case LobbyButton.TryAgain:
                    Rooms.Dispose();
                    Rooms = connect();
                    press = null;
                    break;
                case LobbyButton.Create: (pressed, press) = (spot.Button, Rooms.Open()); break;
                case LobbyButton.Join: (pressed, press) = (spot.Button, Rooms.Join(Typed)); break;
                case LobbyButton.GoBackIn: (pressed, press) = (spot.Button, Rooms.Join(room.Code)); break;
                case LobbyButton.Paste: Take(GUIUtility.systemCopyBuffer); break;
                case LobbyButton.Level:
                    if (Screen == LobbyScreen.Room) Do(spot.Button, RoomAction.SetBotLevel, botLevel: BotStrength.All[spot.Of].Id);
                    else Level = spot.Of;
                    break;
                case LobbyButton.Play:
                    isPractice = true;
                    (pressed, press) = (spot.Button, Rooms.Open());
                    break;
                case LobbyButton.Copy:
                    GUIUtility.systemCopyBuffer = room.Code;
                    copiedUntil = now + CopiedSeconds;
                    break;
                case LobbyButton.HideCode: IsCodeHidden = !IsCodeHidden; break;
                case LobbyButton.Sit: Do(spot.Button, RoomAction.TakeSeat, spot.Of); break;
                case LobbyButton.AskSwap: Do(spot.Button, RoomAction.AskSwap, spot.Of); break;
                case LobbyButton.Yes: Do(spot.Button, RoomAction.AcceptSwap, spot.Of); break;
                case LobbyButton.No: Do(spot.Button, RoomAction.RefuseSwap, spot.Of); break;
                case LobbyButton.AddBot: Do(spot.Button, RoomAction.AddBot, spot.Of); break;
                case LobbyButton.FillWithBots: Do(spot.Button, RoomAction.FillWithBots); break;
                case LobbyButton.ClearSeat: Do(spot.Button, RoomAction.ClearSeat, spot.Of); break;
                case LobbyButton.TakeOut: Do(spot.Button, RoomAction.TakeOut, guest: spot.Of); break;
                case LobbyButton.LetBackIn: Do(spot.Button, RoomAction.LetBackIn, guest: spot.Of); break;
                case LobbyButton.Start: Do(spot.Button, RoomAction.StartCheck); break;
                case LobbyButton.StillHere: Do(spot.Button, RoomAction.StillHere); break;
                case LobbyButton.Ready: Do(spot.Button, RoomAction.Accept); break;
                case LobbyButton.NotNow: Do(spot.Button, RoomAction.Decline); break;
                case LobbyButton.Hero:
                    Hero = LobbyHero.All[spot.Of].Id;
                    Do(spot.Button, RoomAction.PreviewHero, hero: Hero);
                    break;
                case LobbyButton.Lock: Do(spot.Button, RoomAction.LockHero, hero: Hero); break;
                case LobbyButton.PlayAgain: Do(spot.Button, RoomAction.PlayAgain); break;
                case LobbyButton.Resume: IsMenuOpen = false; break;
                case LobbyButton.Leave:
                case LobbyButton.LeaveMatch:
                    // The menu stays until he is out, or he would not see why it takes so long.
                    isPractice = false;
                    Do(spot.Button, RoomAction.Leave);
                    break;
            }
        }

        // ---- the code of a friend --------------------------------------------------------------------------------------------------------

        /// <summary>The keyboard of this PC says which letter it is. It is asked only while there is a place to write.</summary>
        private void Listen(bool isOn)
        {
            Keyboard wanted = isOn ? Keyboard.current : null;
            if (heard == wanted) return;
            if (heard != null) heard.onTextInput -= Type;
            heard = wanted;
            if (heard != null) heard.onTextInput += Type;
        }

        private void Type(char letter)
        {
            letter = char.ToUpperInvariant(letter);
            if (!char.IsLetterOrDigit(letter)) return;
            if (LobbyText.CodeLetters.IndexOf(letter) < 0) Stray = letter;
            else if (Typed.Length < LobbyText.CodeLength)
            {
                Typed += letter;
                Stray = null;
            }
            Trouble = default;
        }

        /// <summary>Out of whatever he has copied, such as a line from a chat with the code at its end.</summary>
        private void Take(string text)
        {
            Stray = null;
            string found = "";
            foreach (string word in (text ?? "").ToUpperInvariant().Split(' ', '\n', '\r', '\t', ':', '"', ',', '.'))
            {
                string letters = word.Replace("-", "");
                if (letters.Length != LobbyText.CodeLength) continue;
                bool isCode = true;
                foreach (char letter in letters) isCode &= LobbyText.CodeLetters.IndexOf(letter) >= 0;
                if (isCode) found = letters;
            }
            if (found.Length > 0) Typed = found;
            else Trouble = new Trouble("What you copied is not a code.", "A code has six letters and numbers, such as KMP 493.");
        }

        private bool Edit(in SettingsButtons buttons)
        {
            if (buttons.Clear && Typed.Length > 0)
            {
                Typed = Typed.Substring(0, Typed.Length - 1);
                Stray = null;
                return true;
            }
            Keyboard keys = Keyboard.current;
            if (keys == null || !Application.isFocused || !(keys[Key.LeftCtrl].isPressed || keys[Key.RightCtrl].isPressed) || !keys[Key.V].wasPressedThisFrame) return false;
            Take(GUIUtility.systemCopyBuffer);
            return true;
        }

        // ---- what there is to press ------------------------------------------------------------------------------------------------------

        private static Vector2 InWindow(Camera view, Vector2 mouse)
        {
            Rect area = HudPen.Area(view);
            float unit = HudPen.FightScaleOf(view);
            return new Vector2((mouse.x - area.x) / unit, (UnityEngine.Screen.height - mouse.y - area.y) / unit);
        }

        private void Add(LobbyButton button, Rect place, string text, int of = 0, bool isMain = false, bool isOff = false, bool isChosen = false, string ifArmed = "Really? Press again")
        {
            var spot = new LobbySpot { Button = button, Of = of, Place = place, IsMain = isMain, IsOff = isOff, IsChosen = isChosen };
            spot.Text = armed != LobbyButton.None && spot.Is(armed, armedOf) ? ifArmed : text;
            spots.Add(spot);
        }

        private void Foot(float x, float wide, LobbyButton button, string text, bool isMain = false, bool isOff = false) =>
            Add(button, new Rect(x, LobbyPlaces.Foot, wide, LobbyPlaces.FootHigh), text, isMain: isMain, isOff: isOff);

        private void Arrange()
        {
            spots.Clear();
            bool isBusy = press != null && !press.IsDone, isOnline = Rooms.Status == RoomClientStatus.Online, canStart = isOnline && !isBusy && !Rooms.IsEnding && door.Problem.IsNone;
            LobbyRoom room = Rooms.Room;
            switch (Screen)
            {
                case LobbyScreen.Start:
                    bool isAway = room != null;
                    if (isAway) Add(LobbyButton.GoBackIn, LobbyPlaces.Choice(0), "Go back into your match", isMain: true, isOff: !isOnline || isBusy);
                    else Add(LobbyButton.Friends, LobbyPlaces.Choice(0), "Play with friends", isMain: true);
                    Add(LobbyButton.Practice, LobbyPlaces.Choice(1), "Practice against bots", isOff: isAway);
                    Add(LobbyButton.Settings, LobbyPlaces.Choice(2), "Settings");
                    Add(LobbyButton.Quit, LobbyPlaces.Choice(3), "Quit");
                    break;
                case LobbyScreen.Refused:
                    // Only here a new try can help. For the rest he has to close the game.
                    bool canTry = Rooms.Problem == RoomProblem.SignedInElsewhere;
                    if (canTry) Add(LobbyButton.TryAgain, LobbyPlaces.Choice(0), "Try again", isMain: true);
                    Add(LobbyButton.Quit, LobbyPlaces.Choice(canTry ? 1 : 0), canTry ? "Quit" : "Close the game", isMain: !canTry);
                    break;
                case LobbyScreen.Friends:
                    bool isWhole = Typed.Length == LobbyText.CodeLength;
                    Add(LobbyButton.Create, LobbyPlaces.Choice(0), "Create a room", isMain: Typed.Length == 0, isOff: !canStart);
                    Add(LobbyButton.Join, new Rect(LobbyPlaces.Inset, 680f, 370f, 64f), "Join", isMain: Typed.Length > 0, isOff: !isWhole || !isOnline || isBusy);
                    Add(LobbyButton.Paste, new Rect(LobbyPlaces.Inset + 386f, 680f, 174f, 64f), "Paste");
                    Foot(LobbyPlaces.Inset + 386f, 174f, LobbyButton.HideCode, IsCodeHidden ? "Show code" : "Hide code");
                    Foot(LobbyPlaces.Inset, 174f, LobbyButton.Back, "Back");
                    break;
                case LobbyScreen.Practice:
                    for (int i = 0; i < BotStrength.All.Count; i++) Add(LobbyButton.Level, new Rect(LobbyPlaces.Inset + i * 190f, 410f, 180f, 64f), BotStrength.All[i].Name, i, isChosen: i == Level);
                    Add(LobbyButton.Play, new Rect(LobbyPlaces.Inset, 520f, LobbyPlaces.ColumnWide, 76f), "Play", isMain: true, isOff: !canStart);
                    Foot(LobbyPlaces.Inset, 174f, LobbyButton.Back, "Back");
                    break;
                case LobbyScreen.Preparing:
                    Foot(LobbyPlaces.Left, 220f, LobbyButton.Leave, "Leave");
                    break;
                case LobbyScreen.Room: ArrangeRoom(room, isBusy, canStart); break;
                case LobbyScreen.Ready:
                    Rect check = LobbyPlaces.Check;
                    if (room.You.HasSaidYes) break;
                    Add(LobbyButton.Ready, new Rect(check.x + 60f, check.yMax - 110f, 420f, 72f), "Ready", isMain: true);
                    Add(LobbyButton.NotNow, new Rect(check.x + 500f, check.yMax - 110f, 240f, 72f), "Not now");
                    break;
                case LobbyScreen.Pick:
                    for (int i = 0; i < LobbyHero.All.Count; i++)
                    {
                        string id = LobbyHero.All[i].Id;
                        Add(LobbyButton.Hero, LobbyPlaces.Card(i, LobbyHero.All.Count), null, i, isOff: room.You.HasLocked || WhoHas(room, id) != null, isChosen: id == (room.You.HasLocked ? room.You.Hero : Hero));
                    }
                    if (!room.You.HasLocked) Add(LobbyButton.Lock, LobbyPlaces.Lock, "Lock in", isMain: true, isOff: Hero == null || WhoHas(room, Hero) != null);
                    Foot(40f, 300f, LobbyButton.Leave, "Leave");
                    break;
                case LobbyScreen.Loading:
                    if (room.Phase == RoomPhase.Loading) Foot(LobbyPlaces.Left, 300f, LobbyButton.Leave, "Leave");
                    else Foot(LobbyPlaces.Left, 300f, LobbyButton.LeaveMatch, "Leave match");
                    break;
                case LobbyScreen.Menu:
                    Rect menu = LobbyPlaces.Menu;
                    Add(LobbyButton.Resume, new Rect(menu.x + 60f, menu.y + 110f, 440f, 72f), "Back to the match", isMain: true);
                    Add(LobbyButton.Settings, new Rect(menu.x + 60f, menu.y + 198f, 440f, 72f), "Settings");
                    Add(LobbyButton.LeaveMatch, new Rect(menu.x + 60f, menu.y + 286f, 440f, 72f), isBusy ? "Leaving" : "Leave match", isOff: isBusy);
                    break;
                case LobbyScreen.Result:
                    bool isKnown = room.Phase == RoomPhase.Results;
                    if (!room.You.HasSaidYes || !isKnown) Foot(1390f, 370f, LobbyButton.PlayAgain, "Play again", isMain: true, isOff: !isKnown || isBusy);
                    Foot(LobbyPlaces.Left, 220f, LobbyButton.Leave, "Leave", isOff: !isKnown);
                    break;
            }
            // All others here wait for the service. The first pages have a button of their own.
            if (room != null && !isOnline && Screen != LobbyScreen.Start && Screen != LobbyScreen.Refused && Screen != LobbyScreen.Match) Add(LobbyButton.Quit, LobbyPlaces.WayOut, "Close the game");
        }

        private void ArrangeRoom(LobbyRoom room, bool isBusy, bool canStart)
        {
            Add(LobbyButton.Copy, LobbyPlaces.Copy, IsCopied ? "Copied" : "Copy code");
            Add(LobbyButton.HideCode, LobbyPlaces.Hide, IsCodeHidden ? "Show code" : "Hide code");
            if (room.IsYours && room.LeaderPassesAtMs != null) Add(LobbyButton.StillHere, NoteButton(1), "I am here");
            else if (AskerOf(room) is int asker)
            {
                Add(LobbyButton.Yes, NoteButton(0), "Swap", asker);
                Add(LobbyButton.No, NoteButton(1), "No", asker);
            }
            for (int i = 0; i < LobbyRoom.SeatCount; i++)
            {
                LobbySeat seat = room.Seats[i];
                if (i == room.YourSeat) continue;
                Rect place = LobbyPlaces.Seat(i), first = new Rect(place.xMax - 186f, place.y + 26f, 170f, 52f), second = new Rect(first.x - 180f, first.y, first.width, first.height);
                switch (seat.Kind)
                {
                    case SeatKind.Empty:
                        Add(LobbyButton.Sit, room.IsYours ? second : first, "Sit here", i);
                        if (room.IsYours) Add(LobbyButton.AddBot, first, "Add bot", i);
                        break;
                    case SeatKind.Bot:
                        Add(LobbyButton.Sit, room.IsYours ? second : first, "Sit here", i);
                        if (room.IsYours) Add(LobbyButton.ClearSeat, first, "Take out", i);
                        break;
                    default:
                        long left = AskedOf(room, i);
                        Add(LobbyButton.AskSwap, room.IsYours ? second : first, left > 0 ? $"Asked  {left}" : "Ask to swap", i, isOff: left > 0 || seat.IsAway);
                        if (room.IsYours) Add(LobbyButton.TakeOut, first, "Take out", seat.Guest, ifArmed: "Sure? Again");
                        break;
                }
            }
            for (int i = 0; i < Math.Min(3, room.TakenOut.Count); i++)
                Add(LobbyButton.LetBackIn, new Rect(LobbyPlaces.Left + 170f + i * 430f, LobbyPlaces.TakenOut.y, 420f, 44f), $"Let {room.TakenOut[i].Name ?? "him"} back in", room.TakenOut[i].Guest);

            Foot(LobbyPlaces.Left, 220f, LobbyButton.Leave, "Leave");
            Foot(LobbyPlaces.Left + 236f, 220f, LobbyButton.Settings, "Settings");
            if (!room.IsYours) return;
            for (int i = 0; i < BotStrength.All.Count; i++)
                Add(LobbyButton.Level, new Rect(LobbyPlaces.Bots.x + 60f + i * 128f, LobbyPlaces.Bots.y, 120f, LobbyPlaces.Bots.height), BotStrength.All[i].Name, i, isChosen: BotStrength.All[i].Id == room.BotLevel);
            int free = room.Count(s => s.Kind == SeatKind.Empty);
            if (free > 0) Foot(1114f, 260f, LobbyButton.FillWithBots, "Fill with bots", isOff: isBusy);
            Foot(1390f, 370f, LobbyButton.Start, free == 0 ? "Start" : free == 1 ? "1 seat is free" : $"{free} seats are free", isMain: true, isOff: free > 0 || !canStart);
        }

        private static Rect NoteButton(int i) => new Rect(LobbyPlaces.Note.xMax - 316f + i * 158f, LobbyPlaces.Note.y + 8f, 150f, 44f);

        /// <summary>Who wants this player's seat. The service never tells of a question between two others.</summary>
        public static int? AskerOf(LobbyRoom room)
        {
            for (int i = 0; i < room.Swaps.Count; i++)
                if (room.Swaps[i].ToSeat == room.YourSeat) return room.Swaps[i].FromSeat;
            return null;
        }

        private long AskedOf(LobbyRoom room, int seat)
        {
            for (int i = 0; i < room.Swaps.Count; i++)
                if (room.Swaps[i].FromSeat == room.YourSeat && room.Swaps[i].ToSeat == seat) return Seconds(room.Swaps[i].EndsAtMs);
            return 0;
        }

        /// <summary>Rounded up, so that a clock ends with 1.</summary>
        public long Seconds(long serviceMs) => (Rooms.MsUntil(serviceMs) + 999) / 1000;

        /// <summary>The teammate who has locked this hero. Null when he is free.</summary>
        public static LobbySeat WhoHas(LobbyRoom room, string hero)
        {
            int first = room.YourSeat / LobbyRoom.SideSeats * LobbyRoom.SideSeats;
            for (int i = first; i < first + LobbyRoom.SideSeats; i++)
                if (i != room.YourSeat && room.Seats[i].HasLocked && room.Seats[i].Hero == hero) return room.Seats[i];
            return null;
        }

        private sealed class EscapeWindow : IGameWindow
        {
            private readonly LobbyWindow lobby;
            public EscapeWindow(LobbyWindow lobby) => this.lobby = lobby;
            public void Update(Camera view, float now) { }

            public void Filter(ref DuelButtons orders, Camera view)
            {
                if (!orders.HasKeys || lobby.Screen != LobbyScreen.Match || !lobby.buttons.Escape) return;
                lobby.IsMenuOpen = true;
                orders = new DuelButtons(); // also what went down together with it
            }

            public void Draw(HudPen pen, Camera view) { }
            public void Forget() { }
        }
    }
}
