using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Relay.Client;
using Relay.Protocol;
using Relay.Sim;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>
    /// The duel or the whole match on the screen: it joins the match, hands the player's orders to the server and draws what the server says.
    /// The decisions are in the plain classes beside it, so they can be tested without a scene.
    /// </summary>
    public sealed class DuelScreen : MonoBehaviour
    {
        private const string NoNetwork = "This build has no network yet.\nFor a duel on this PC run scripts\\play-duel.cmd";
        private const string Choose = "Press 1 to play BLUE, 2 to play RED";
        private const string Loading = "Making the map ...", NoMap = "The map could not be made. The log says why.\nClose this window and start again.";
        private const int FramesPerSecond = 120;
        private const float WelcomeSeconds = 6f;

        private readonly List<HeroPose> poses = new List<HeroPose>();
        private readonly List<HeroBar> bars = new List<HeroBar>();
        private readonly List<OrderMark> given = new List<OrderMark>();
        private readonly List<(OrderMark Mark, float At)> marks = new List<(OrderMark, float)>();
        private readonly DuelHud hud = new DuelHud();
        private readonly MatchScreens screens = new MatchScreens();
        private readonly ScoreBar top = new ScoreBar();

        private RelayCamera view;
        private Camera picture;
        private LaunchOptions options;
        private MapShapes shapes;
        private OwnHeroRules rules;
        private Palette palette;
        private DuelPainter painter;
        private MatchClient shown;
        private bool isWelcomed;
        private MatchView match;
        private ShopScreen shop;
        private SettingsScreen settings;
        private readonly SettingsInUse inUse = new SettingsInUse();
        private DuelButtons left; // what the windows have not taken in this frame
        private bool hasKeys; // no window has taken them all in this frame
        private Task<OwnHeroRules> loading; // while the map is made
        private bool hasFailed;
        private HeroView bodies; // null while the map is made, and when it cannot be shown here
        private Func<HeroDef, bool> hasBody = HeroView.IsJinwoo;
        private SoundPlayer voices;

        /// <summary>Null until a seat is chosen.</summary>
        public DuelSession Session { get; private set; }

        /// <summary>The heroes drawn in the last frame.</summary>
        public IReadOnlyList<HeroPose> Poses => poses;

        /// <summary>What only a whole match has.</summary>
        public MatchView Match => match;

        /// <summary>What the player opens over the game, the lowest first. The shop and the settings go in here.</summary>
        public List<IGameWindow> Windows { get; } = new List<IGameWindow>();

        /// <summary>What the picture looks at.</summary>
        public CameraControl Viewing { get; } = new CameraControl();

        /// <summary>What the player has set: one object for the keys, the match, the sounds and the window he sets it in. A change counts from the next frame on.</summary>
        public GameSettings Settings => settings?.Window.Settings;

        /// <summary>Where he sets it. There is one, whoever opens it: two of them would write over each other's file.</summary>
        public SettingsWindow SettingsWindow => settings.Window;

        /// <summary>Draws the spec of each hero beside his face. Null as long as there are none.</summary>
        public IHeroMarks Marks { get; set; }

        /// <summary>Shows also what is only for us who build it. The start script says so, see <see cref="LaunchOptions.TestArgument"/>.</summary>
        public bool IsTesting { get; set; }

        /// <summary>
        /// Other screens lie around the match, see <see cref="LobbyWindow"/>. They choose the seat and play again, so nothing here offers it.
        /// </summary>
        public bool IsLed { get; set; }

        /// <summary>False while the map is made. Then nobody can join yet.</summary>
        public bool IsReady => rules != null;

        /// <summary>The heroes with a body of their own. Null while the map is made, and when they cannot be shown here: then everybody has a stand-in.</summary>
        public HeroView Bodies => bodies;

        /// <summary>What is heard. A window says <see cref="SoundBook.Click"/> for a purchase or a choice. Null when sound does not work here.</summary>
        public SoundBook Sounds { get; private set; }

        /// <summary>The HP bars of the last frame.</summary>
        public IReadOnlyList<HeroBar> Bars => bars;

        /// <summary>Builds the map and joins if the options name a seat. Call it once.</summary>
        public void Open(RelayCamera camera, Material plain, LaunchOptions launch)
        {
            view = camera;
            picture = camera.GetComponent<Camera>();
            options = launch;
            IsTesting = launch.IsTesting;
            shapes = new MapShapes();
            palette = new Palette(plain);
            painter = new DuelPainter(palette);
            MapView.Build(transform, shapes, palette);
            match = new MatchView(transform, shapes, palette);
            var file = new SettingsFile(new SettingsDisk(Application.persistentDataPath));
            settings = new SettingsScreen(new SettingsWindow(file.Load(), file));
            Windows.Add(settings.Opener);
            Windows.Add(shop = new ShopScreen(new MatchShop(() => Session?.Client, () => rules?.Map).Read));
            Windows.Add(settings);
            shop.Window.Heard = sound => Sounds?.Click(sound);
            Application.targetFrameRate = FramesPerSecond;
            OpenSound();
            if (options.Place != null) StartCoroutine(WindowPlace.Move(options.Place));
            // The map of a duel takes a moment. All ways of a whole match take seconds, so the window goes on meanwhile.
            if (options.IsMatch) Load(() => DuelRules.Of(options.IsPractice, isMatch: true));
            else Begin(DuelRules.Of(options.IsPractice));
        }

        /// <summary>
        /// Other screens lie around the match, see <see cref="LobbyWindow"/>. From then on Escape is theirs when no window of the match wants it, and they open the settings.
        /// </summary>
        /// <param name="below">Asked last, after the shop and whatever else a match has.</param>
        /// <param name="above">Asked first.</param>
        public void PutAround(IGameWindow below, IGameWindow above)
        {
            Windows.Remove(settings.Opener);
            Windows.Remove(settings);
            Windows.Insert(0, below);
            Windows.Add(above);
        }

        // A match without sound is still a match, so nothing that goes wrong here may end it.
        private void OpenSound()
        {
            try
            {
                if (picture.GetComponent<AudioListener>() == null) picture.gameObject.AddComponent<AudioListener>();
                voices = new SoundPlayer(transform) { Loudness = group => Settings.LoudnessOf(SoundMix.SliderOf(group)) };
                Sounds = new SoundBook(voices);
            }
            catch (Exception e)
            {
                DropSound(e);
            }
        }

        private void DropSound(Exception why)
        {
            Debug.LogException(why);
            Sounds = null;
            voices?.Destroy();
            voices = null;
        }

        /// <summary>Makes the rules beside the window. Nobody can join before they are there.</summary>
        public void Load(Func<OwnHeroRules> make) => loading = Task.Run(make);

        /// <summary>The map could not be made, and there will be no match in this window.</summary>
        public bool HasFailed => hasFailed;

        private void EndLoading()
        {
            Task<OwnHeroRules> done = loading;
            loading = null;
            hasFailed = done.IsFaulted;
            if (hasFailed) Debug.LogException(done.Exception.InnerException);
            else Begin(done.Result);
        }

        private void Begin(OwnHeroRules made)
        {
            rules = made;
            ShowBodiesOf(hasBody);
            if (options.Seat is int seat && MatchNetwork.ConnectLocal != null) Join(() => MatchNetwork.ConnectLocal(options.Port), seat);
        }

        /// <summary>Which heroes are shown with a body of their own. Usually all that have one. Everybody else keeps his stand-in.</summary>
        public void ShowBodiesOf(Func<HeroDef, bool> which)
        {
            hasBody = which;
            bodies?.Destroy();
            bodies = null;
            if (rules == null) return;
            try
            {
                bodies = new HeroView(transform, which);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        // A body is only a picture. Whatever goes wrong with it, the match goes on with the plain shapes.
        private void DropBodies(Exception why)
        {
            Debug.LogException(why);
            HeroView broken = bodies;
            bodies = null;
            broken.Destroy();
        }

        /// <summary>Takes a seat in a match, over this connection or a new one of the same kind.</summary>
        public void Join(Func<IChannel> connect, int seat)
        {
            Session?.Dispose();
            Session = new DuelSession(connect, options.MatchId, seat, shapes.IsOpen, rules, options.Name);
        }

        /// <summary>Takes a seat that a token opens. When the line is lost, it takes another token and another channel.</summary>
        public void Join(IChannel channel, ulong matchId, int seat, ReadOnlyMemory<byte> token)
        {
            Session?.Dispose();
            Session = new DuelSession(() => channel, matchId, seat, shapes.IsOpen, rules, null, token);
        }

        /// <summary>Out of the match, and nothing of it stays on the screen.</summary>
        public void Leave()
        {
            if (Session == null) return;
            Session.Dispose();
            Session = null;
            Forget();
        }

        private void Update()
        {
            if (view == null) return;
            if (inUse.Follow(Settings, view)) MapView.Paint(transform, shapes, palette);
            if (loading != null)
            {
                // Other screens do not have to wait for the map. Nobody can join before it is there.
                if (!loading.IsCompleted && !IsLed) return;
                if (loading.IsCompleted) EndLoading();
            }
            for (int i = 0; i < Windows.Count; i++) Windows[i].Update(picture, Time.unscaledTime);
            if (hasFailed && !IsLed) return;
            DuelControls.Keys = Settings.Keys;
            DuelButtons pressed = DuelControls.Read(picture);
            // The uppermost window is asked first, and before anything else: what is meant for it is no order, and begins no match either.
            for (int i = Windows.Count - 1; i >= 0; i--) Windows[i].Filter(ref pressed, picture);
            hasKeys = pressed.HasKeys;
            left = pressed;
            if (Session == null)
            {
                if (!IsLed && MatchNetwork.ConnectLocal != null && pressed.Seat is int seat) Join(() => MatchNetwork.ConnectLocal(options.Port), seat);
                return;
            }

            if (shown != Session.Client) Forget();
            // First the orders, on the picture the player saw when he pressed. They leave in this very frame.
            if (IsAgainAsked(pressed) && Session.PlayAgain()) Forget();
            GiveOrders(pressed);
            Session.Update((long)(Time.realtimeSinceStartupAsDouble * 1000));
            // The session may have made a new connection just now.
            if (shown != Session.Client) Forget();
            Follow();
        }

        private bool IsAgainAsked(in DuelButtons pressed) => !IsLed && (pressed.Again
            || Session.Client.State.Result != null && pressed.LeftClick && MatchScreens.IsOnButton(picture, match.Panel.IsMatch && Session.Who.IsKnown, DuelControls.At()));

        // Another match, or the same one after the connection broke. Nothing on the screen may come from the one before.
        private void Forget()
        {
            shown = Session?.Client;
            isWelcomed = false;
            Viewing.Begin(Settings.IsOn(SettingId.FollowAtStart));
            poses.Clear();
            bars.Clear();
            marks.Clear();
            hud.Forget();
            match.Forget();
            bodies?.Forget();
            Sounds?.Forget();
            for (int i = 0; i < Windows.Count; i++) Windows[i].Forget();
        }

        private void GiveOrders(DuelButtons pressed)
        {
            given.Clear();
            match.ReadMinimap(picture, ref pressed);
            match.Claim(Session, pressed);
            DuelInput.Apply(Session.Client, pressed, poses, given, match.Units);
            foreach (var mark in given)
            {
                marks.Add((mark, Time.unscaledTime));
                if (AbilitySlots.Of(mark.Verb) is AbilitySlot slot)
                {
                    hud.Console.Pressed(slot);
                    if (mark.IsTaken) Sounds?.Pressed(slot, Session, poses);
                }
                if (mark.IsTaken) match.Recall.Ordered(mark.Verb);
                if (mark.IsTaken) Session.Waiting.Order(mark.Verb, Session.Client.State.Newest, Session.Client.Own, Time.realtimeSinceStartupAsDouble, mark.At);
                if (mark.IsTaken && match.IsOnClosedCore(mark, Session.Client.State.Newest)) hud.Say(DuelText.CoreIsClosed);
                if (!mark.IsTaken && Session.Client.State.Result == null) hud.Say(DuelText.NotTaken(Session.Client, mark));
            }
        }

        // Draws the match as the server has told it so far.
        private void Follow()
        {
            ClientState state = Session.Client.State;
            SnapshotMessage newest = state.Newest;
            Session.Casts.FollowOwn(Session.Client.HeroId, Session.Client.Own, Time.unscaledDeltaTime);
            while (state.TryTakeEvent(out var happened))
            {
                Session.Casts.Hear(happened, newest);
                match.Hear(happened, newest, Session.Client.HeroId);
                bodies?.Hear(happened);
                Sounds?.Hear(happened);
                if (happened.Kind != SimEventKind.CastStarted || happened.SourceId != Session.Client.HeroId) continue;
                hud.Console.HasCast((AbilitySlot)happened.Amount);
                Session.Waiting.Started((AbilitySlot)happened.Amount);
            }
            while (state.TryTakeRefusal(out var refused))
            {
                ShopRefusal shopReason = OrderRefusedMessage.ShopReasonOf(refused.Reason);
                if (shopReason == ShopRefusal.None) hud.Say(DuelText.Of(refused.Reason));
                else shop.Refused(shopReason);
                Session.Waiting.Refused(refused);
            }

            if (newest != null) Session.Clock.Advance(Time.unscaledDeltaTime, newest.Tick);
            Session.Picture.Follow(Session.Clock.Now, Time.unscaledDeltaTime);
            Session.Casts.Update(newest, Session.Picture.Now);
            Session.Own.Read(newest, Session.Client.HeroId, Session.Clock.Now);
            Session.Waiting.Update(newest, Session.Client.HeroId, Time.realtimeSinceStartupAsDouble);
            DrawnHeroes.At(Session.Client, Session.Clock, poses);
            HeroBar.Read(newest, bars);
            match.Follow(Session, poses);
            try
            {
                bodies?.Follow(Session, poses, match.Units);
            }
            catch (Exception e)
            {
                DropBodies(e);
            }
            try
            {
                Sounds?.Follow(Session, bodies?.Stage, poses, match, Time.realtimeSinceStartupAsDouble, Time.unscaledDeltaTime);
            }
            catch (Exception e)
            {
                DropSound(e);
            }
            if (match.Recall.TryTakeEnd(out string end)) hud.Say(end);
            if (match.TryTakeClaimEnd(out string why)) hud.Say(why);
            MapPoint? me = Interpolation.TryFind(poses, Session.Client.HeroId, out var own) ? own.Position : (MapPoint?)null;
            if (Viewing.Follow(me, left, Edge(), Settings[SettingId.CameraSpeed], Time.unscaledDeltaTime) is MapPoint looks) view.LookAt(looks.ToMap());

            if (newest != null && newest.Tick > 0 && !isWelcomed)
            {
                isWelcomed = true;
                Team mine = DuelInput.TeamOf(Session.Client);
                hud.Say(newest.Match != null ? DuelText.WelcomeToMatch(mine) : DuelText.Welcome(mine), WelcomeSeconds);
            }

            match.Point(Session, picture, poses, isFree: !settings.Window.TakesInput);
            match.Draw(Session, poses);
            painter.DrawHeroes(poses, Session.Casts, Session.Picture.Now, Session.Client.HeroId, bodies?.Stage);
            painter.DrawCasts(poses, Session.Casts, Session.Picture.Now, Session.Clock.Shown, bodies?.Stage);
            try
            {
                bodies?.Draw(Session.Casts);
            }
            catch (Exception e)
            {
                DropBodies(e);
            }
            // Only when it can work at all. The answer takes it away.
            if (Session.Next == AbilitySlot.W && Session.Own.Buttons.Count > 0 && Session.Own.Buttons[(int)AbilitySlot.W].IsReady)
                painter.DrawAskedGuard(own, Session.Own.Kit, Session.Waiting.Cursor);
            marks.RemoveAll(m => Time.unscaledTime - m.At > DuelPainter.MarkSeconds);
            foreach (var (mark, at) in marks) painter.DrawMark(match.Follow(mark), Time.unscaledTime - at, poses);
        }

        // Beside the picture and under a window that has the mouse nothing moves.
        private (int X, int Y) Edge()
        {
            if (!left.HasCursor || !hasKeys || !Settings.IsOn(SettingId.EdgeScroll)) return default;
            Rect area = picture.pixelRect;
            return CameraControl.EdgeAt(left.Mouse.x - area.x, left.Mouse.y - area.y, area.width, area.height);
        }

        private void OnGUI()
        {
            if (view == null) return;
            DrawGame();
            if (!hud.Pen.Prepare(picture)) return;
            for (int i = 0; i < Windows.Count; i++) Windows[i].Draw(hud.Pen, picture);
        }

        private void DrawGame()
        {
            if (Session == null)
            {
                if (!IsLed) hud.DrawTitle(picture, "Project Relay", hasFailed ? NoMap : loading != null ? Loading : MatchNetwork.ConnectLocal == null ? NoNetwork : Choose);
                return;
            }
            ClientState state = Session.Client.State;
            if (state.Result != null)
            {
                screens.DrawEnd(hud.Pen, picture, Session, match.Panel, state.Result, DuelControls.At(), Marks, !IsLed);
                return;
            }
            // Also while everybody waits for the start.
            bool hasTable = match.Panel.IsMatch && Session.Who.IsKnown && (hasKeys && DuelControls.IsTableHeld() || state.Newest.Tick == 0);
            match.DrawHud(hud.Pen, picture, Session, poses, hasTable);
            hud.Draw(picture, Session, poses, bars, match.Units, match.Panel, IsTesting);
            if (hud.Pen.PrepareFight(picture) && state.Newest != null) top.Draw(hud.Pen, HudPen.Area(picture), state.Newest.Tick, match.Panel, Session.Who, Session.Client.HeroId, Marks);
            if (hasTable) screens.DrawTable(hud.Pen, picture, Session, match.Panel, Marks);
        }

        private void OnDestroy()
        {
            settings?.Window.SaveNow();
            inUse.Forget();
            Session?.Dispose();
            match?.Destroy();
            bodies?.Destroy();
            voices?.Destroy();
            palette?.Destroy();
        }
    }
}
