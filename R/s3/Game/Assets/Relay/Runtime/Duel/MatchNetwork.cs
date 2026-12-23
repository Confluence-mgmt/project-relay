using System;
using Relay.Protocol;

namespace Relay.Game
{
    /// <summary>
    /// The one door between the game and a network. The game itself knows none. Relay.Game.LocalNet puts the local-only one in,
    /// and that assembly is not in a release build. Steam comes in here later.
    /// </summary>
    public static class MatchNetwork
    {
        /// <summary>Makes a new connection to a server on this machine, by port. Null when this build has no network.</summary>
        public static Func<int, IChannel> ConnectLocal { get; set; }
    }
}
