using System.Net;
using Relay.DevNet;
using UnityEngine;
using UnityEngine.Scripting;

// Nothing refers to this assembly, so Unity has to be told to look inside it.
[assembly: AlwaysLinkAssembly]

namespace Relay.Game.LocalNet
{
    /// <summary>
    /// Gives the game the local-only, unauthenticated network. This assembly needs RELAY_DEV, so a release build does not have it
    /// (docs/MUST-HOLD.md, line 5).
    /// </summary>
    internal static class LocalNetwork
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Offer() =>
            MatchNetwork.ConnectLocal = port => UdpDevChannel.Connect(new IPEndPoint(IPAddress.Loopback, port));
    }
}
