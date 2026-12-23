using System;
using System.Net;
using Relay.Client;
using Relay.Protocol;

namespace Relay.Game
{
    /// <summary>The match of <see cref="DuelScreen"/>, for the screens around it.</summary>
    public sealed class DuelScreenDoor : IMatchDoor
    {
        public static readonly Trouble NoWay = new Trouble("This version of the game cannot reach the match server.", "Leave the room, close the game and update it.");
        public static readonly Trouble NoMap = new Trouble("The map could not be made.", "Close the game and start it again.");
        public static readonly Trouble Broken = new Trouble("Your game and the match server do not fit together.", "Leave the room, close the game and update it.");
        public static readonly Trouble NotLetIn = new Trouble("The match does not let you in.", "Leave it and try again. If that does not help, close the game and start it again.");

        /// <summary>So many bad passes in a row are not chance.</summary>
        private const int MostRefused = 5;

        private readonly DuelScreen screen;
        private readonly Func<string, int, IChannel> connect;
        private bool hasNoWay;
        private int refused;

        /// <param name="connect">Makes a channel to a match server by host and port. Null when this build cannot reach that one.</param>
        public DuelScreenDoor(DuelScreen screen, Func<string, int, IChannel> connect = null)
        {
            this.screen = screen;
            this.connect = connect ?? ConnectHere;
            screen.IsLed = true;
        }

        public bool IsReady => screen.IsReady;

        public Trouble Problem => screen.HasFailed ? NoMap : hasNoWay ? NoWay : refused >= MostRefused - 1 && IsPassBad ? NotLetIn : screen.Session != null && screen.Session.IsHopeless ? Broken : default;

        /// <summary>It was older than a minute, or another one came after it. A new one helps.</summary>
        private bool IsPassBad => screen.Session != null && screen.Session.Client.State.JoinRefusal == JoinRefusal.BadToken;

        public DoorState State
        {
            get
            {
                if (screen.Session == null) return DoorState.Outside;
                if (screen.Session.IsLost) return DoorState.Lost;
                switch (screen.Session.Client.Status)
                {
                    case ClientStatus.Finished: return DoorState.Over;
                    case ClientStatus.Playing: return screen.Session.Client.State.Newest.Tick > 0 ? DoorState.Playing : DoorState.Entering;
                    default: return DoorState.Entering;
                }
            }
        }

        public void Enter(MatchPass pass)
        {
            refused = IsPassBad ? refused + 1 : 0;
            IChannel channel = connect(pass.Host, pass.Port);
            hasNoWay = channel == null;
            if (channel != null) screen.Join(channel, pass.MatchId, pass.Seat, pass.Token);
        }

        public void Leave()
        {
            hasNoWay = false;
            refused = 0;
            screen.Leave();
        }

        // The only network there is so far ends at this PC. Steam comes in here later, see MatchNetwork.
        private static IChannel ConnectHere(string host, int port) =>
            MatchNetwork.ConnectLocal != null && IPAddress.TryParse(host, out IPAddress address) && IPAddress.IsLoopback(address) ? MatchNetwork.ConnectLocal(port) : null;
    }
}
