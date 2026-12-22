using System;
using System.Collections.Generic;
using Relay.Client;
using Relay.Protocol;
using Relay.Sim;
using UnityEngine;

namespace Relay.Game
{
    /// <summary>
    /// The duel on the screen: it joins the match, hands the player's orders to the server and draws what the server says.
    /// The decisions are in the plain classes beside it, so they can be tested without a scene.
    /// </summary>
    public sealed class DuelScreen : MonoBehaviour
    {
        private const string NoNetwork = "This build has no network yet.\nFor a duel on this PC run scripts\\play-duel.cmd";
        private const string Choose = "Press 1 to play BLUE, 2 to play RED";
        private const int FramesPerSecond = 120;
        private const float WelcomeSeconds = 6f;

        private readonly List<HeroPose> poses = new List<HeroPose>();
        private readonly List<HeroBar> bars = new List<HeroBar>();
        private readonly List<OrderMark> given = new List<OrderMark>();
        private readonly List<(OrderMark Mark, float At)> marks = new List<(OrderMark, float)>();
        private readonly DuelHud hud = new DuelHud();

        private RelayCamera view;
        private Camera picture;
        private LaunchOptions options;
        private MapShapes shapes;
        private Palette palette;
        private DuelPainter painter;
        private MatchClient welcomed;

        /// <summary>Null until a seat is chosen.</summary>
        public DuelSession Session { get; private set; }

        /// <summary>The heroes drawn in the last frame.</summary>
        public IReadOnlyList<HeroPose> Poses => poses;

        /// <summary>The HP bars of the last frame.</summary>
        public IReadOnlyList<HeroBar> Bars => bars;

        /// <summary>Builds the map and joins if the options name a seat. Call it once.</summary>
        public void Open(RelayCamera camera, Material plain, LaunchOptions launch)
        {
            view = camera;
            picture = camera.GetComponent<Camera>();
            options = launch;
            shapes = new MapShapes();
            palette = new Palette(plain);
            painter = new DuelPainter(palette);
            MapView.Build(transform, shapes, palette);
            Application.targetFrameRate = FramesPerSecond;
            if (options.Place != null) StartCoroutine(WindowPlace.Move(options.Place));
            if (options.Seat is int seat && MatchNetwork.ConnectLocal != null) Join(() => MatchNetwork.ConnectLocal(options.Port), seat);
        }

        /// <summary>Takes a seat in a match, over this connection or a new one of the same kind.</summary>
        public void Join(Func<IChannel> connect, int seat)
        {
            Session?.Dispose();
            Session = new DuelSession(connect, options.MatchId, seat, shapes.IsOpen);
        }

        private void Update()
        {
            if (view == null) return;
            if (Session == null)
            {
                if (MatchNetwork.ConnectLocal != null && DuelControls.ChosenSeat() is int seat) Join(() => MatchNetwork.ConnectLocal(options.Port), seat);
                return;
            }

            // First the orders, on the picture the player saw when he pressed. They leave in this very frame.
            if (DuelControls.IsAgainPressed()) Session.PlayAgain();
            GiveOrders();
            Session.Update((long)(Time.realtimeSinceStartupAsDouble * 1000));
            Follow();
        }

        private void GiveOrders()
        {
            given.Clear();
            DuelInput.Apply(Session.Client, DuelControls.Read(picture), poses, given);
            foreach (var mark in given)
            {
                marks.Add((mark, Time.unscaledTime));
                if (AbilitySlots.Of(mark.Verb) is AbilitySlot slot) hud.Pressed(slot);
                if (!mark.IsTaken && Session.Client.State.Result == null) hud.Say(DuelText.NotTaken(Session.Client));
            }
        }

        // Draws the match as the server has told it so far.
        private void Follow()
        {
            ClientState state = Session.Client.State;
            SnapshotMessage newest = state.Newest;
            while (state.TryTakeEvent(out var happened))
            {
                Session.Casts.Hear(happened, newest);
                if (happened.Kind == SimEventKind.CastStarted && happened.SourceId == Session.Client.HeroId) hud.HasCast((AbilitySlot)happened.Amount);
            }
            while (state.TryTakeRefusal(out var refused)) hud.Say(DuelText.Of(refused.Reason));

            if (newest != null) Session.Clock.Advance(Time.unscaledDeltaTime, newest.Tick);
            Session.Casts.Update(newest, Session.Clock.Now);
            Interpolation.At(state.Recent, Session.Clock.Shown, poses);
            HeroBar.Read(newest, bars);
            if (Interpolation.TryFind(poses, Session.Client.HeroId, out var own)) view.LookAt(own.Position.ToMap());

            if (newest != null && newest.Tick > 0 && welcomed != Session.Client)
            {
                welcomed = Session.Client;
                hud.Say(DuelText.Welcome(DuelInput.TeamOf(welcomed)), WelcomeSeconds);
            }

            painter.DrawHeroes(poses, Session.Casts, Session.Clock.Now, Session.Client.HeroId);
            painter.DrawCasts(poses, Session.Casts, Session.Clock);
            marks.RemoveAll(m => Time.unscaledTime - m.At > DuelPainter.MarkSeconds);
            foreach (var (mark, at) in marks) painter.DrawMark(mark, Time.unscaledTime - at, poses);
        }

        private void OnGUI()
        {
            if (view == null) return;
            if (Session != null) hud.Draw(picture, Session, poses, bars);
            else hud.DrawTitle(picture, "PROJECT RELAY", MatchNetwork.ConnectLocal == null ? NoNetwork : Choose);
        }

        private void OnDestroy()
        {
            Session?.Dispose();
            palette?.Destroy();
        }
    }
}
