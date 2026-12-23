using System;
using System.Net;
using Relay.Client;
using Relay.Protocol;

namespace Relay.Game
{
    /// <summary>The match of <see cref="DuelScreen"/>, for the screens around it.</summary>
    public sealed class DuelScreenDoor : IMatchDoor
    {
        private const string NoWay = "This version of the game cannot reach match servers on the internet yet.", Broken = "Your game and the match server do not fit together. Close the game, update it, and start it again.";

        private readonly DuelScreen screen;
        private readonly Func<string, int, IChannel> connect;
        private string noWay;

        /// <param name="connect">Makes a channel to a match server by host and port. Null when this build cannot reach that one.</param>
        public DuelScreenDoor(DuelScreen screen, Func<string, int, IChannel> connect = null)
        {
            this.screen = screen;
            this.connect = connect ?? ConnectHere;
            screen.IsLed = true;
        }

        public bool IsReady => screen.IsReady;

        public string Problem => noWay ?? (screen.Session != null && screen.Session.IsHopeless ? Broken : null);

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
            IChannel channel = connect(pass.Host, pass.Port);
            noWay = channel == null ? NoWay : null;
            if (channel != null) screen.Join(channel, pass.MatchId, pass.Seat, pass.Token);
        }

        public void Leave()
        {
            noWay = null;
            screen.Leave();
        }

        // The only network there is so far ends at this PC. Steam comes in here later, see MatchNetwork.
        private static IChannel ConnectHere(string host, int port) =>
            MatchNetwork.ConnectLocal != null && IPAddress.TryParse(host, out IPAddress address) && IPAddress.IsLoopback(address) ? MatchNetwork.ConnectLocal(port) : null;
    }
}
